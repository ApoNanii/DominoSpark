using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace DominoSpark
{
    public enum BlastRunState
    {
        Title = 0,
        Playing = 1,
        Paused = 2,
        Clearing = 3,
        GameOver = 4
    }

    /// <summary>
    /// Domino Spark v3.0 — Addictive 8x8 Block Blast x Domino Spark Chain Reaction controller.
    /// 1-finger smooth drag & drop with thumb offset, live ghost snap & imminent line-clear highlight,
    /// Domino-wave line shattering, Golden Spark cross-zap explosions, Combo Fever Mode,
    /// Seamless Level Up progression, High Score persistence, and 4 disabled MonetizationHooks.
    /// </summary>
    public class BlockBlastController : MonoBehaviour
    {
        public const int GridSize = 8;

        private const string PrefBestScore = "DominoSparkV3_BestScore";
        private const string PrefBestLevel = "DominoSparkV3_BestLevel";

        [SerializeField] private DominoVisualTheme visualTheme;
        [SerializeField] private MonetizationHooks monetizationHooks;
        [SerializeField] private DominoBackdropController backdrop;

        public BlastRunState State { get; private set; } = BlastRunState.Title;
        public int Score { get; private set; }
        public int BestScore { get; private set; }
        public int Level { get; private set; } = 1;
        public int BestLevel { get; private set; } = 1;
        public int ComboStreak { get; private set; }
        public int LinesClearedTotal { get; private set; }
        public bool IsNewRecord { get; private set; }
        public bool IsFeverMode => ComboStreak >= 3;

        public float LevelProgressRatio
        {
            get
            {
                int prevGoal = ScoreGoalForLevel(Level - 1);
                int nextGoal = ScoreGoalForLevel(Level);
                return Mathf.Clamp01((Score - prevGoal) / (float)Mathf.Max(1, nextGoal - prevGoal));
            }
        }

        public event Action<BlastRunState> StateChanged;
        public event Action StatsChanged;
        public event Action<string, Color> CalloutTriggered;

        // Board data: 0 = empty, 1..5 = gem color (colorIndex + 1), 10 = Golden Spark Gem
        private readonly int[,] grid = new int[GridSize, GridSize];
        private readonly SpriteRenderer[,] cellRenderers = new SpriteRenderer[GridSize, GridSize];
        private readonly SpriteRenderer[,] ghostRenderers = new SpriteRenderer[GridSize, GridSize];
        private readonly SpriteRenderer[,] highlightRenderers = new SpriteRenderer[GridSize, GridSize];

        private Transform boardRoot;
        private Transform trayRoot;
        private Transform dragRoot;
        private SpriteRenderer boardOuterGold;
        private SpriteRenderer boardInnerFrame;
        private SpriteRenderer feverRimRenderer;

        private BlockPieceData[] trayPieces = new BlockPieceData[3];
        private readonly Transform[] traySlotRoots = new Transform[3];
        private readonly Vector3[] traySlotPositions = new Vector3[3];

        private float tileSize = 0.62f;
        private Vector2 gridOrigin;
        private int lastScreenW;
        private int lastScreenH;

        // Drag state
        private int draggingSlot = -1;
        private int dragGridX = -1;
        private int dragGridY = -1;
        private bool dragValid;
        private int movesSinceLastClear;
        private BlastRunState stateBeforePause = BlastRunState.Playing;

        private void Awake()
        {
            if (monetizationHooks == null) monetizationHooks = FindAnyObjectByType<MonetizationHooks>();
            if (backdrop == null) backdrop = FindAnyObjectByType<DominoBackdropController>();

            if (monetizationHooks != null)
            {
                monetizationHooks.HintGranted += ApplyHint;
                monetizationHooks.OrganizeAllGranted += ApplyBombBlast;
                monetizationHooks.ExtraMovesGranted += ApplyRevive;
            }

            BestScore = PlayerPrefs.GetInt(PrefBestScore, 0);
            BestLevel = Mathf.Max(1, PlayerPrefs.GetInt(PrefBestLevel, 1));
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            if (monetizationHooks != null)
            {
                monetizationHooks.HintGranted -= ApplyHint;
                monetizationHooks.OrganizeAllGranted -= ApplyBombBlast;
                monetizationHooks.ExtraMovesGranted -= ApplyRevive;
            }
        }

        private void Start()
        {
            BuildSceneVisuals();
            StartNewRun(enterTitle: true);
        }

        public static int ScoreGoalForLevel(int level)
        {
            if (level <= 0) return 0;
            return level * 500 + (level - 1) * level * 150;
        }

        public void StartGameFromTitle()
        {
            AudioManager.Instance?.PlayUiTap();
            Time.timeScale = 1f;
            AudioManager.Instance?.SetPausedDuck(false);
            StartNewRun(enterTitle: false);
        }

        public void ReturnToTitle()
        {
            AudioManager.Instance?.PlayUiTap();
            Time.timeScale = 1f;
            AudioManager.Instance?.SetPausedDuck(false);
            StartNewRun(enterTitle: true);
        }

        public void RestartRun()
        {
            AudioManager.Instance?.PlayUiTap();
            Time.timeScale = 1f;
            AudioManager.Instance?.SetPausedDuck(false);
            StartNewRun(enterTitle: false);
        }

        public void SetPaused(bool paused)
        {
            if (paused)
            {
                if (State != BlastRunState.Playing && State != BlastRunState.Title) return;
                stateBeforePause = State;
                Time.timeScale = 0f;
                AudioManager.Instance?.SetPausedDuck(true);
                SetState(BlastRunState.Paused);
            }
            else
            {
                if (State != BlastRunState.Paused) return;
                Time.timeScale = 1f;
                AudioManager.Instance?.SetPausedDuck(false);
                SetState(stateBeforePause);
            }
        }

        public void StartNewRun(bool enterTitle)
        {
            StopAllCoroutines();
            CancelDrag();
            SparkFxManager.Instance?.ClearAllFx();

            Score = 0;
            Level = 1;
            ComboStreak = 0;
            LinesClearedTotal = 0;
            movesSinceLastClear = 0;
            IsNewRecord = false;

            for (int y = 0; y < GridSize; y++)
                for (int x = 0; x < GridSize; x++)
                    grid[x, y] = 0;

            // Seed a colorful, inviting starter pattern (4-6 scattered gems + 1 Golden Spark) so board looks alive on frame 1!
            SeedStarterPattern();
            RefreshAllBoardCells();

            trayPieces = BlockShapes.GenerateFairTray(grid, GridSize, Level);
            RebuildTrayVisuals(animateDeal: !enterTitle);
            ClearGhostsAndHighlights();

            backdrop?.SetChapterAndCharge(1, 0.25f);
            SetState(enterTitle ? BlastRunState.Title : BlastRunState.Playing);
            StatsChanged?.Invoke();
        }

        private void SeedStarterPattern()
        {
            // A neat symmetric playful cluster with an imminent easy clear opportunity for instant dopamine!
            int[,] pattern =
            {
                { 1, 2, 0 }, { 2, 2, 3 }, { 5, 2, 1 }, { 6, 2, 4 },
                { 2, 5, 2 }, { 3, 5, 10 }, { 4, 5, 0 }, { 5, 5, 3 }
            };
            for (int i = 0; i < pattern.GetLength(0); i++)
            {
                int x = pattern[i, 0];
                int y = pattern[i, 1];
                int v = pattern[i, 2];
                grid[x, y] = v == 10 ? 10 : (v + 1);
            }
        }

        private void Update()
        {
            if (Screen.width != lastScreenW || Screen.height != lastScreenH)
            {
                LayoutBoardAndTray();
            }

            if (feverRimRenderer != null)
            {
                if (IsFeverMode)
                {
                    float pulse = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 7f);
                    Color fc = Color.Lerp(DominoPalette.StarGold, DominoPalette.OverdriveMagenta, pulse);
                    fc.a = 0.85f;
                    feverRimRenderer.color = fc;
                }
                else
                {
                    Color c = DominoPalette.StarGold;
                    c.a = 0.35f;
                    feverRimRenderer.color = c;
                }
            }

            if (State != BlastRunState.Playing)
            {
                if (draggingSlot >= 0) CancelDrag();
                return;
            }

            HandlePointerDrag();
        }

        private void HandlePointerDrag()
        {
            Pointer pointer = Pointer.current;
            if (pointer == null) return;
            Camera cam = Camera.main;
            if (cam == null) return;

            Vector2 screenPos = pointer.position.ReadValue();
            Vector3 world = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -cam.transform.position.z));
            world.z = 0f;

            if (pointer.press.wasPressedThisFrame)
            {
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(pointer.deviceId))
                {
                    return;
                }

                int hitSlot = FindTraySlotAtWorld(world);
                if (hitSlot >= 0 && !trayPieces[hitSlot].used)
                {
                    BeginDrag(hitSlot, world);
                }
            }
            else if (draggingSlot >= 0 && pointer.press.isPressed)
            {
                UpdateDrag(world);
            }
            else if (draggingSlot >= 0 && pointer.press.wasReleasedThisFrame)
            {
                EndDrag();
            }
        }

        private int FindTraySlotAtWorld(Vector3 world)
        {
            int best = -1;
            float bestDist = 1.25f;
            for (int i = 0; i < 3; i++)
            {
                if (trayPieces[i].used) continue;
                float d = Vector2.Distance(world, traySlotPositions[i]);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = i;
                }
            }
            return best;
        }

        private void BeginDrag(int slot, Vector3 world)
        {
            draggingSlot = slot;
            if (traySlotRoots[slot] != null) traySlotRoots[slot].gameObject.SetActive(false);

            BuildDragVisual(trayPieces[slot]);
            AudioManager.Instance?.PlayUiTap();
            UpdateDrag(world);
        }

        private void UpdateDrag(Vector3 world)
        {
            if (draggingSlot < 0 || dragRoot == null) return;

            // Lift piece cleanly above thumb (+1.35f) so finger never blocks visibility!
            Vector3 lifted = new Vector3(world.x, world.y + 1.35f, -0.5f);
            dragRoot.position = lifted;

            BlockPieceData piece = trayPieces[draggingSlot];
            Vector2 centerOff = BlockShapes.GetShapeCenterOffset(piece.shapeIndex);

            // Compute grid anchor from piece center
            float rawGx = (lifted.x - gridOrigin.x) / tileSize - centerOff.x;
            float rawGy = (lifted.y - gridOrigin.y) / tileSize - centerOff.y;
            int gx = Mathf.RoundToInt(rawGx);
            int gy = Mathf.RoundToInt(rawGy);

            bool valid = BlockShapes.CanPlace(grid, GridSize, piece.shapeIndex, gx, gy);
            dragValid = valid;
            dragGridX = gx;
            dragGridY = gy;

            ClearGhostsAndHighlights();
            if (valid)
            {
                ShowGhostAndLineClearPreview(piece, gx, gy);
            }
        }

        private void EndDrag()
        {
            int slot = draggingSlot;
            bool valid = dragValid;
            int gx = dragGridX;
            int gy = dragGridY;

            ClearDragVisual();
            ClearGhostsAndHighlights();
            draggingSlot = -1;

            if (valid && slot >= 0)
            {
                PlacePiece(slot, gx, gy);
            }
            else if (slot >= 0 && traySlotRoots[slot] != null)
            {
                traySlotRoots[slot].gameObject.SetActive(true);
                AudioManager.Instance?.PlayUndo();
            }
        }

        private void CancelDrag()
        {
            if (draggingSlot >= 0 && traySlotRoots[draggingSlot] != null)
            {
                traySlotRoots[draggingSlot].gameObject.SetActive(true);
            }
            ClearDragVisual();
            ClearGhostsAndHighlights();
            draggingSlot = -1;
            dragValid = false;
        }

        /// <summary>
        /// Places a tray piece at (gx, gy), awards points, and triggers Domino Spark line/column clears.
        /// Public so automated Play Mode verification can drive real placements cleanly.
        /// </summary>
        public bool PlacePiece(int slot, int gx, int gy)
        {
            if (State != BlastRunState.Playing) return false;
            if (slot < 0 || slot >= 3 || trayPieces[slot].used) return false;

            BlockPieceData piece = trayPieces[slot];
            if (!BlockShapes.CanPlace(grid, GridSize, piece.shapeIndex, gx, gy)) return false;

            Vector2Int[] cells = BlockShapes.All[piece.shapeIndex];
            for (int i = 0; i < cells.Length; i++)
            {
                int cx = gx + cells[i].x;
                int cy = gy + cells[i].y;
                bool isSpark = (i == piece.sparkCellIndex);
                grid[cx, cy] = isSpark ? 10 : (piece.colorIndex + 1);
                RefreshCellVisual(cx, cy, animatePop: true);
            }

            trayPieces[slot].used = true;
            if (traySlotRoots[slot] != null) traySlotRoots[slot].gameObject.SetActive(false);

            AddScore(cells.Length * 10);
            AudioManager.Instance?.PlayRotate();
            SparkFxManager.Instance?.SpawnTouchRipple(
                CellToWorld(gx, gy),
                DominoVisualTheme.GetGemAccentColor(piece.colorIndex, piece.sparkCellIndex >= 0));

            StartCoroutine(ResolveBoardAfterPlacementRoutine());
            return true;
        }

        private IEnumerator ResolveBoardAfterPlacementRoutine()
        {
            // 1. Find all completed rows & columns
            var fullRows = new List<int>();
            var fullCols = new List<int>();

            for (int y = 0; y < GridSize; y++)
            {
                bool full = true;
                for (int x = 0; x < GridSize; x++)
                    if (grid[x, y] == 0) { full = false; break; }
                if (full) fullRows.Add(y);
            }

            for (int x = 0; x < GridSize; x++)
            {
                bool full = true;
                for (int y = 0; y < GridSize; y++)
                    if (grid[x, y] == 0) { full = false; break; }
                if (full) fullCols.Add(x);
            }

            int totalLines = fullRows.Count + fullCols.Count;

            if (totalLines > 0)
            {
                SetState(BlastRunState.Clearing);
                movesSinceLastClear = 0;
                ComboStreak++;
                LinesClearedTotal += totalLines;

                var toClear = new List<Vector2Int>();
                var seen = new HashSet<Vector2Int>();
                var sparkTriggers = new List<Vector2Int>();

                foreach (int r in fullRows)
                {
                    for (int x = 0; x < GridSize; x++)
                    {
                        var p = new Vector2Int(x, r);
                        if (seen.Add(p))
                        {
                            toClear.Add(p);
                            if (grid[x, r] == 10) sparkTriggers.Add(p);
                        }
                    }
                }
                foreach (int c in fullCols)
                {
                    for (int y = 0; y < GridSize; y++)
                    {
                        var p = new Vector2Int(c, y);
                        if (seen.Add(p))
                        {
                            toClear.Add(p);
                            if (grid[c, y] == 10) sparkTriggers.Add(p);
                        }
                    }
                }

                // Trigger Golden Domino Spark cross-zap chain reaction!
                bool hadSparkChain = sparkTriggers.Count > 0;
                foreach (Vector2Int sp in sparkTriggers)
                {
                    Vector3 spPos = CellToWorld(sp.x, sp.y);
                    SparkFxManager.Instance?.SpawnBeamHop(CellToWorld(0, sp.y), CellToWorld(GridSize - 1, sp.y), true, false, 0.14f);
                    SparkFxManager.Instance?.SpawnBeamHop(CellToWorld(sp.x, 0), CellToWorld(sp.x, GridSize - 1), true, false, 0.14f);
                    SparkFxManager.Instance?.SpawnShockwave(spPos, DominoPalette.HdrGold(1.8f), 2.4f, 0.38f);
                    AudioManager.Instance?.PlayOverdriveSurge();

                    // Zap full cross (+ 3x3 center) around Spark Gem!
                    for (int k = 0; k < GridSize; k++)
                    {
                        var px = new Vector2Int(k, sp.y);
                        if (grid[px.x, px.y] != 0 && seen.Add(px)) toClear.Add(px);
                        var py = new Vector2Int(sp.x, k);
                        if (grid[py.x, py.y] != 0 && seen.Add(py)) toClear.Add(py);
                    }
                }

                // Domino-wave shattering animation!
                int noteIdx = 0;
                for (int i = 0; i < toClear.Count; i++)
                {
                    Vector2Int p = toClear[i];
                    int val = grid[p.x, p.y];
                    if (val == 0) continue;

                    Color fxCol = DominoVisualTheme.GetGemAccentColor(val - 1, val == 10);
                    Vector3 wPos = CellToWorld(p.x, p.y);
                    grid[p.x, p.y] = 0;
                    RefreshCellVisual(p.x, p.y, animatePop: false);

                    SparkFxManager.Instance?.SpawnBurst(wPos, fxCol, 10, 1.15f);
                    if (i % 2 == 0)
                    {
                        AudioManager.Instance?.PlayCrystalNote(noteIdx++, totalLines >= 2 || hadSparkChain);
                    }
                    yield return new WaitForSeconds(0.024f);
                }

                int lineBonus = totalLines * totalLines * 100 * ComboStreak + (hadSparkChain ? 250 : 0);
                AddScore(lineBonus);

                // Big juicy feedback & callouts
                backdrop?.TriggerSurgeGlow(totalLines >= 2 || hadSparkChain ? 1.1f : 0.6f);
                SparkFxManager.Instance?.TriggerCameraShake(totalLines >= 2 || hadSparkChain ? 0.12f : 0.06f, 0.18f);
                if (totalLines >= 2 || hadSparkChain)
                {
                    SparkFxManager.Instance?.TriggerScreenFlash(hadSparkChain ? DominoPalette.StarGold : DominoPalette.ElectricCyan, 0.25f, 0.14f);
                    SparkFxManager.Instance?.TriggerHitStop(0.04f);
                    SparkFxManager.Instance?.PunchCameraZoom(0.18f, 0.40f);
                }

                string callout = hadSparkChain
                    ? $"DOMINO SPARK ! +{lineBonus}"
                    : (totalLines >= 3 ? $"INCROYABLE ×{totalLines} !" :
                       totalLines == 2 ? $"DOUBLE BLAST ! +{lineBonus}" :
                       ComboStreak >= 2 ? $"COMBO ×{ComboStreak} !" : "SUPER !");
                Color callCol = hadSparkChain ? DominoPalette.StarGold : (ComboStreak >= 3 ? DominoPalette.OverdriveMagenta : DominoPalette.ElectricCyan);
                CalloutTriggered?.Invoke(callout, callCol);
                SparkFxManager.Instance?.SpawnFloatingPopup(new Vector3(0f, 0.4f, 0f), $"+{lineBonus}", callCol);

                SetState(BlastRunState.Playing);
            }
            else
            {
                movesSinceLastClear++;
                if (movesSinceLastClear >= 3)
                {
                    ComboStreak = 0;
                }
            }

            // 2. Check if all 3 tray pieces used -> deal 3 fresh fair pieces!
            bool allUsed = true;
            for (int i = 0; i < 3; i++)
                if (!trayPieces[i].used) { allUsed = false; break; }

            if (allUsed)
            {
                trayPieces = BlockShapes.GenerateFairTray(grid, GridSize, Level);
                RebuildTrayVisuals(animateDeal: true);
            }

            // 3. Check Game Over (no remaining tray piece fits!)
            bool anyFits = false;
            for (int i = 0; i < 3; i++)
            {
                if (!trayPieces[i].used && BlockShapes.HasAnyValidPlacement(grid, GridSize, trayPieces[i].shapeIndex))
                {
                    anyFits = true;
                    break;
                }
            }

            StatsChanged?.Invoke();

            if (!anyFits)
            {
                yield return new WaitForSecondsRealtime(0.25f);
                monetizationHooks?.OnOutOfMoves();
                AudioManager.Instance?.PlayOutOfMoves();
                SetState(BlastRunState.GameOver);
            }
        }

        private void AddScore(int delta)
        {
            Score += delta;
            if (Score > BestScore)
            {
                BestScore = Score;
                IsNewRecord = true;
                PlayerPrefs.SetInt(PrefBestScore, BestScore);
            }

            while (Score >= ScoreGoalForLevel(Level))
            {
                Level++;
                if (Level > BestLevel)
                {
                    BestLevel = Level;
                    PlayerPrefs.SetInt(PrefBestLevel, BestLevel);
                }
                monetizationHooks?.OnLevelComplete();
                AudioManager.Instance?.PlayWin();
                SparkFxManager.Instance?.SpawnVictoryConfetti(new Vector3(0f, 0.5f, 0f));
                CalloutTriggered?.Invoke($"NIVEAU {Level} !", DominoPalette.StarGold);
            }

            backdrop?.SetChapterAndCharge(((Level - 1) % 5) + 1, LevelProgressRatio);
            StatsChanged?.Invoke();
        }

        // ==================== MONETIZATION HOOK HANDLERS ====================
        public void ApplyHint()
        {
            if (State != BlastRunState.Playing) return;
            HintPlacement best = BlockShapes.FindBestPlacement(grid, GridSize, trayPieces);
            if (!best.found) return;

            ClearGhostsAndHighlights();
            ShowGhostAndLineClearPreview(trayPieces[best.traySlot], best.gridX, best.gridY);
            AudioManager.Instance?.PlayConnect(4);
            CalloutTriggered?.Invoke("INDICE AFFICHÉ", DominoPalette.ElectricCyan);
        }

        public void ApplyBombBlast()
        {
            if (State != BlastRunState.Playing) return;

            // Find the 3x3 region with the most occupied blocks and detonate it!
            int bestX = 3, bestY = 3, bestCount = -1;
            for (int cy = 1; cy < GridSize - 1; cy++)
            {
                for (int cx = 1; cx < GridSize - 1; cx++)
                {
                    int cnt = 0;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                            if (grid[cx + dx, cy + dy] != 0) cnt++;
                    if (cnt > bestCount) { bestCount = cnt; bestX = cx; bestY = cy; }
                }
            }

            if (bestCount <= 0) return;

            Vector3 center = CellToWorld(bestX, bestY);
            SparkFxManager.Instance?.SpawnShockwave(center, DominoPalette.HdrMagenta(2.0f), 2.5f, 0.36f);
            SparkFxManager.Instance?.TriggerCameraShake(0.11f, 0.20f);
            AudioManager.Instance?.PlayOverdriveSurge();

            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    int x = bestX + dx;
                    int y = bestY + dy;
                    if (grid[x, y] != 0)
                    {
                        Color fxCol = DominoVisualTheme.GetGemAccentColor(grid[x, y] - 1, grid[x, y] == 10);
                        grid[x, y] = 0;
                        RefreshCellVisual(x, y, false);
                        SparkFxManager.Instance?.SpawnBurst(CellToWorld(x, y), fxCol, 10, 1.2f);
                    }
                }
            }

            AddScore(bestCount * 25);
            CalloutTriggered?.Invoke("BOMBE 3×3 !", DominoPalette.OverdriveMagenta);
        }

        public void ApplyRevive()
        {
            if (State != BlastRunState.GameOver) return;

            // Clear 4x4 center zone with fireworks & deal 3 fresh fair pieces
            for (int y = 2; y <= 5; y++)
            {
                for (int x = 2; x <= 5; x++)
                {
                    if (grid[x, y] != 0)
                    {
                        grid[x, y] = 0;
                        RefreshCellVisual(x, y, false);
                        SparkFxManager.Instance?.SpawnBurst(CellToWorld(x, y), DominoPalette.StarGold, 8, 1.1f);
                    }
                }
            }

            trayPieces = BlockShapes.GenerateFairTray(grid, GridSize, Level);
            RebuildTrayVisuals(animateDeal: true);
            AudioManager.Instance?.PlaySparkLaunch();
            SetState(BlastRunState.Playing);
            StatsChanged?.Invoke();
            CalloutTriggered?.Invoke("SECONDE CHANCE !", DominoPalette.ElectricCyan);
        }

        /// <summary>
        /// Automated verification helper: places the best available piece from the tray.
        /// </summary>
        public bool PlaceBestPieceForVerification()
        {
            HintPlacement best = BlockShapes.FindBestPlacement(grid, GridSize, trayPieces);
            if (!best.found) return false;
            return PlacePiece(best.traySlot, best.gridX, best.gridY);
        }

        // ==================== VISUAL CONSTRUCTION ====================
        private void BuildSceneVisuals()
        {
            var bGo = new GameObject("BlastBoardRoot");
            bGo.transform.SetParent(transform, false);
            boardRoot = bGo.transform;

            var tGo = new GameObject("TrayRoot");
            tGo.transform.SetParent(transform, false);
            trayRoot = tGo.transform;

            // Chunky 3D-extruded golden/royal board frame
            boardOuterGold = CreateSlicedSprite(boardRoot, "BoardOuterGold", ProceduralSprites.RoundedRect(128, 24, 128f), DominoPalette.Hex("#1A2459"), -4);
            boardInnerFrame = CreateSlicedSprite(boardRoot, "BoardInnerFrame", ProceduralSprites.RoundedRect(128, 20, 128f), DominoPalette.Hex("#0E1538"), -3);
            feverRimRenderer = CreateSlicedSprite(boardRoot, "BoardGoldRim", ProceduralSprites.RoundedOutline(128, 24, 4.0f, 128f), new Color(1f, 0.80f, 0.28f, 0.45f), -2);

            Sprite slotSp = ProceduralSprites.RoundedRect(64, 12, 64f);
            for (int y = 0; y < GridSize; y++)
            {
                for (int x = 0; x < GridSize; x++)
                {
                    // Recessed dark sapphire well
                    var wellGo = new GameObject($"Well_{x}_{y}");
                    wellGo.transform.SetParent(boardRoot, false);
                    var wellSr = wellGo.AddComponent<SpriteRenderer>();
                    wellSr.sprite = slotSp;
                    wellSr.color = DominoPalette.Hex("#182356");
                    wellSr.sortingOrder = -1;

                    // Placed gem block
                    var cellGo = new GameObject($"Cell_{x}_{y}");
                    cellGo.transform.SetParent(boardRoot, false);
                    var cellSr = cellGo.AddComponent<SpriteRenderer>();
                    cellSr.sortingOrder = 5;
                    cellSr.enabled = false;
                    cellRenderers[x, y] = cellSr;

                    // Ghost preview block
                    var ghostGo = new GameObject($"Ghost_{x}_{y}");
                    ghostGo.transform.SetParent(boardRoot, false);
                    var ghostSr = ghostGo.AddComponent<SpriteRenderer>();
                    ghostSr.sortingOrder = 4;
                    ghostSr.enabled = false;
                    ghostRenderers[x, y] = ghostSr;

                    // Imminent line-clear golden shimmer overlay
                    var hlGo = new GameObject($"Highlight_{x}_{y}");
                    hlGo.transform.SetParent(boardRoot, false);
                    var hlSr = hlGo.AddComponent<SpriteRenderer>();
                    hlSr.sprite = slotSp;
                    hlSr.color = new Color(1f, 0.90f, 0.35f, 0.45f);
                    hlSr.sortingOrder = 10;
                    hlSr.enabled = false;
                    highlightRenderers[x, y] = hlSr;
                }
            }

            LayoutBoardAndTray();
        }

        private void LayoutBoardAndTray()
        {
            lastScreenW = Screen.width;
            lastScreenH = Screen.height;

            Camera cam = Camera.main;
            float ortho = cam != null ? cam.orthographicSize : 5.5f;
            float aspect = (cam != null && cam.aspect > 0.05f) ? cam.aspect : (9f / 16f);
            float worldW = ortho * 2f * aspect;

            float maxBoardW = worldW * 0.90f;
            tileSize = Mathf.Min(maxBoardW / GridSize, 0.66f);

            float totalW = GridSize * tileSize;
            Vector2 boardCenter = new Vector2(0f, 0.65f);

            gridOrigin = new Vector2(
                boardCenter.x - totalW * 0.5f + tileSize * 0.5f,
                boardCenter.y - totalW * 0.5f + tileSize * 0.5f);

            if (boardOuterGold != null)
            {
                boardOuterGold.transform.position = new Vector3(boardCenter.x, boardCenter.y - 0.05f, 0f);
                boardOuterGold.size = new Vector2(totalW + 0.42f, totalW + 0.46f);
            }
            if (boardInnerFrame != null)
            {
                boardInnerFrame.transform.position = new Vector3(boardCenter.x, boardCenter.y, 0f);
                boardInnerFrame.size = new Vector2(totalW + 0.28f, totalW + 0.28f);
            }
            if (feverRimRenderer != null)
            {
                feverRimRenderer.transform.position = new Vector3(boardCenter.x, boardCenter.y, 0f);
                feverRimRenderer.size = new Vector2(totalW + 0.36f, totalW + 0.36f);
            }

            // Position wells, cells, ghosts, highlights
            for (int y = 0; y < GridSize; y++)
            {
                for (int x = 0; x < GridSize; x++)
                {
                    Vector3 pos = CellToWorld(x, y);
                    Transform well = boardRoot.Find($"Well_{x}_{y}");
                    if (well != null)
                    {
                        well.position = pos;
                        well.localScale = Vector3.one * (tileSize * 0.90f);
                    }
                    if (cellRenderers[x, y] != null) cellRenderers[x, y].transform.position = pos;
                    if (ghostRenderers[x, y] != null) ghostRenderers[x, y].transform.position = pos;
                    if (highlightRenderers[x, y] != null)
                    {
                        highlightRenderers[x, y].transform.position = pos;
                        highlightRenderers[x, y].transform.localScale = Vector3.one * (tileSize * 0.96f);
                    }
                }
            }

            // 3 Tray slots right below the 8x8 board
            float trayY = boardCenter.y - totalW * 0.5f - 1.38f;
            float spacing = Mathf.Min(worldW * 0.30f, 1.85f);
            for (int i = 0; i < 3; i++)
            {
                traySlotPositions[i] = new Vector3((i - 1) * spacing, trayY, 0f);
                if (traySlotRoots[i] != null)
                {
                    traySlotRoots[i].position = traySlotPositions[i];
                }
            }
        }

        private void RebuildTrayVisuals(bool animateDeal)
        {
            for (int i = 0; i < 3; i++)
            {
                if (traySlotRoots[i] != null)
                {
                    Destroy(traySlotRoots[i].gameObject);
                    traySlotRoots[i] = null;
                }

                if (trayPieces[i].used) continue;

                var slotGo = new GameObject($"TrayPiece_{i}");
                slotGo.transform.SetParent(trayRoot, false);
                slotGo.transform.position = traySlotPositions[i];
                traySlotRoots[i] = slotGo.transform;

                float miniTile = tileSize * 0.56f;
                PopulatePieceBlocks(slotGo.transform, trayPieces[i], miniTile, 12, 1f);

                if (animateDeal && gameObject.activeInHierarchy)
                {
                    StartCoroutine(PopScaleRoutine(slotGo.transform, Vector3.one, 0.24f, i * 0.06f));
                }
            }
        }

        private void BuildDragVisual(BlockPieceData piece)
        {
            ClearDragVisual();
            var go = new GameObject("DraggingPiece");
            go.transform.SetParent(transform, false);
            dragRoot = go.transform;
            PopulatePieceBlocks(dragRoot, piece, tileSize, 30, 1f);
        }

        private void ClearDragVisual()
        {
            if (dragRoot != null)
            {
                Destroy(dragRoot.gameObject);
                dragRoot = null;
            }
        }

        private void PopulatePieceBlocks(Transform parent, BlockPieceData piece, float cellScale, int sortingOrder, float alpha)
        {
            Vector2Int[] cells = BlockShapes.All[piece.shapeIndex];
            Vector2 center = BlockShapes.GetShapeCenterOffset(piece.shapeIndex);

            for (int i = 0; i < cells.Length; i++)
            {
                bool isSpark = (i == piece.sparkCellIndex);
                Sprite sp = visualTheme != null ? visualTheme.GetGemSprite(piece.colorIndex, isSpark) : null;
                if (sp == null) sp = ProceduralSprites.RoundedRect(128, 24, 128f);

                var bGo = new GameObject($"Block_{i}");
                bGo.transform.SetParent(parent, false);
                bGo.transform.localPosition = new Vector3((cells[i].x - center.x) * cellScale, (cells[i].y - center.y) * cellScale, 0f);
                var sr = bGo.AddComponent<SpriteRenderer>();
                sr.sprite = sp;
                sr.sortingOrder = sortingOrder;
                sr.color = (visualTheme != null && visualTheme.HasCustomSprites)
                    ? new Color(1f, 1f, 1f, alpha)
                    : new Color(DominoVisualTheme.GetGemAccentColor(piece.colorIndex, isSpark).r,
                                DominoVisualTheme.GetGemAccentColor(piece.colorIndex, isSpark).g,
                                DominoVisualTheme.GetGemAccentColor(piece.colorIndex, isSpark).b, alpha);
                FitSpriteToSize(sr, cellScale * 0.94f);
            }
        }

        private void ShowGhostAndLineClearPreview(BlockPieceData piece, int gx, int gy)
        {
            Vector2Int[] cells = BlockShapes.All[piece.shapeIndex];
            for (int i = 0; i < cells.Length; i++)
            {
                int cx = gx + cells[i].x;
                int cy = gy + cells[i].y;
                bool isSpark = (i == piece.sparkCellIndex);
                SpriteRenderer gSr = ghostRenderers[cx, cy];
                if (gSr != null)
                {
                    Sprite sp = visualTheme != null ? visualTheme.GetGemSprite(piece.colorIndex, isSpark) : ProceduralSprites.RoundedRect(128, 24, 128f);
                    gSr.sprite = sp;
                    gSr.color = new Color(1f, 1f, 1f, 0.42f);
                    FitSpriteToSize(gSr, tileSize * 0.94f);
                    gSr.enabled = true;
                }
            }

            // Highlight any row or column that WILL clear upon drop!
            for (int r = 0; r < GridSize; r++)
            {
                bool full = true;
                for (int c = 0; c < GridSize; c++)
                    if (grid[c, r] == 0 && !PieceCoversCell(cells, gx, gy, c, r)) { full = false; break; }
                if (full)
                {
                    for (int c = 0; c < GridSize; c++)
                        if (highlightRenderers[c, r] != null) highlightRenderers[c, r].enabled = true;
                }
            }
            for (int c = 0; c < GridSize; c++)
            {
                bool full = true;
                for (int r = 0; r < GridSize; r++)
                    if (grid[c, r] == 0 && !PieceCoversCell(cells, gx, gy, c, r)) { full = false; break; }
                if (full)
                {
                    for (int r = 0; r < GridSize; r++)
                        if (highlightRenderers[c, r] != null) highlightRenderers[c, r].enabled = true;
                }
            }
        }

        private static bool PieceCoversCell(Vector2Int[] cells, int gx, int gy, int x, int y)
        {
            for (int i = 0; i < cells.Length; i++)
                if (gx + cells[i].x == x && gy + cells[i].y == y) return true;
            return false;
        }

        private void ClearGhostsAndHighlights()
        {
            for (int y = 0; y < GridSize; y++)
            {
                for (int x = 0; x < GridSize; x++)
                {
                    if (ghostRenderers[x, y] != null) ghostRenderers[x, y].enabled = false;
                    if (highlightRenderers[x, y] != null) highlightRenderers[x, y].enabled = false;
                }
            }
        }

        private void RefreshAllBoardCells()
        {
            for (int y = 0; y < GridSize; y++)
                for (int x = 0; x < GridSize; x++)
                    RefreshCellVisual(x, y, animatePop: false);
        }

        private void RefreshCellVisual(int x, int y, bool animatePop)
        {
            SpriteRenderer sr = cellRenderers[x, y];
            if (sr == null) return;

            int val = grid[x, y];
            if (val == 0)
            {
                sr.enabled = false;
                return;
            }

            bool isSpark = (val == 10);
            int colorIdx = isSpark ? 0 : (val - 1);
            Sprite sp = visualTheme != null ? visualTheme.GetGemSprite(colorIdx, isSpark) : null;
            if (sp == null) sp = ProceduralSprites.RoundedRect(128, 24, 128f);

            sr.sprite = sp;
            sr.color = (visualTheme != null && visualTheme.HasCustomSprites)
                ? Color.white
                : DominoVisualTheme.GetGemAccentColor(colorIdx, isSpark);
            sr.enabled = true;

            FitSpriteToSize(sr, tileSize * 0.94f);
            if (animatePop && gameObject.activeInHierarchy)
            {
                Vector3 targetScale = sr.transform.localScale;
                StartCoroutine(PopScaleRoutine(sr.transform, targetScale, 0.16f, 0f));
            }
        }

        private static IEnumerator PopScaleRoutine(Transform tr, Vector3 targetScale, float duration, float delay)
        {
            if (tr == null) yield break;
            if (delay > 0f)
            {
                tr.localScale = Vector3.zero;
                yield return new WaitForSecondsRealtime(delay);
            }
            yield return Ease.Tween(duration, t =>
            {
                if (tr != null) tr.localScale = targetScale * Ease.OutBack(t);
            }, null, unscaled: true);
            if (tr != null) tr.localScale = targetScale;
        }

        public Vector3 CellToWorld(int x, int y)
        {
            return new Vector3(gridOrigin.x + x * tileSize, gridOrigin.y + y * tileSize, 0f);
        }

        private static SpriteRenderer CreateSlicedSprite(Transform parent, string name, Sprite sp, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        private static void FitSpriteToSize(SpriteRenderer sr, float desiredSize)
        {
            if (sr == null || sr.sprite == null) return;
            Vector2 b = sr.sprite.bounds.size;
            float maxAxis = Mathf.Max(b.x, b.y, 0.001f);
            float s = desiredSize / maxAxis;
            sr.transform.localScale = new Vector3(s, s, 1f);
        }

        private void SetState(BlastRunState next)
        {
            if (State == next) return;
            State = next;
            StateChanged?.Invoke(State);
        }
    }
}
