using System.Collections.Generic;
using UnityEngine;

namespace DominoSpark
{
    public struct BlockPieceData
    {
        public int shapeIndex;
        public int colorIndex;
        public int sparkCellIndex; // -1 = normal piece, >= 0 = cell index holding Golden Spark Gem
        public bool used;
    }

    public struct HintPlacement
    {
        public bool found;
        public int traySlot;
        public int gridX;
        public int gridY;
        public int score;
    }

    /// <summary>
    /// 18 balanced Block Blast polyomino shapes, smart fair tray spawner,
    /// and optimal placement solver for Hint / AI verification.
    /// </summary>
    public static class BlockShapes
    {
        public static readonly Vector2Int[][] All =
        {
            // 0: Single 1x1
            new[] { new Vector2Int(0, 0) },
            // 1: Domino H (2x1)
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 0) },
            // 2: Domino V (1x2)
            new[] { new Vector2Int(0, 0), new Vector2Int(0, 1) },
            // 3: Trio H (3x1)
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0) },
            // 4: Trio V (1x3)
            new[] { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(0, 2) },
            // 5: Quad H (4x1)
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(3, 0) },
            // 6: Quad V (1x4)
            new[] { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(0, 2), new Vector2Int(0, 3) },
            // 7: Square 2x2
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(1, 1) },
            // 8: Small L (3 cells)
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1) },
            // 9: Small L mirrored
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(1, 1) },
            // 10: Small L inverted
            new[] { new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(1, 0) },
            // 11: Small L inverted mirrored
            new[] { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 1) },
            // 12: T-shape
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(1, 1) },
            // 13: T-shape inverted
            new[] { new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(2, 1), new Vector2Int(1, 0) },
            // 14: Z-shape
            new[] { new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(1, 0), new Vector2Int(2, 0) },
            // 15: S-shape
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(1, 1), new Vector2Int(2, 1) },
            // 16: Rect 2x3
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(0, 2), new Vector2Int(1, 2) },
            // 17: Rect 3x2
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(2, 1) },
            // 18: Big L (5 cells)
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(0, 1), new Vector2Int(0, 2) },
            // 19: Big Square 3x3
            new[]
            {
                new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0),
                new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(2, 1),
                new Vector2Int(0, 2), new Vector2Int(1, 2), new Vector2Int(2, 2)
            }
        };

        public static Vector2 GetShapeCenterOffset(int shapeIndex)
        {
            Vector2Int[] cells = All[shapeIndex];
            float minX = 99f, maxX = -99f, minY = 99f, maxY = -99f;
            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i].x < minX) minX = cells[i].x;
                if (cells[i].x > maxX) maxX = cells[i].x;
                if (cells[i].y < minY) minY = cells[i].y;
                if (cells[i].y > maxY) maxY = cells[i].y;
            }
            return new Vector2((minX + maxX) * 0.5f, (minY + maxY) * 0.5f);
        }

        public static bool CanPlace(int[,] grid, int size, int shapeIndex, int gx, int gy)
        {
            Vector2Int[] cells = All[shapeIndex];
            for (int i = 0; i < cells.Length; i++)
            {
                int x = gx + cells[i].x;
                int y = gy + cells[i].y;
                if (x < 0 || x >= size || y < 0 || y >= size) return false;
                if (grid[x, y] != 0) return false;
            }
            return true;
        }

        public static bool HasAnyValidPlacement(int[,] grid, int size, int shapeIndex)
        {
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    if (CanPlace(grid, size, shapeIndex, x, y)) return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Deals 3 juicy, fair pieces: guarantees at least 2 fit on the current grid when possible,
        /// with a ~25% chance per tray to include a Golden Domino Spark power block.
        /// </summary>
        public static BlockPieceData[] GenerateFairTray(int[,] grid, int size, int level)
        {
            var tray = new BlockPieceData[3];
            var fittable = new List<int>();
            int maxShape = level <= 1 ? 15 : All.Length;

            for (int s = 0; s < maxShape; s++)
            {
                if (HasAnyValidPlacement(grid, size, s))
                {
                    fittable.Add(s);
                }
            }

            bool spawnedSpark = false;
            for (int i = 0; i < 3; i++)
            {
                int shapeIdx;
                if (fittable.Count > 0 && (i < 2 || Random.value < 0.72f))
                {
                    shapeIdx = fittable[Random.Range(0, fittable.Count)];
                }
                else
                {
                    shapeIdx = Random.Range(0, maxShape);
                }

                int colorIdx = Random.Range(0, 5);
                int sparkCell = -1;
                if (!spawnedSpark && All[shapeIdx].Length >= 2 && Random.value < 0.24f)
                {
                    sparkCell = Random.Range(0, All[shapeIdx].Length);
                    spawnedSpark = true;
                }

                tray[i] = new BlockPieceData
                {
                    shapeIndex = shapeIdx,
                    colorIndex = colorIdx,
                    sparkCellIndex = sparkCell,
                    used = false
                };
            }

            return tray;
        }

        public static HintPlacement FindBestPlacement(int[,] grid, int size, BlockPieceData[] tray)
        {
            var best = new HintPlacement { found = false, score = int.MinValue };

            for (int slot = 0; slot < tray.Length; slot++)
            {
                if (tray[slot].used) continue;
                int sIdx = tray[slot].shapeIndex;
                Vector2Int[] cells = All[sIdx];

                for (int gy = 0; gy < size; gy++)
                {
                    for (int gx = 0; gx < size; gx++)
                    {
                        if (!CanPlace(grid, size, sIdx, gx, gy)) continue;

                        // Simulate placement & count completed rows/cols
                        int clears = 0;
                        for (int r = 0; r < size; r++)
                        {
                            bool full = true;
                            for (int c = 0; c < size; c++)
                            {
                                if (grid[c, r] == 0 && !PieceCovers(cells, gx, gy, c, r))
                                {
                                    full = false;
                                    break;
                                }
                            }
                            if (full) clears++;
                        }
                        for (int c = 0; c < size; c++)
                        {
                            bool full = true;
                            for (int r = 0; r < size; r++)
                            {
                                if (grid[c, r] == 0 && !PieceCovers(cells, gx, gy, c, r))
                                {
                                    full = false;
                                    break;
                                }
                            }
                            if (full) clears++;
                        }

                        int score = clears * 1000 + cells.Length * 12;
                        if (score > best.score)
                        {
                            best = new HintPlacement
                            {
                                found = true,
                                traySlot = slot,
                                gridX = gx,
                                gridY = gy,
                                score = score
                            };
                        }
                    }
                }
            }

            return best;
        }

        private static bool PieceCovers(Vector2Int[] cells, int gx, int gy, int x, int y)
        {
            for (int i = 0; i < cells.Length; i++)
            {
                if (gx + cells[i].x == x && gy + cells[i].y == y) return true;
            }
            return false;
        }
    }
}
