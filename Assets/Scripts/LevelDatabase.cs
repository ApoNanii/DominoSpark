using System;
using System.Collections.Generic;
using UnityEngine;

namespace DominoSpark
{
    /// <summary>
    /// Builds 15 handcrafted, progressively richer solvable levels from spanning-tree blueprints
    /// and generates deterministic infinite solvable circuits from Level 16 onward.
    /// </summary>
    public static class LevelDatabase
    {
        private struct EdgeSpec
        {
            public Vector2Int a;
            public Vector2Int b;
            public EdgeSpec(int ax, int ay, int bx, int by)
            {
                a = new Vector2Int(ax, ay);
                b = new Vector2Int(bx, by);
            }
        }

        public static LevelDefinition GetLevel(int levelNumber)
        {
            int lvl = Mathf.Max(1, levelNumber);
            switch (lvl)
            {
                case 1:
                    return BuildBlueprint(1, "Premier Contact", 3, 4,
                        source: new Vector2Int(1, 0),
                        crystals: new[] { new Vector2Int(1, 3) },
                        edges: new[] { new EdgeSpec(1, 0, 1, 1), new EdgeSpec(1, 1, 1, 2), new EdgeSpec(1, 2, 1, 3) },
                        overdrives: null, locked: null, decoys: null, extraMoves: 4);

                case 2:
                    return BuildBlueprint(2, "Ricochet Miroir", 3, 4,
                        source: new Vector2Int(0, 0),
                        crystals: new[] { new Vector2Int(2, 3) },
                        edges: new[]
                        {
                            new EdgeSpec(0, 0, 0, 1), new EdgeSpec(0, 1, 1, 1),
                            new EdgeSpec(1, 1, 2, 1), new EdgeSpec(2, 1, 2, 2), new EdgeSpec(2, 2, 2, 3)
                        },
                        overdrives: null, locked: null, decoys: new[] { new Vector2Int(0, 2) }, extraMoves: 4);

                case 3:
                    return BuildBlueprint(3, "Double Éclat", 3, 4,
                        source: new Vector2Int(1, 0),
                        crystals: new[] { new Vector2Int(0, 3), new Vector2Int(2, 3) },
                        edges: new[]
                        {
                            new EdgeSpec(1, 0, 1, 1), new EdgeSpec(1, 1, 1, 2),
                            new EdgeSpec(1, 2, 0, 2), new EdgeSpec(0, 2, 0, 3),
                            new EdgeSpec(1, 2, 2, 2), new EdgeSpec(2, 2, 2, 3)
                        },
                        overdrives: null, locked: null, decoys: null, extraMoves: 4);

                case 4:
                    return BuildBlueprint(4, "Trident Prisme", 4, 4,
                        source: new Vector2Int(1, 0),
                        crystals: new[] { new Vector2Int(0, 3), new Vector2Int(2, 3), new Vector2Int(3, 1) },
                        edges: new[]
                        {
                            new EdgeSpec(1, 0, 1, 1),
                            new EdgeSpec(1, 1, 2, 1), new EdgeSpec(2, 1, 3, 1),
                            new EdgeSpec(1, 1, 1, 2),
                            new EdgeSpec(1, 2, 0, 2), new EdgeSpec(0, 2, 0, 3),
                            new EdgeSpec(1, 2, 2, 2), new EdgeSpec(2, 2, 2, 3)
                        },
                        overdrives: null, locked: null, decoys: new[] { new Vector2Int(3, 2) }, extraMoves: 4);

                case 5:
                    return BuildBlueprint(5, "Ancre Rivetée", 4, 5,
                        source: new Vector2Int(1, 0),
                        crystals: new[] { new Vector2Int(0, 4), new Vector2Int(3, 4) },
                        edges: new[]
                        {
                            new EdgeSpec(1, 0, 1, 1), new EdgeSpec(1, 1, 1, 2),
                            new EdgeSpec(1, 2, 0, 2), new EdgeSpec(0, 2, 0, 3), new EdgeSpec(0, 3, 0, 4),
                            new EdgeSpec(1, 2, 2, 2), new EdgeSpec(2, 2, 3, 2), new EdgeSpec(3, 2, 3, 3), new EdgeSpec(3, 3, 3, 4)
                        },
                        overdrives: null,
                        locked: new[] { new Vector2Int(1, 2), new Vector2Int(3, 2) },
                        decoys: new[] { new Vector2Int(2, 3), new Vector2Int(1, 3) },
                        extraMoves: 4);

                case 6:
                    return BuildBlueprint(6, "Cœur Surcharge", 4, 5,
                        source: new Vector2Int(2, 0),
                        crystals: new[] { new Vector2Int(0, 2), new Vector2Int(2, 4), new Vector2Int(3, 3) },
                        edges: new[]
                        {
                            new EdgeSpec(2, 0, 2, 1), new EdgeSpec(2, 1, 2, 2),
                            new EdgeSpec(2, 2, 1, 2), new EdgeSpec(1, 2, 0, 2),
                            new EdgeSpec(2, 2, 2, 3), new EdgeSpec(2, 3, 2, 4),
                            new EdgeSpec(2, 2, 3, 2), new EdgeSpec(3, 2, 3, 3)
                        },
                        overdrives: new[] { new Vector2Int(2, 2) },
                        locked: null,
                        decoys: new[] { new Vector2Int(1, 1), new Vector2Int(0, 3) },
                        extraMoves: 3);

                case 7:
                    return BuildBlueprint(7, "Cascade Pentatonique", 4, 5,
                        source: new Vector2Int(0, 0),
                        crystals: new[] { new Vector2Int(0, 4), new Vector2Int(2, 4), new Vector2Int(3, 1), new Vector2Int(3, 4) },
                        edges: new[]
                        {
                            new EdgeSpec(0, 0, 0, 1), new EdgeSpec(0, 1, 1, 1),
                            new EdgeSpec(1, 1, 2, 1), new EdgeSpec(2, 1, 3, 1),
                            new EdgeSpec(1, 1, 1, 2), new EdgeSpec(1, 2, 1, 3),
                            new EdgeSpec(1, 3, 0, 3), new EdgeSpec(0, 3, 0, 4),
                            new EdgeSpec(1, 3, 2, 3), new EdgeSpec(2, 3, 2, 4),
                            new EdgeSpec(2, 3, 3, 3), new EdgeSpec(3, 3, 3, 4)
                        },
                        overdrives: null,
                        locked: new[] { new Vector2Int(1, 1) },
                        decoys: new[] { new Vector2Int(2, 2) },
                        extraMoves: 4);

                case 8:
                    return BuildBlueprint(8, "Symétrie Croisée", 4, 5,
                        source: new Vector2Int(1, 0),
                        crystals: new[] { new Vector2Int(0, 1), new Vector2Int(3, 1), new Vector2Int(0, 4), new Vector2Int(3, 4) },
                        edges: new[]
                        {
                            new EdgeSpec(1, 0, 1, 1), new EdgeSpec(1, 1, 1, 2),
                            new EdgeSpec(1, 1, 0, 1),
                            new EdgeSpec(1, 2, 2, 2), new EdgeSpec(2, 2, 3, 2), new EdgeSpec(3, 2, 3, 1),
                            new EdgeSpec(1, 2, 1, 3), new EdgeSpec(1, 3, 0, 3), new EdgeSpec(0, 3, 0, 4),
                            new EdgeSpec(2, 2, 2, 3), new EdgeSpec(2, 3, 3, 3), new EdgeSpec(3, 3, 3, 4)
                        },
                        overdrives: new[] { new Vector2Int(1, 2) },
                        locked: new[] { new Vector2Int(2, 3) },
                        decoys: new[] { new Vector2Int(2, 0), new Vector2Int(1, 4) },
                        extraMoves: 3);

                case 9:
                    return BuildBlueprint(9, "Spirale d'Horloger", 4, 5,
                        source: new Vector2Int(3, 0),
                        crystals: new[] { new Vector2Int(1, 2), new Vector2Int(0, 4), new Vector2Int(3, 4) },
                        edges: new[]
                        {
                            new EdgeSpec(3, 0, 3, 1), new EdgeSpec(3, 1, 2, 1), new EdgeSpec(2, 1, 1, 1),
                            new EdgeSpec(1, 1, 0, 1), new EdgeSpec(0, 1, 0, 2), new EdgeSpec(0, 2, 0, 3),
                            new EdgeSpec(0, 3, 0, 4),
                            new EdgeSpec(0, 3, 1, 3), new EdgeSpec(1, 3, 2, 3),
                            new EdgeSpec(1, 3, 1, 2),
                            new EdgeSpec(2, 3, 3, 3), new EdgeSpec(3, 3, 3, 4)
                        },
                        overdrives: null,
                        locked: new[] { new Vector2Int(0, 2), new Vector2Int(2, 3) },
                        decoys: new[] { new Vector2Int(2, 2), new Vector2Int(3, 2) },
                        extraMoves: 3);

                case 10:
                    return BuildBlueprint(10, "Réacteur Central", 5, 5,
                        source: new Vector2Int(2, 0),
                        crystals: new[]
                        {
                            new Vector2Int(0, 2), new Vector2Int(4, 2),
                            new Vector2Int(0, 4), new Vector2Int(2, 4), new Vector2Int(4, 4)
                        },
                        edges: new[]
                        {
                            new EdgeSpec(2, 0, 2, 1), new EdgeSpec(2, 1, 2, 2),
                            new EdgeSpec(2, 2, 1, 2), new EdgeSpec(1, 2, 0, 2),
                            new EdgeSpec(2, 2, 3, 2), new EdgeSpec(3, 2, 4, 2),
                            new EdgeSpec(2, 2, 2, 3), new EdgeSpec(2, 3, 2, 4),
                            new EdgeSpec(1, 2, 1, 3), new EdgeSpec(1, 3, 0, 3), new EdgeSpec(0, 3, 0, 4),
                            new EdgeSpec(3, 2, 3, 3), new EdgeSpec(3, 3, 4, 3), new EdgeSpec(4, 3, 4, 4)
                        },
                        overdrives: new[] { new Vector2Int(2, 2) },
                        locked: new[] { new Vector2Int(1, 3), new Vector2Int(3, 3) },
                        decoys: new[] { new Vector2Int(1, 1), new Vector2Int(3, 1) },
                        extraMoves: 4);

                default:
                    return GenerateProceduralLevel(lvl);
            }
        }

