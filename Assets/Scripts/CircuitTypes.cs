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
        Crystal = 6,
        Bridge = 7, // Insulated cross-overpass: N<->S isolated from E<->W
        Portal = 8  // Quantum warp pair linked by portalChannel (1 or 2)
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
        public int portalChannel;     // 0 = none, 1 = Violet Warp Pair, 2 = Emerald Warp Pair

        public bool IsRotatable =>
            !locked && (kind == TileKind.Straight || kind == TileKind.Corner || kind == TileKind.Splitter);
    }

    public class LevelDefinition
    {
        public int levelNumber;
        public int chapter;
        public string title;
        public string mechanicHint;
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
        public bool isPortalWarp;
        public int portalChannel;
        public bool isBridgePass;
    }

    public class SparkEvaluation
    {
        public readonly HashSet<Vector2Int> poweredCells = new HashSet<Vector2Int>();
        public readonly HashSet<Vector2Int> overdriveCells = new HashSet<Vector2Int>();
        public readonly HashSet<Vector2Int> poweredBridgeNS = new HashSet<Vector2Int>();
        public readonly HashSet<Vector2Int> poweredBridgeEW = new HashSet<Vector2Int>();
        public readonly HashSet<Vector2Int> overdriveBridgeNS = new HashSet<Vector2Int>();
        public readonly HashSet<Vector2Int> overdriveBridgeEW = new HashSet<Vector2Int>();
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
                case TileKind.Bridge:    return DirMask.All;
                case TileKind.Portal:    return DirMask.All;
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

        public static bool IsVertical(DirMask dir) => dir == DirMask.N || dir == DirMask.S;

        public static bool HasKissingConnection(CellData[,] cells, int w, int h, Vector2Int a, DirMask dir)
        {
            Vector2Int b = a + StepOffset(dir);
            if (b.x < 0 || b.x >= w || b.y < 0 || b.y >= h) return false;

            CellData ca = cells[a.x, a.y];
            CellData cb = cells[b.x, b.y];
            if (ca.kind == TileKind.Empty || cb.kind == TileKind.Empty) return false;
            if (ca.kind == TileKind.Crystal) return false;

            DirMask maskA = ActiveMask(ca.kind, ca.rotation);
            if ((maskA & dir) == 0) return false;

            if (cb.kind == TileKind.Crystal || cb.kind == TileKind.Portal) return true;

            DirMask maskB = ActiveMask(cb.kind, cb.rotation);
            return (maskB & Opposite(dir)) != 0;
        }

        // BFS state key: (x, y, lane) where lane 0 = normal, 1 = Bridge N-S, 2 = Bridge E-W
        private struct VisitKey : IEquatable<VisitKey>
        {
            public readonly int x;
            public readonly int y;
            public readonly int lane;

            public VisitKey(int x, int y, int lane)
            {
                this.x = x;
                this.y = y;
                this.lane = lane;
            }

            public bool Equals(VisitKey other) => x == other.x && y == other.y && lane == other.lane;
            public override bool Equals(object obj) => obj is VisitKey other && Equals(other);
            public override int GetHashCode() => (x * 73856093) ^ (y * 19349663) ^ (lane * 83492791);
        }

        private struct QueueItem
        {
            public Vector2Int pos;
            public int lane;
            public int depth;
            public bool overdrive;
        }

        /// <summary>
        /// Evaluates BFS domino wave propagation from all Source cells across current rotations,
        /// supporting insulated Cross-Bridges (N-S isolated from E-W) and Quantum Warp Portals.
        /// </summary>
        public static SparkEvaluation Evaluate(CellData[,] cells, int w, int h)
        {
            var eval = new SparkEvaluation();
            var depthMap = new Dictionary<VisitKey, int>();
            var overdriveMap = new Dictionary<VisitKey, bool>();
            var portalPeers = new Dictionary<int, List<Vector2Int>>();
            var queue = new Queue<QueueItem>();

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    CellData cd = cells[x, y];
                    if (cd.kind == TileKind.Crystal)
                    {
                        eval.totalCrystals++;
                    }
                    else if (cd.kind == TileKind.Source)
                    {
                        var pos = new Vector2Int(x, y);
                        var key = new VisitKey(x, y, 0);
                        eval.poweredCells.Add(pos);
                        depthMap[key] = 0;
                        overdriveMap[key] = false;
                        queue.Enqueue(new QueueItem { pos = pos, lane = 0, depth = 0, overdrive = false });
                    }
                    else if (cd.kind == TileKind.Portal && cd.portalChannel > 0)
                    {
                        if (!portalPeers.TryGetValue(cd.portalChannel, out List<Vector2Int> list))
                        {
                            list = new List<Vector2Int>();
                            portalPeers[cd.portalChannel] = list;
                        }
                        list.Add(new Vector2Int(x, y));
                    }
                }
            }

            while (queue.Count > 0)
            {
                QueueItem item = queue.Dequeue();
                Vector2Int cur = item.pos;
                CellData cData = cells[cur.x, cur.y];
                int curDepth = item.depth;
                bool curOverdrive = item.overdrive || cData.kind == TileKind.Overdrive;

                if (curOverdrive)
                {
                    eval.overdriveCells.Add(cur);
                    if (cData.kind == TileKind.Bridge)
                    {
                        if (item.lane == 1) eval.overdriveBridgeNS.Add(cur);
                        else if (item.lane == 2) eval.overdriveBridgeEW.Add(cur);
                    }
                }

                if (cData.kind == TileKind.Crystal)
                {
                    continue;
                }

                // If we arrived at a Portal node, warp instantaneously to its unvisited twin(s) on the same channel!
                if (cData.kind == TileKind.Portal && cData.portalChannel > 0 &&
                    portalPeers.TryGetValue(cData.portalChannel, out List<Vector2Int> peers))
                {
                    foreach (Vector2Int twin in peers)
                    {
                        if (twin == cur) continue;
                        var twinKey = new VisitKey(twin.x, twin.y, 0);
                        if (!depthMap.ContainsKey(twinKey))
                        {
                            int warpDepth = curDepth + 1;
                            depthMap[twinKey] = warpDepth;
                            overdriveMap[twinKey] = curOverdrive;
                            eval.poweredCells.Add(twin);
                            if (curOverdrive) eval.overdriveCells.Add(twin);

                            eval.hops.Add(new SparkEdgeHop
                            {
                                from = cur,
                                to = twin,
                                dir = DirMask.None,
                                depth = warpDepth,
                                isOverdrive = curOverdrive,
                                hitsCrystal = false,
                                isDeadEndFizzle = false,
                                isPortalWarp = true,
                                portalChannel = cData.portalChannel,
                                isBridgePass = false
                            });

                            queue.Enqueue(new QueueItem
                            {
                                pos = twin,
                                lane = 0,
                                depth = warpDepth,
                                overdrive = curOverdrive
                            });
                        }
                    }
                }

                // Determine valid outgoing directions from this cell & lane
                DirMask outMask;
                if (cData.kind == TileKind.Bridge)
                {
                    outMask = item.lane == 1 ? (DirMask.N | DirMask.S) : (DirMask.E | DirMask.W);
                }
                else
                {
                    outMask = ActiveMask(cData.kind, cData.rotation);
                }

                foreach (DirMask dir in CardinalDirs)
                {
                    if ((outMask & dir) == 0) continue;

                    Vector2Int nxt = cur + StepOffset(dir);
                    bool inBounds = nxt.x >= 0 && nxt.x < w && nxt.y >= 0 && nxt.y < h;

                    if (!inBounds || cells[nxt.x, nxt.y].kind == TileKind.Empty)
                    {
                        // Portals are omni-directional warp pads: don't emit fizzles out of empty sides
                        if (cData.kind != TileKind.Portal)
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
                        }
                        continue;
                    }

                    CellData nData = cells[nxt.x, nxt.y];
                    if (nData.kind == TileKind.Crystal)
                    {
                        bool firstHit = eval.poweredCells.Add(nxt);
                        if (curOverdrive) eval.overdriveCells.Add(nxt);
                        var cKey = new VisitKey(nxt.x, nxt.y, 0);
                        if (firstHit)
                        {
                            depthMap[cKey] = curDepth + 1;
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
                        if (cData.kind != TileKind.Portal)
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
                        }
                        continue;
                    }

                    int nextLane = 0;
                    if (nData.kind == TileKind.Bridge)
                    {
                        nextLane = IsVertical(dir) ? 1 : 2;
                    }

                    var nextKey = new VisitKey(nxt.x, nxt.y, nextLane);
                    if (depthMap.TryGetValue(nextKey, out int existingDepth) && existingDepth <= curDepth)
                    {
                        continue;
                    }

                    bool nextOverdrive = curOverdrive || nData.kind == TileKind.Overdrive;
                    if (nextOverdrive)
                    {
                        eval.overdriveCells.Add(nxt);
                        if (nData.kind == TileKind.Bridge)
                        {
                            if (nextLane == 1) eval.overdriveBridgeNS.Add(nxt);
                            else if (nextLane == 2) eval.overdriveBridgeEW.Add(nxt);
                        }
                    }

                    eval.hops.Add(new SparkEdgeHop
                    {
                        from = cur,
                        to = nxt,
                        dir = dir,
                        depth = curDepth + 1,
                        isOverdrive = nextOverdrive,
                        hitsCrystal = false,
                        isDeadEndFizzle = false,
                        isPortalWarp = false,
                        isBridgePass = (nData.kind == TileKind.Bridge)
                    });

                    bool newlyVisited = !depthMap.ContainsKey(nextKey);
                    if (newlyVisited)
                    {
                        depthMap[nextKey] = curDepth + 1;
                        overdriveMap[nextKey] = nextOverdrive;
                        eval.poweredCells.Add(nxt);
                        if (nData.kind == TileKind.Bridge)
                        {
                            if (nextLane == 1) eval.poweredBridgeNS.Add(nxt);
                            else if (nextLane == 2) eval.poweredBridgeEW.Add(nxt);
                        }
                        queue.Enqueue(new QueueItem
                        {
                            pos = nxt,
                            lane = nextLane,
                            depth = curDepth + 1,
                            overdrive = nextOverdrive
                        });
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
