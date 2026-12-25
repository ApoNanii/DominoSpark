using System;
using System.Collections.Generic;
using UnityEngine;

namespace DominoSpark
{
    public enum TileKind
    {
        Empty = 0,
        Source = 1,
        Straight = 2,
        Corner = 3,
        Splitter = 4,
        Overdrive = 5,
        Crystal = 6
    }

    [Flags]
    public enum DirMask
    {
        None = 0,
        N = 1, // +Y
        E = 2, // +X
        S = 4, // -Y
        W = 8, // -X
        All = N | E | S | W
    }

    [Serializable]
    public struct CellData
    {
        public TileKind kind;
        public int rotation;          // Current clockwise quarter-turns (0..3)
        public int solutionRotation;  // Guaranteed solvable rotation (0..3)
        public bool locked;

        public bool IsRotatable =>
            !locked && (kind == TileKind.Straight || kind == TileKind.Corner || kind == TileKind.Splitter);
    }

    public class LevelDefinition
    {
        public int levelNumber;
        public string title;
        public int width;
        public int height;
        public int parMoves;
        public int moveLimit;
        public CellData[,] cells;

        public int CountCrystals()
        {
            int count = 0;
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    if (cells[x, y].kind == TileKind.Crystal)
                        count++;
            return count;
        }
    }

    public struct SparkEdgeHop
    {
        public Vector2Int from;
        public Vector2Int to;
        public DirMask dir;
        public int depth;
        public bool isOverdrive;
        public bool hitsCrystal;
        public bool isDeadEndFizzle;
    }

    public class SparkEvaluation
    {
        public readonly HashSet<Vector2Int> poweredCells = new HashSet<Vector2Int>();
        public readonly HashSet<Vector2Int> overdriveCells = new HashSet<Vector2Int>();
        public readonly List<Vector2Int> litCrystalsOrder = new List<Vector2Int>();
        public readonly List<SparkEdgeHop> hops = new List<SparkEdgeHop>();
        public int totalCrystals;
        public bool AllCrystalsLit => totalCrystals > 0 && litCrystalsOrder.Count >= totalCrystals;
    }

    public static class CircuitRules
    {
        public static readonly DirMask[] CardinalDirs = { DirMask.N, DirMask.E, DirMask.S, DirMask.W };

        public static DirMask BaseMask(TileKind kind)
        {
            switch (kind)
            {
                case TileKind.Source:    return DirMask.N;
                case TileKind.Straight:  return DirMask.N | DirMask.S;
                case TileKind.Corner:    return DirMask.N | DirMask.E;
                case TileKind.Splitter:  return DirMask.W | DirMask.N | DirMask.E;
                case TileKind.Overdrive: return DirMask.All;
                case TileKind.Crystal:   return DirMask.All;
                default:                 return DirMask.None;
            }
        }

        public static DirMask RotateClockwise(DirMask mask, int quarterTurns)
        {
            int turns = ((quarterTurns % 4) + 4) % 4;
            int m = (int)mask & 0xF;
            for (int i = 0; i < turns; i++)
            {
                int next = 0;
                if ((m & (int)DirMask.N) != 0) next |= (int)DirMask.E;
                if ((m & (int)DirMask.E) != 0) next |= (int)DirMask.S;
                if ((m & (int)DirMask.S) != 0) next |= (int)DirMask.W;
                if ((m & (int)DirMask.W) != 0) next |= (int)DirMask.N;
                m = next;
            }
            return (DirMask)m;
        }

        public static DirMask ActiveMask(TileKind kind, int rotation)
        {
            return RotateClockwise(BaseMask(kind), rotation);
        }

        public static DirMask Opposite(DirMask dir)
        {
            switch (dir)
            {
                case DirMask.N: return DirMask.S;
                case DirMask.E: return DirMask.W;
                case DirMask.S: return DirMask.N;
                case DirMask.W: return DirMask.E;
                default:        return DirMask.None;
            }
        }

        public static Vector2Int StepOffset(DirMask dir)
        {
            switch (dir)
            {
                case DirMask.N: return new Vector2Int(0, 1);
                case DirMask.E: return new Vector2Int(1, 0);
                case DirMask.S: return new Vector2Int(0, -1);
                case DirMask.W: return new Vector2Int(-1, 0);
                default:        return Vector2Int.zero;
            }
        }

        public static bool HasKissingConnection(CellData[,] cells, int w, int h, Vector2Int a, DirMask dir)
        {
            Vector2Int b = a + StepOffset(dir);
            if (b.x < 0 || b.x >= w || b.y < 0 || b.y >= h) return false;

            CellData ca = cells[a.x, a.y];
            CellData cb = cells[b.x, b.y];
            if (ca.kind == TileKind.Empty || cb.kind == TileKind.Empty) return false;
            if (ca.kind == TileKind.Crystal) return false; // Crystals are terminal receivers

            DirMask maskA = ActiveMask(ca.kind, ca.rotation);
            if ((maskA & dir) == 0) return false;

            if (cb.kind == TileKind.Crystal) return true; // Omni-socket target

            DirMask maskB = ActiveMask(cb.kind, cb.rotation);
            return (maskB & Opposite(dir)) != 0;
        }