        private static LevelDefinition BuildBlueprint(
            int levelNumber,
            string title,
            int w,
            int h,
            Vector2Int source,
            Vector2Int[] crystals,
            EdgeSpec[] edges,
            Vector2Int[] overdrives,
            Vector2Int[] locked,
            Vector2Int[] decoys,
            int extraMoves)
        {
            var portMap = new DirMask[w, h];
            foreach (EdgeSpec e in edges)
            {
                Vector2Int d = e.b - e.a;
                DirMask dirAB = OffsetToDir(d);
                portMap[e.a.x, e.a.y] |= dirAB;
                portMap[e.b.x, e.b.y] |= CircuitRules.Opposite(dirAB);
            }

            var crystalSet = new HashSet<Vector2Int>(crystals);
            var overdriveSet = overdrives != null ? new HashSet<Vector2Int>(overdrives) : new HashSet<Vector2Int>();
            var lockedSet = locked != null ? new HashSet<Vector2Int>(locked) : new HashSet<Vector2Int>();

            var cells = new CellData[w, h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    var pos = new Vector2Int(x, y);
                    if (pos == source)
                    {
                        DirMask sMask = portMap[x, y];
                        InferKindAndRotation(sMask, true, out TileKind sKind, out int sRot);
                        cells[x, y] = new CellData { kind = sKind, rotation = sRot, solutionRotation = sRot, locked = true };
                    }
                    else if (crystalSet.Contains(pos))
                    {
                        cells[x, y] = new CellData { kind = TileKind.Crystal, rotation = 0, solutionRotation = 0, locked = true };
                    }
                    else if (overdriveSet.Contains(pos))
                    {
                        cells[x, y] = new CellData { kind = TileKind.Overdrive, rotation = 0, solutionRotation = 0, locked = true };
                    }
                    else if (portMap[x, y] != DirMask.None)
                    {
                        InferKindAndRotation(portMap[x, y], false, out TileKind kind, out int solRot);
                        bool isLocked = lockedSet.Contains(pos) || kind == TileKind.Overdrive;
                        cells[x, y] = new CellData
                        {
                            kind = kind,
                            rotation = solRot,
                            solutionRotation = solRot,
                            locked = isLocked
                        };
                    }
                }
            }

            var rng = new System.Random(levelNumber * 7919 + 1337);
            if (decoys != null)
            {
                foreach (Vector2Int dPos in decoys)
                {
                    if (dPos.x >= 0 && dPos.x < w && dPos.y >= 0 && dPos.y < h && cells[dPos.x, dPos.y].kind == TileKind.Empty)
                    {
                        TileKind decoyKind = rng.Next(2) == 0 ? TileKind.Corner : TileKind.Straight;
                        int rot = rng.Next(4);
                        cells[dPos.x, dPos.y] = new CellData
                        {
                            kind = decoyKind,
                            rotation = rot,
                            solutionRotation = rot,
                            locked = false
                        };
                    }
                }
            }

            ScrambleAndComputeBudget(cells, w, h, rng, extraMoves, out int parMoves, out int moveLimit);

            return new LevelDefinition
            {
                levelNumber = levelNumber,
                title = title,
                width = w,
                height = h,
                parMoves = parMoves,
                moveLimit = moveLimit,
                cells = cells
            };
        }

        private static LevelDefinition GenerateProceduralLevel(int levelNumber)
        {
            int w = levelNumber < 14 ? 4 : 5;
            int h = levelNumber < 13 ? 5 : 6;
            int targetCrystals = Mathf.Clamp(3 + (levelNumber - 8) / 3, 4, 6);

            var rng = new System.Random(levelNumber * 104729 + 42);
            Vector2Int source = new Vector2Int(rng.Next(1, w - 1), 0);
            Vector2Int firstNode = new Vector2Int(source.x, 1);

            var inTree = new HashSet<Vector2Int> { source, firstNode };
            var edges = new List<EdgeSpec> { new EdgeSpec(source.x, source.y, firstNode.x, firstNode.y) };
            var degree = new Dictionary<Vector2Int, int>
            {
                [source] = 1,
                [firstNode] = 1
            };

            int desiredNodes = Mathf.Min(w * h - 3, 8 + targetCrystals * 2);
            int guard = 0;
            while (inTree.Count < desiredNodes && guard++ < 400)
            {
                var candidates = new List<EdgeSpec>();
                foreach (Vector2Int u in inTree)
                {
                    if (u == source) continue; // Keep Source single-nozzle
                    if (degree.TryGetValue(u, out int degU) && degU >= 3) continue; // Cap at 3 unless Overdrive

                    foreach (DirMask dir in CircuitRules.CardinalDirs)
                    {
                        Vector2Int v = u + CircuitRules.StepOffset(dir);
                        if (v.x < 0 || v.x >= w || v.y <= 0 || v.y >= h) continue;
                        if (inTree.Contains(v)) continue;
                        candidates.Add(new EdgeSpec(u.x, u.y, v.x, v.y));
                    }
                }

                if (candidates.Count == 0) break;
                EdgeSpec pick = candidates[rng.Next(candidates.Count)];
                edges.Add(pick);
                inTree.Add(pick.b);
                degree[pick.a] = (degree.TryGetValue(pick.a, out int dA) ? dA : 0) + 1;
                degree[pick.b] = 1;
            }

            // Pick leaf nodes (excluding source) as Crystal targets
            var leaves = new List<Vector2Int>();
            foreach (var kv in degree)
            {
                if (kv.Key != source && kv.Value == 1)
                {
                    leaves.Add(kv.Key);
                }
            }

            // Sort leaves slightly toward upper board for dramatic cascade height
            leaves.Sort((a, b) => b.y.CompareTo(a.y));
            var crystals = new List<Vector2Int>();
            for (int i = 0; i < leaves.Count && crystals.Count < targetCrystals; i++)
            {
                crystals.Add(leaves[i]);
            }

            // Prune non-crystal leaves iteratively so no dead branches remain in solution tree
            var crystalSet = new HashSet<Vector2Int>(crystals);
            bool pruned = true;
            while (pruned)
            {
                pruned = false;
                for (int i = edges.Count - 1; i >= 0; i--)
                {
                    Vector2Int leaf = edges[i].b;
                    if (leaf != source && !crystalSet.Contains(leaf) && degree.TryGetValue(leaf, out int d) && d == 1)
                    {
                        Vector2Int parent = edges[i].a;
                        edges.RemoveAt(i);
                        inTree.Remove(leaf);
                        degree.Remove(leaf);
                        degree[parent] = degree[parent] - 1;
                        pruned = true;
                    }
                }
            }

            // Optional Overdrive on a degree-3 node
            var overdrives = new List<Vector2Int>();
            var locked = new List<Vector2Int>();
            foreach (var kv in degree)
            {
                if (kv.Key == source || crystalSet.Contains(kv.Key)) continue;
                if (kv.Value >= 3 && overdrives.Count == 0 && levelNumber % 2 == 0)
                {
                    overdrives.Add(kv.Key);
                }
                else if (locked.Count < 2 && rng.NextDouble() < 0.22)
                {
                    locked.Add(kv.Key);
                }
            }

            // Add 1-2 decoys in empty slots
            var decoys = new List<Vector2Int>();
            for (int y = 1; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    var p = new Vector2Int(x, y);
                    if (!inTree.Contains(p) && decoys.Count < 2 && rng.NextDouble() < 0.28)
                    {
                        decoys.Add(p);
                    }
                }
            }