        /// <summary>
        /// Evaluates BFS domino wave propagation from all Source cells across current rotations.
        /// </summary>
        public static SparkEvaluation Evaluate(CellData[,] cells, int w, int h)
        {
            var eval = new SparkEvaluation();
            var depthMap = new Dictionary<Vector2Int, int>();
            var queue = new Queue<Vector2Int>();

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (cells[x, y].kind == TileKind.Crystal)
                    {
                        eval.totalCrystals++;
                    }
                    else if (cells[x, y].kind == TileKind.Source)
                    {
                        var pos = new Vector2Int(x, y);
                        eval.poweredCells.Add(pos);
                        depthMap[pos] = 0;
                        queue.Enqueue(pos);
                    }
                }
            }

            while (queue.Count > 0)
            {
                Vector2Int cur = queue.Dequeue();
                CellData cData = cells[cur.x, cur.y];
                int curDepth = depthMap[cur];
                bool curOverdrive = eval.overdriveCells.Contains(cur) || cData.kind == TileKind.Overdrive;
                if (curOverdrive) eval.overdriveCells.Add(cur);

                if (cData.kind == TileKind.Crystal)
                {
                    continue; // Terminal gem
                }

                DirMask mask = ActiveMask(cData.kind, cData.rotation);
                foreach (DirMask dir in CardinalDirs)
                {
                    if ((mask & dir) == 0) continue;

                    Vector2Int nxt = cur + StepOffset(dir);
                    bool inBounds = nxt.x >= 0 && nxt.x < w && nxt.y >= 0 && nxt.y < h;

                    if (!inBounds || cells[nxt.x, nxt.y].kind == TileKind.Empty)
                    {
                        eval.hops.Add(new SparkEdgeHop
                        {
                            from = cur,
                            to = nxt,
                            dir = dir,
                            depth = curDepth + 1,
                            isOverdrive = curOverdrive,
                            hitsCrystal = false,
                            isDeadEndFizzle = true
                        });
                        continue;
                    }

                    CellData nData = cells[nxt.x, nxt.y];
                    if (nData.kind == TileKind.Crystal)
                    {
                        bool firstHit = eval.poweredCells.Add(nxt);
                        if (curOverdrive) eval.overdriveCells.Add(nxt);
                        if (firstHit)
                        {
                            depthMap[nxt] = curDepth + 1;
                            eval.litCrystalsOrder.Add(nxt);
                        }
                        eval.hops.Add(new SparkEdgeHop
                        {
                            from = cur,
                            to = nxt,
                            dir = dir,
                            depth = curDepth + 1,
                            isOverdrive = curOverdrive,
                            hitsCrystal = firstHit,
                            isDeadEndFizzle = false
                        });
                        continue;
                    }

                    DirMask nMask = ActiveMask(nData.kind, nData.rotation);
                    if ((nMask & Opposite(dir)) == 0)
                    {
                        eval.hops.Add(new SparkEdgeHop
                        {
                            from = cur,
                            to = nxt,
                            dir = dir,
                            depth = curDepth + 1,
                            isOverdrive = curOverdrive,
                            hitsCrystal = false,
                            isDeadEndFizzle = true
                        });
                        continue;
                    }

                    // Avoid emitting backward hop along the parent edge
                    if (depthMap.TryGetValue(nxt, out int existingDepth) && existingDepth <= curDepth)
                    {
                        continue;
                    }

                    bool nextOverdrive = curOverdrive || nData.kind == TileKind.Overdrive;
                    if (nextOverdrive) eval.overdriveCells.Add(nxt);

                    eval.hops.Add(new SparkEdgeHop
                    {
                        from = cur,
                        to = nxt,
                        dir = dir,
                        depth = curDepth + 1,
                        isOverdrive = nextOverdrive,
                        hitsCrystal = false,
                        isDeadEndFizzle = false
                    });

                    if (eval.poweredCells.Add(nxt))
                    {
                        depthMap[nxt] = curDepth + 1;
                        queue.Enqueue(nxt);
                    }
                }
            }

            return eval;
        }

        /// <summary>
        /// Minimum clockwise taps needed to reach an equivalent active port mask to targetRotation.
        /// </summary>
        public static int ClicksToMatchMask(TileKind kind, int currentRot, int targetRot)
        {
            DirMask targetMask = ActiveMask(kind, targetRot);
            for (int taps = 0; taps < 4; taps++)
            {
                if (ActiveMask(kind, currentRot + taps) == targetMask)
                {
                    return taps;
                }
            }
            return 0;
        }
    }
}