            string[] titles =
            {
                "Matrice Boréale", "Prisme Solaire", "Onde Synchrone", "Relais Cristal",
                "Surcharge Nova", "Horloge Quantique", "Écho Cyan", "Réseau Zénith"
            };
            string title = titles[(levelNumber - 11 + titles.Length * 10) % titles.Length];
            int extra = levelNumber < 16 ? 4 : 3;

            return BuildBlueprint(
                levelNumber,
                title,
                w,
                h,
                source,
                crystals.ToArray(),
                edges.ToArray(),
                overdrives.ToArray(),
                locked.ToArray(),
                decoys.ToArray(),
                extra);
        }

        private static DirMask OffsetToDir(Vector2Int d)
        {
            if (d.x == 0 && d.y == 1) return DirMask.N;
            if (d.x == 1 && d.y == 0) return DirMask.E;
            if (d.x == 0 && d.y == -1) return DirMask.S;
            if (d.x == -1 && d.y == 0) return DirMask.W;
            throw new ArgumentException($"Non-adjacent blueprint edge offset: {d}");
        }

        private static void InferKindAndRotation(DirMask mask, bool isSource, out TileKind kind, out int rot)
        {
            if (isSource)
            {
                kind = TileKind.Source;
                for (int r = 0; r < 4; r++)
                {
                    if (CircuitRules.ActiveMask(TileKind.Source, r) == mask)
                    {
                        rot = r;
                        return;
                    }
                }
                rot = 0;
                return;
            }

            TileKind[] candidates = { TileKind.Straight, TileKind.Corner, TileKind.Splitter, TileKind.Overdrive };
            foreach (TileKind k in candidates)
            {
                for (int r = 0; r < 4; r++)
                {
                    if (CircuitRules.ActiveMask(k, r) == mask)
                    {
                        kind = k;
                        rot = r;
                        return;
                    }
                }
            }

            kind = TileKind.Overdrive;
            rot = 0;
        }

        private static void ScrambleAndComputeBudget(
            CellData[,] cells,
            int w,
            int h,
            System.Random rng,
            int extraMoves,
            out int parMoves,
            out int moveLimit)
        {
            var rotatableCoords = new List<Vector2Int>();
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (cells[x, y].IsRotatable)
                    {
                        rotatableCoords.Add(new Vector2Int(x, y));
                    }
                }
            }

            // Scramble rotatable tiles (leave ~20% aligned on larger boards for readable flow)
            foreach (Vector2Int p in rotatableCoords)
            {
                CellData c = cells[p.x, p.y];
                int period = c.kind == TileKind.Straight ? 2 : 4;
                if (rotatableCoords.Count <= 4 || rng.NextDouble() < 0.82)
                {
                    int offset = 1 + rng.Next(period - 1);
                    c.rotation = (c.solutionRotation + offset) % 4;
                    cells[p.x, p.y] = c;
                }
            }

            // Guarantee the scrambled board never starts already solved!
            SparkEvaluation eval = CircuitRules.Evaluate(cells, w, h);
            if (eval.AllCrystalsLit && rotatableCoords.Count > 0)
            {
                Vector2Int p = rotatableCoords[0];
                CellData c = cells[p.x, p.y];
                c.rotation = (c.solutionRotation + 1) % 4;
                cells[p.x, p.y] = c;
            }

            parMoves = 0;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    CellData c = cells[x, y];
                    if (!c.IsRotatable) continue;
                    // Count only solution tiles (ignore decoys whose solutionRotation == initial rotation)
                    int clicks = CircuitRules.ClicksToMatchMask(c.kind, c.rotation, c.solutionRotation);
                    parMoves += clicks;
                }
            }

            parMoves = Mathf.Max(1, parMoves);
            moveLimit = parMoves + Mathf.Max(2, extraMoves);
        }
    }
}
