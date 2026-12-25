using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace DominoSpark
{
    public enum RunState
    {
        Title = 0,
        Ready = 1,
        Playing = 2,
        Paused = 3,
        Sparking = 4,
        Won = 5,
        OutOfMoves = 6
    }

    public struct WinSummary
    {
        public int levelNumber;
        public int chapter;
        public int stars;
        public int baseScore;
        public int moveBonus;
        public float streakMultiplier;
        public int totalLevelScore;
        public int streakCount;
    }

    /// <summary>
    /// Single authoritative gameplay & run-state owner for Domino Spark:
    /// manages Title/Playing/Paused/Sparking/Won/OutOfMoves states, 1-finger touch input,
    /// live continuous circuit evaluation & energy pulse beads, Undo stack, Win Streak,
    /// Level 1 animated hand tutorial, Bridge/Portal/Overdrive cascades, and PlayerPrefs persistence.
    /// </summary>
    public class DominoBoardController : MonoBehaviour
    {
        private const string PrefCurrentLevel = "DominoSpark_Level";
        private const string PrefHighestLevel = "DominoSpark_HighestLevel";
        private const string PrefTotalScore   = "DominoSpark_TotalScore";
        private const string PrefStreak       = "DominoSpark_Streak";
        private const string PrefBestStreak   = "DominoSpark_BestStreak";

        private struct MoveRecord
        {
            public int x;
            public int y;
            public int previousRotation;
        }

        [SerializeField] private DominoVisualTheme visualTheme;
        [SerializeField] private MonetizationHooks monetizationHooks;
        [SerializeField] private DominoBackdropController backdrop;
        [SerializeField] private TutorialHandView tutorialHand;

        public RunState State { get; private set; } = RunState.Title;
        public LevelDefinition CurrentLevel { get; private set; }
        public int CurrentLevelNumber { get; private set; } = 1;
        public int HighestUnlockedLevel { get; private set; } = 1;
        public int MovesRemaining { get; private set; }
        public int MovesUsed { get; private set; }
        public int LitCrystalsCount { get; private set; }
        public int TotalCrystalsCount { get; private set; }
        public int LastLevelScore { get; private set; }
        public int LastEarnedStars { get; private set; }
        public int TotalSavedScore { get; private set; }
        public int CurrentStreak { get; private set; }
        public int BestStreak { get; private set; }
        public bool CanUndo => State == RunState.Playing && undoStack.Count > 0;

        public event Action<RunState> StateChanged;
        public event Action BoardStatsChanged;
        public event Action<WinSummary> LevelWon;
        public event Action<string> MechanicHintTriggered;

        private Transform boardRoot;
        private SpriteRenderer chassisRenderer;
        private SpriteRenderer chassisBorderRenderer;
        private SpriteRenderer chassisGlowRimRenderer;
        private TileView[,] tileViews;
        private float tileSize = 1f;
        private Vector2 gridOrigin;
        private int lastScreenW;
        private int lastScreenH;
        private Coroutine cascadeRoutine;
        private Coroutine livePulseRoutine;
        private readonly Stack<MoveRecord> undoStack = new Stack<MoveRecord>();
        private SparkEvaluation lastLiveEval;
        private int lastLivePoweredCount;
        private Vector2Int? pressedCell;
        private RunState stateBeforePause = RunState.Playing;

        private void Awake()
        {
            if (monetizationHooks == null) monetizationHooks = FindAnyObjectByType<MonetizationHooks>();
            if (backdrop == null) backdrop = FindAnyObjectByType<DominoBackdropController>();
            if (tutorialHand == null) tutorialHand = FindAnyObjectByType<TutorialHandView>();

            if (monetizationHooks != null)
            {
                monetizationHooks.HintGranted += ApplyHint;
                monetizationHooks.OrganizeAllGranted += ApplyOrganizeAll;
                monetizationHooks.ExtraMovesGranted += OnExtraMovesGranted;
            }

            TotalSavedScore = PlayerPrefs.GetInt(PrefTotalScore, 0);
            CurrentLevelNumber = Mathf.Max(1, PlayerPrefs.GetInt(PrefCurrentLevel, 1));
            HighestUnlockedLevel = Mathf.Max(CurrentLevelNumber, PlayerPrefs.GetInt(PrefHighestLevel, 1));
            CurrentStreak = Mathf.Max(0, PlayerPrefs.GetInt(PrefStreak, 0));
            BestStreak = Mathf.Max(CurrentStreak, PlayerPrefs.GetInt(PrefBestStreak, 0));
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            if (monetizationHooks != null)
            {
                monetizationHooks.HintGranted -= ApplyHint;
                monetizationHooks.OrganizeAllGranted -= ApplyOrganizeAll;
                monetizationHooks.ExtraMovesGranted -= OnExtraMovesGranted;
            }
        }

        private void Start()
        {
            // Boot cleanly into Title over the live animated game board (game-shell floor)
            LoadLevel(CurrentLevelNumber, enterTitle: true);
        }

        public void SetVisualTheme(DominoVisualTheme theme)
        {
            visualTheme = theme;
            SparkFxManager.Instance?.SetTheme(theme);
            if (backdrop != null) backdrop.SetTheme(theme);
            if (CurrentLevel != null)
            {
                RebuildBoardVisuals(animateEntrance: false);
                RefreshLiveCircuit(playConnectChime: false);
            }
        }

        public void StartGameFromTitle()
        {
            AudioManager.Instance?.PlayUiTap();
            Time.timeScale = 1f;
            AudioManager.Instance?.SetPausedDuck(false);
            LoadLevel(CurrentLevelNumber, enterTitle: false);
        }

        public void ReturnToTitle()
        {
            AudioManager.Instance?.PlayUiTap();
            Time.timeScale = 1f;
            AudioManager.Instance?.SetPausedDuck(false);
            LoadLevel(CurrentLevelNumber, enterTitle: true);
        }

        public void SetPaused(bool paused)
        {
            if (paused)
            {
                if (State != RunState.Playing && State != RunState.Title) return;
                stateBeforePause = State;
                Time.timeScale = 0f;
                AudioManager.Instance?.SetPausedDuck(true);
                SetState(RunState.Paused);
            }
            else
            {
                if (State != RunState.Paused) return;
                Time.timeScale = 1f;
                AudioManager.Instance?.SetPausedDuck(false);
                SetState(stateBeforePause);
            }
        }

        public void LoadLevel(int levelNumber, bool enterTitle = false)
        {
            StopAllCoroutines();
            cascadeRoutine = null;
            livePulseRoutine = null;
            Time.timeScale = 1f;
            AudioManager.Instance?.SetPausedDuck(false);
            SparkFxManager.Instance?.ClearAllFx();
            tutorialHand?.HideImmediate();

            CurrentLevelNumber = Mathf.Max(1, levelNumber);
            if (!enterTitle)
            {
                PlayerPrefs.SetInt(PrefCurrentLevel, CurrentLevelNumber);
            }

            CurrentLevel = LevelDatabase.GetLevel(CurrentLevelNumber);
            MovesUsed = 0;
            MovesRemaining = CurrentLevel.moveLimit;
            TotalCrystalsCount = CurrentLevel.CountCrystals();
            LitCrystalsCount = 0;
            LastLevelScore = 0;
            LastEarnedStars = 0;
            lastLivePoweredCount = 0;
            pressedCell = null;
            undoStack.Clear();

            SetState(RunState.Ready);
            RebuildBoardVisuals(animateEntrance: !enterTitle);
            RefreshLiveCircuit(playConnectChime: false);

            SetState(enterTitle ? RunState.Title : RunState.Playing);
            BoardStatsChanged?.Invoke();

            livePulseRoutine = StartCoroutine(LiveEnergyPulseLoopRoutine());

            if (!enterTitle)
            {
                TryShowLevel1Tutorial();
                if (!string.IsNullOrEmpty(CurrentLevel.mechanicHint))
                {
                    MechanicHintTriggered?.Invoke(CurrentLevel.mechanicHint);
                }
            }
        }

        public void RestartLevel()
        {
            AudioManager.Instance?.PlayUiTap();
            LoadLevel(CurrentLevelNumber, enterTitle: false);
        }

        public void NextLevel()
        {
            AudioManager.Instance?.PlayUiTap();
            LoadLevel(CurrentLevelNumber + 1, enterTitle: false);
        }

        public void SelectLevel(int levelNumber)
        {
            AudioManager.Instance?.PlayUiTap();
            LoadLevel(Mathf.Clamp(levelNumber, 1, Mathf.Max(HighestUnlockedLevel, 1)), enterTitle: false);
        }

        public int GetLevelStars(int levelNumber)
        {
            return PlayerPrefs.GetInt($"DominoSpark_Stars_{levelNumber}", 0);
        }

        public int GetTotalEarnedStars()
        {
            int sum = 0;
            int maxLvl = Mathf.Max(LevelDatabase.HandcraftedCount, HighestUnlockedLevel);
            for (int i = 1; i <= maxLvl; i++)
            {
                sum += GetLevelStars(i);
            }
            return sum;
        }

        public static float ComputeStreakMultiplier(int streak)
        {
            if (streak >= 5) return 2.0f;
            if (streak >= 3) return 1.5f;
            if (streak >= 2) return 1.25f;
            return 1.0f;
        }

        private void Update()
        {
            if (Screen.width != lastScreenW || Screen.height != lastScreenH)
            {
                LayoutBoard();
            }

            if (State != RunState.Playing)
            {
                ClearPressedCell();
                return;
            }

            Pointer pointer = Pointer.current;
            if (pointer == null)
            {
                return;
            }

            if (pointer.press.wasPressedThisFrame)
            {
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(pointer.deviceId))
                {
                    return;
                }

                Vector2 screenPos = pointer.position.ReadValue();
                Camera cam = Camera.main;
                if (cam == null) return;

                Vector3 world = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -cam.transform.position.z));
                if (TryWorldToCell(world, out int gx, out int gy))
                {
                    pressedCell = new Vector2Int(gx, gy);
                    tileViews[gx, gy]?.SetPressed(true);
                    TapCell(gx, gy);
                }
            }
            else if (pointer.press.wasReleasedThisFrame)
            {
                ClearPressedCell();
            }
        }

        private void ClearPressedCell()
        {
            if (pressedCell.HasValue && tileViews != null && CurrentLevel != null)
            {
                Vector2Int p = pressedCell.Value;
                if (p.x >= 0 && p.x < CurrentLevel.width && p.y >= 0 && p.y < CurrentLevel.height)
                {
                    tileViews[p.x, p.y]?.SetPressed(false);
                }
            }
            pressedCell = null;
        }

        public bool TapCell(int gx, int gy)
        {
            if (State != RunState.Playing || CurrentLevel == null) return false;
            if (gx < 0 || gx >= CurrentLevel.width || gy < 0 || gy >= CurrentLevel.height) return false;

            CellData cell = CurrentLevel.cells[gx, gy];
            if (cell.kind == TileKind.Empty || cell.kind == TileKind.Crystal)
            {
                return false;
            }

            if (cell.kind == TileKind.Source)
            {
                TriggerManualSpark();
                return true;
            }

            if (!cell.IsRotatable)
            {
                tileViews[gx, gy]?.PlayLockedFeedback();
                AudioManager.Instance?.PlayLocked();
                return false;
            }

            if (MovesRemaining <= 0)
            {
                HandleOutOfMoves();
                return false;
            }

            tutorialHand?.HideImmediate();
            ClearAllHintHalos();

            int prevRot = cell.rotation;
            undoStack.Push(new MoveRecord { x = gx, y = gy, previousRotation = prevRot });

            cell.rotation = (cell.rotation + 1) % 4;
            CurrentLevel.cells[gx, gy] = cell;
            MovesUsed++;
            MovesRemaining = Mathf.Max(0, MovesRemaining - 1);

            tileViews[gx, gy]?.UpdateData(cell, animateRotation: true);
            SparkFxManager.Instance?.SpawnTouchRipple(CellToWorld(gx, gy), DominoPalette.ElectricCyan);
            AudioManager.Instance?.PlayRotate();

            SparkEvaluation eval = RefreshLiveCircuit(playConnectChime: true);
            BoardStatsChanged?.Invoke();

            if (eval.AllCrystalsLit)
            {
                cascadeRoutine = StartCoroutine(DominoSparkCascadeRoutine(eval, isVictoryWave: true));
            }
            else if (MovesRemaining <= 0)
            {
                cascadeRoutine = StartCoroutine(DelayedOutOfMovesRoutine());
            }

            return true;
        }

        public bool UndoLastMove()
        {
            if (!CanUndo || CurrentLevel == null) return false;

            MoveRecord rec = undoStack.Pop();
            CellData cell = CurrentLevel.cells[rec.x, rec.y];
            cell.rotation = rec.previousRotation;
            CurrentLevel.cells[rec.x, rec.y] = cell;

            MovesUsed = Mathf.Max(0, MovesUsed - 1);
            MovesRemaining++;

            tileViews[rec.x, rec.y]?.UpdateData(cell, animateRotation: true);
            SparkFxManager.Instance?.SpawnTouchRipple(CellToWorld(rec.x, rec.y), DominoPalette.MutedText);
            AudioManager.Instance?.PlayUndo();

            RefreshLiveCircuit(playConnectChime: false);
            BoardStatsChanged?.Invoke();
            return true;
        }

        public void TriggerManualSpark()
        {
            if (State != RunState.Playing || CurrentLevel == null) return;
            tutorialHand?.HideImmediate();
            SparkEvaluation eval = CircuitRules.Evaluate(CurrentLevel.cells, CurrentLevel.width, CurrentLevel.height);
            cascadeRoutine = StartCoroutine(DominoSparkCascadeRoutine(eval, isVictoryWave: eval.AllCrystalsLit));
        }

        public void ApplyHint()
        {
            if (State != RunState.Playing || CurrentLevel == null) return;
            tutorialHand?.HideImmediate();

            for (int y = 0; y < CurrentLevel.height; y++)
            {
                for (int x = 0; x < CurrentLevel.width; x++)
                {
                    CellData c = CurrentLevel.cells[x, y];
                    if (!c.IsRotatable) continue;
                    if (CircuitRules.ClicksToMatchMask(c.kind, c.rotation, c.solutionRotation) > 0)
                    {
                        c.rotation = c.solutionRotation;
                        c.locked = true;
                        CurrentLevel.cells[x, y] = c;

                        TileView tv = tileViews[x, y];
                        if (tv != null)
                        {
                            tv.Initialize(x, y, c, tileSize, visualTheme);
                            tv.ShowHintHalo(true);
                            SparkFxManager.Instance?.SpawnBurst(tv.transform.position, DominoPalette.ElectricCyan, 12, 0.9f);
                            SparkFxManager.Instance?.SpawnShockwave(tv.transform.position, DominoPalette.HdrCyan(1.5f), 1.35f, 0.3f);
                        }
                        AudioManager.Instance?.PlayCrystalNote(2, false);
                        RefreshLiveCircuit(playConnectChime: false);
                        BoardStatsChanged?.Invoke();
                        CheckImmediateVictory();
                        return;
                    }
                }
            }
        }

        public void ApplyOrganizeAll()
        {
            if (State != RunState.Playing || CurrentLevel == null) return;
            tutorialHand?.HideImmediate();
            StartCoroutine(OrganizeSubCircuitRoutine());
        }

        private IEnumerator OrganizeSubCircuitRoutine()
        {
            var misaligned = new List<Vector2Int>();
            for (int y = 0; y < CurrentLevel.height; y++)
            {
                for (int x = 0; x < CurrentLevel.width; x++)
                {
                    CellData c = CurrentLevel.cells[x, y];
                    if (c.IsRotatable && CircuitRules.ClicksToMatchMask(c.kind, c.rotation, c.solutionRotation) > 0)
                    {
                        misaligned.Add(new Vector2Int(x, y));
                    }
                }
            }

            int levelSnapshot = CurrentLevelNumber;
            int countToAlign = Mathf.Min(3, misaligned.Count);
            for (int i = 0; i < countToAlign; i++)
            {
                if (CurrentLevel == null || CurrentLevelNumber != levelSnapshot) yield break;
                Vector2Int p = misaligned[i];
                if (p.x < 0 || p.x >= CurrentLevel.width || p.y < 0 || p.y >= CurrentLevel.height) continue;
                CellData c = CurrentLevel.cells[p.x, p.y];
                c.rotation = c.solutionRotation;
                CurrentLevel.cells[p.x, p.y] = c;

                TileView tv = tileViews[p.x, p.y];
                if (tv != null)
                {
                    tv.UpdateData(c, animateRotation: true);
                    tv.ShowHintHalo(true);
                    SparkFxManager.Instance?.SpawnBurst(tv.transform.position, DominoPalette.ElectricCyan, 10, 0.85f);
                }
                AudioManager.Instance?.PlayCrystalNote(i, false);
                RefreshLiveCircuit(playConnectChime: false);
                BoardStatsChanged?.Invoke();
                yield return new WaitForSecondsRealtime(0.09f);
            }

            CheckImmediateVictory();
        }

        /// <summary>
        /// Aligns all solution tiles cleanly (used for Play Mode automated verification).
        /// </summary>
        public void SolveBoardForVerification()
        {
            if (CurrentLevel == null) return;
            tutorialHand?.HideImmediate();
            for (int y = 0; y < CurrentLevel.height; y++)
            {
                for (int x = 0; x < CurrentLevel.width; x++)
                {
                    CellData c = CurrentLevel.cells[x, y];
                    if (c.IsRotatable)
                    {
                        c.rotation = c.solutionRotation;
                        CurrentLevel.cells[x, y] = c;
                        tileViews[x, y]?.UpdateData(c, animateRotation: false);
                    }
                }
            }
            RefreshLiveCircuit(playConnectChime: false);
            CheckImmediateVictory();
        }

        private void OnExtraMovesGranted()
        {
            GrantExtraMoves(3);
        }

        public void GrantExtraMoves(int extraMoves)
        {
            if (CurrentLevel == null) return;
            MovesRemaining += Mathf.Max(1, extraMoves);
            SetState(RunState.Playing);
            BoardStatsChanged?.Invoke();
            AudioManager.Instance?.PlaySparkLaunch();
        }

        private void CheckImmediateVictory()
        {
            SparkEvaluation eval = CircuitRules.Evaluate(CurrentLevel.cells, CurrentLevel.width, CurrentLevel.height);
            if (eval.AllCrystalsLit && State == RunState.Playing)
            {
                cascadeRoutine = StartCoroutine(DominoSparkCascadeRoutine(eval, isVictoryWave: true));
            }
        }

        private IEnumerator DelayedOutOfMovesRoutine()
        {
            yield return new WaitForSecondsRealtime(0.24f);
            if (State == RunState.Playing && MovesRemaining <= 0)
            {
                HandleOutOfMoves();
            }
            cascadeRoutine = null;
        }

        private void HandleOutOfMoves()
        {
            CurrentStreak = 0;
            PlayerPrefs.SetInt(PrefStreak, 0);
            PlayerPrefs.Save();

            monetizationHooks?.OnOutOfMoves();
            AudioManager.Instance?.PlayOutOfMoves();
            SetState(RunState.OutOfMoves);
            BoardStatsChanged?.Invoke();
        }

        private void TryShowLevel1Tutorial()
        {
            if (tutorialHand == null || CurrentLevel == null || CurrentLevelNumber != 1) return;

            for (int y = 0; y < CurrentLevel.height; y++)
            {
                for (int x = 0; x < CurrentLevel.width; x++)
                {
                    CellData c = CurrentLevel.cells[x, y];
                    if (c.IsRotatable && CircuitRules.ClicksToMatchMask(c.kind, c.rotation, c.solutionRotation) > 0)
                    {
                        tutorialHand.ShowAt(CellToWorld(x, y));
                        return;
                    }
                }
            }
        }

        private IEnumerator LiveEnergyPulseLoopRoutine()
        {
            while (true)
            {
                yield return new WaitForSeconds(0.95f);

                if ((State != RunState.Playing && State != RunState.Title) || lastLiveEval == null || CurrentLevel == null)
                {
                    continue;
                }

                // Dispatch traveling live energy beads along active connected circuit hops
                int spawned = 0;
                for (int i = 0; i < lastLiveEval.hops.Count && spawned < 10; i++)
                {
                    SparkEdgeHop hop = lastLiveEval.hops[i];
                    if (hop.isDeadEndFizzle || hop.isPortalWarp) continue;
                    if (hop.to.x < 0 || hop.to.x >= CurrentLevel.width || hop.to.y < 0 || hop.to.y >= CurrentLevel.height) continue;

                    Vector3 fromPos = CellToWorld(hop.from.x, hop.from.y);
                    Vector3 toPos = CellToWorld(hop.to.x, hop.to.y);
                    SparkFxManager.Instance?.SpawnLivePulseBead(fromPos, toPos, hop.isOverdrive, 0.28f);
                    spawned++;
                }
            }
        }

        private IEnumerator DominoSparkCascadeRoutine(SparkEvaluation eval, bool isVictoryWave)
        {
            SetState(RunState.Sparking);
            ResetCascadeVisuals();
            LitCrystalsCount = 0;
            BoardStatsChanged?.Invoke();

            // 1. Source Anticipation Charge
            AudioManager.Instance?.PlaySparkLaunch();
            if (isVictoryWave)
            {
                backdrop?.TriggerSurgeGlow(0.85f);
                SparkFxManager.Instance?.PunchCameraZoom(0.22f, 0.72f);
            }

            for (int y = 0; y < CurrentLevel.height; y++)
            {
                for (int x = 0; x < CurrentLevel.width; x++)
                {
                    if (CurrentLevel.cells[x, y].kind == TileKind.Source)
                    {
                        TileView srcTv = tileViews[x, y];
                        srcTv.SetPoweredState(true, false, animateIgnite: true);
                        SparkFxManager.Instance?.SpawnShockwave(srcTv.transform.position, DominoPalette.HdrAmber(1.6f), 1.45f, 0.30f);
                    }
                }
            }

            yield return new WaitForSeconds(0.14f);

            // 2. Group hops by BFS depth so parallel branches travel in true domino waves
            int maxDepth = 0;
            foreach (SparkEdgeHop hop in eval.hops)
            {
                if (hop.depth > maxDepth) maxDepth = hop.depth;
            }

            int crystalComboIdx = 0;
            int waveScore = 0;
            bool anyFizzle = false;

            for (int d = 1; d <= maxDepth; d++)
            {
                bool hasHopAtDepth = false;
                bool playedPortalThisDepth = false;
                bool playedBridgeThisDepth = false;

                foreach (SparkEdgeHop hop in eval.hops)
                {
                    if (hop.depth != d) continue;
                    hasHopAtDepth = true;
                    Vector3 fromPos = CellToWorld(hop.from.x, hop.from.y);
                    Vector3 toPos = CellToWorld(hop.to.x, hop.to.y);

                    if (hop.isPortalWarp)
                    {
                        SparkFxManager.Instance?.SpawnPortalWarpArc(fromPos, toPos, hop.portalChannel, hop.isOverdrive, 0.14f);
                        if (!playedPortalThisDepth)
                        {
                            AudioManager.Instance?.PlayPortalWarp();
                            SparkFxManager.Instance?.SpawnFloatingPopup(toPos, "WARP !", DominoPalette.PortalColor(hop.portalChannel));
                            playedPortalThisDepth = true;
                        }
                    }
                    else
                    {
                        SparkFxManager.Instance?.SpawnBeamHop(fromPos, toPos, hop.isOverdrive, hop.isDeadEndFizzle, 0.10f);
                        if (hop.isDeadEndFizzle) anyFizzle = true;
                        if (hop.isBridgePass && !playedBridgeThisDepth)
                        {
                            AudioManager.Instance?.PlayBridge();
                            playedBridgeThisDepth = true;
                        }
                    }
                }

                if (!hasHopAtDepth) continue;
                yield return new WaitForSeconds(playedPortalThisDepth ? 0.14f : 0.095f);

                foreach (SparkEdgeHop hop in eval.hops)
                {
                    if (hop.depth != d || hop.isDeadEndFizzle) continue;
                    if (hop.to.x < 0 || hop.to.x >= CurrentLevel.width || hop.to.y < 0 || hop.to.y >= CurrentLevel.height) continue;
                    TileView targetTv = tileViews[hop.to.x, hop.to.y];
                    if (targetTv == null) continue;

                    CellData targetCell = CurrentLevel.cells[hop.to.x, hop.to.y];
                    int bLane = targetCell.kind == TileKind.Bridge ? (CircuitRules.IsVertical(hop.dir) ? 1 : 2) : 0;
                    targetTv.SetPoweredState(true, hop.isOverdrive, animateIgnite: true, bridgeLane: bLane);

                    if (hop.hitsCrystal)
                    {
                        LitCrystalsCount++;
                        int pts = hop.isOverdrive ? 250 : 120;
                        waveScore += pts;
                        BoardStatsChanged?.Invoke();

                        AudioManager.Instance?.PlayCrystalNote(crystalComboIdx, hop.isOverdrive);
                        crystalComboIdx++;

                        bool isFinalCrystal = isVictoryWave && LitCrystalsCount >= TotalCrystalsCount;

                        Color fxColor = hop.isOverdrive ? DominoPalette.OverdriveMagenta : DominoPalette.ElectricCyan;
                        Color hdrColor = hop.isOverdrive ? DominoPalette.HdrMagenta(2.0f) : DominoPalette.HdrCyan(1.8f);
                        SparkFxManager.Instance?.SpawnShockwave(targetTv.transform.position, hdrColor, isFinalCrystal ? 2.25f : 1.75f, 0.40f);
                        SparkFxManager.Instance?.SpawnBurst(targetTv.transform.position, fxColor, isFinalCrystal ? 26 : 18, isFinalCrystal ? 1.35f : 1.15f);
                        SparkFxManager.Instance?.SpawnFloatingPopup(
                            targetTv.transform.position,
                            hop.isOverdrive ? $"+{pts} ×2 !" : $"+{pts}",
                            hop.isOverdrive ? DominoPalette.OverdriveMagenta : DominoPalette.ElectricCyan);
                        SparkFxManager.Instance?.TriggerCameraShake(isFinalCrystal ? 0.11f : 0.065f, isFinalCrystal ? 0.20f : 0.13f);

                        if (isFinalCrystal)
                        {
                            backdrop?.TriggerSurgeGlow(1.25f);
                            SparkFxManager.Instance?.TriggerScreenFlash(
                                hop.isOverdrive ? DominoPalette.OverdriveMagenta : DominoPalette.ElectricCyan,
                                0.30f, 0.14f);
                            SparkFxManager.Instance?.TriggerHitStop(0.045f);
                        }
                    }
                    else if (targetCell.kind == TileKind.Overdrive)
                    {
                        AudioManager.Instance?.PlayOverdriveSurge();
                        backdrop?.TriggerSurgeGlow(0.70f);
                        SparkFxManager.Instance?.SpawnShockwave(targetTv.transform.position, DominoPalette.HdrMagenta(1.8f), 1.55f, 0.32f);
                        SparkFxManager.Instance?.SpawnFloatingPopup(targetTv.transform.position, "SURCHARGE ×2", DominoPalette.OverdriveMagenta);
                    }
                }
            }

            if (!isVictoryWave)
            {
                if (anyFizzle)
                {
                    AudioManager.Instance?.PlayFizzle();
                }
                yield return new WaitForSeconds(0.42f);
                ResetCascadeVisuals();
                RefreshLiveCircuit(playConnectChime: false);
                SetState(RunState.Playing);
                BoardStatsChanged?.Invoke();
                cascadeRoutine = null;
                yield break;
            }

            // 3. Victory Finale & Streak Score Breakdown!
            CurrentStreak++;
            if (CurrentStreak > BestStreak) BestStreak = CurrentStreak;
            float streakMult = ComputeStreakMultiplier(CurrentStreak);

            LastEarnedStars = ComputeStars(MovesRemaining);
            int moveBonus = MovesRemaining * 50 + LastEarnedStars * 100;
            LastLevelScore = Mathf.RoundToInt((waveScore + moveBonus) * streakMult);
            TotalSavedScore += LastLevelScore;

            int nextUnlocked = Mathf.Max(HighestUnlockedLevel, CurrentLevelNumber + 1);
            HighestUnlockedLevel = nextUnlocked;

            PlayerPrefs.SetInt(PrefTotalScore, TotalSavedScore);
            PlayerPrefs.SetInt(PrefStreak, CurrentStreak);
            PlayerPrefs.SetInt(PrefBestStreak, BestStreak);
            PlayerPrefs.SetInt(PrefHighestLevel, HighestUnlockedLevel);
            int prevBestStars = GetLevelStars(CurrentLevelNumber);
            if (LastEarnedStars > prevBestStars)
            {
                PlayerPrefs.SetInt($"DominoSpark_Stars_{CurrentLevelNumber}", LastEarnedStars);
            }
            PlayerPrefs.SetInt(PrefCurrentLevel, CurrentLevelNumber + 1);
            PlayerPrefs.Save();

            AudioManager.Instance?.PlayWin();
            SparkFxManager.Instance?.TriggerCameraShake(0.11f, 0.24f);
            SparkFxManager.Instance?.SpawnVictoryConfetti(new Vector3(0f, 0.1f, 0f));

            yield return new WaitForSeconds(0.42f);

            monetizationHooks?.OnLevelComplete();
            SetState(RunState.Won);
            BoardStatsChanged?.Invoke();

            LevelWon?.Invoke(new WinSummary
            {
                levelNumber = CurrentLevelNumber,
                chapter = CurrentLevel.chapter,
                stars = LastEarnedStars,
                baseScore = waveScore,
                moveBonus = moveBonus,
                streakMultiplier = streakMult,
                totalLevelScore = LastLevelScore,
                streakCount = CurrentStreak
            });
            cascadeRoutine = null;
        }

        public static int ComputeStars(int movesRemaining)
        {
            if (movesRemaining >= 3) return 3;
            if (movesRemaining >= 1) return 2;
            return 1;
        }

        private void RebuildBoardVisuals(bool animateEntrance)
        {
            if (boardRoot != null)
            {
                boardRoot.gameObject.SetActive(false);
                Destroy(boardRoot.gameObject);
                boardRoot = null;
            }

            var rootGo = new GameObject("BoardRoot");
            rootGo.transform.SetParent(transform, false);
            boardRoot = rootGo.transform;

            var borderGo = new GameObject("ChassisBorder");
            borderGo.transform.SetParent(boardRoot, false);
            chassisBorderRenderer = borderGo.AddComponent<SpriteRenderer>();
            chassisBorderRenderer.sprite = ProceduralSprites.RoundedRect(128, 22, 128f);
            chassisBorderRenderer.drawMode = SpriteDrawMode.Sliced;
            chassisBorderRenderer.color = DominoPalette.CardBorder;
            chassisBorderRenderer.sortingOrder = -4;

            var chassisGo = new GameObject("Chassis");
            chassisGo.transform.SetParent(boardRoot, false);
            chassisRenderer = chassisGo.AddComponent<SpriteRenderer>();
            chassisRenderer.sprite = ProceduralSprites.RoundedRect(128, 20, 128f);
            chassisRenderer.drawMode = SpriteDrawMode.Sliced;
            chassisRenderer.color = DominoPalette.DeepChassis;
            chassisRenderer.sortingOrder = -3;

            // Luminous chapter-accent rim outlining the board chassis
            var rimGo = new GameObject("ChassisGlowRim");
            rimGo.transform.SetParent(boardRoot, false);
            chassisGlowRimRenderer = rimGo.AddComponent<SpriteRenderer>();
            chassisGlowRimRenderer.sprite = ProceduralSprites.RoundedOutline(128, 22, 3.2f, 128f);
            chassisGlowRimRenderer.drawMode = SpriteDrawMode.Sliced;
            Color rimCol = DominoPalette.ChapterAccent(CurrentLevel.chapter);
            rimCol.a = 0.42f;
            chassisGlowRimRenderer.color = rimCol;
            chassisGlowRimRenderer.sortingOrder = -2;

            int w = CurrentLevel.width;
            int h = CurrentLevel.height;
            tileViews = new TileView[w, h];

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    var tileGo = new GameObject($"Tile_{x}_{y}");
                    tileGo.transform.SetParent(boardRoot, false);
                    var tv = tileGo.AddComponent<TileView>();
                    tileViews[x, y] = tv;
                }
            }

            LayoutBoard(reinitializeTiles: true);

            if (animateEntrance)
            {
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        float delay = (y * 0.032f) + (x * 0.018f);
                        tileViews[x, y]?.PlayEntrancePop(delay);
                    }
                }
            }
        }

        private void LayoutBoard(bool reinitializeTiles = false)
        {
            if (CurrentLevel == null || tileViews == null) return;

            lastScreenW = Screen.width;
            lastScreenH = Screen.height;

            Camera cam = Camera.main;
            float ortho = cam != null ? cam.orthographicSize : 5.5f;
            float aspect = (cam != null && cam.aspect > 0.05f) ? cam.aspect : (9f / 16f);

            float worldH = ortho * 2f;
            float worldW = worldH * aspect;

            float maxBoardW = worldW * 0.87f;
            float maxBoardH = worldH * 0.55f;

            int w = CurrentLevel.width;
            int h = CurrentLevel.height;
            tileSize = Mathf.Min(maxBoardW / w, maxBoardH / h, 1.28f);

            float totalW = w * tileSize;
            float totalH = h * tileSize;
            Vector2 boardCenter = new Vector2(0f, 0.05f);

            gridOrigin = new Vector2(
                boardCenter.x - totalW * 0.5f + tileSize * 0.5f,
                boardCenter.y - totalH * 0.5f + tileSize * 0.5f);

            if (chassisRenderer != null)
            {
                chassisRenderer.transform.position = new Vector3(boardCenter.x, boardCenter.y, 0f);
                chassisRenderer.size = new Vector2(totalW + 0.36f, totalH + 0.36f);
            }
            if (chassisBorderRenderer != null)
            {
                chassisBorderRenderer.transform.position = new Vector3(boardCenter.x, boardCenter.y - 0.035f, 0f);
                chassisBorderRenderer.size = new Vector2(totalW + 0.45f, totalH + 0.48f);
            }
            if (chassisGlowRimRenderer != null)
            {
                chassisGlowRimRenderer.transform.position = new Vector3(boardCenter.x, boardCenter.y, 0f);
                chassisGlowRimRenderer.size = new Vector2(totalW + 0.42f, totalH + 0.42f);
            }

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    TileView tv = tileViews[x, y];
                    if (tv == null) continue;
                    tv.transform.position = CellToWorld(x, y);
                    if (reinitializeTiles)
                    {
                        tv.Initialize(x, y, CurrentLevel.cells[x, y], tileSize, visualTheme);
                    }
                    else
                    {
                        tv.transform.localScale = Vector3.one * (tileSize * 0.92f);
                    }
                }
            }
        }

        private SparkEvaluation RefreshLiveCircuit(bool playConnectChime)
        {
            if (CurrentLevel == null || tileViews == null) return new SparkEvaluation();

            int w = CurrentLevel.width;
            int h = CurrentLevel.height;
            SparkEvaluation eval = CircuitRules.Evaluate(CurrentLevel.cells, w, h);
            lastLiveEval = eval;

            int newPoweredCount = eval.poweredCells.Count;
            if (playConnectChime && !eval.AllCrystalsLit && newPoweredCount > lastLivePoweredCount)
            {
                AudioManager.Instance?.PlayConnect(newPoweredCount);
            }
            lastLivePoweredCount = newPoweredCount;

            LitCrystalsCount = eval.litCrystalsOrder.Count;

            float chargeRatio = TotalCrystalsCount > 0
                ? Mathf.Clamp01((float)LitCrystalsCount / TotalCrystalsCount * 0.7f + Mathf.Clamp01(newPoweredCount / (float)(w * h)) * 0.3f)
                : 0f;
            backdrop?.SetChapterAndCharge(CurrentLevel.chapter, chargeRatio);

            if (chassisGlowRimRenderer != null)
            {
                Color rim = Color.Lerp(DominoPalette.ChapterAccent(CurrentLevel.chapter), DominoPalette.ElectricCyan, chargeRatio * 0.5f);
                rim.a = Mathf.Lerp(0.32f, 0.75f, chargeRatio);
                chassisGlowRimRenderer.color = rim;
            }

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    var pos = new Vector2Int(x, y);
                    bool anyKiss = false;
                    foreach (DirMask dir in CircuitRules.CardinalDirs)
                    {
                        if (CircuitRules.HasKissingConnection(CurrentLevel.cells, w, h, pos, dir))
                        {
                            anyKiss = true;
                            break;
                        }
                    }

                    TileView tv = tileViews[x, y];
                    if (tv == null) continue;
                    tv.SetPreviewAlignment(anyKiss);

                    bool isBridge = CurrentLevel.cells[x, y].kind == TileKind.Bridge;
                    tv.SetLiveCircuitState(
                        live: eval.poweredCells.Contains(pos),
                        overdrive: eval.overdriveCells.Contains(pos),
                        bNsLive: isBridge && eval.poweredBridgeNS.Contains(pos),
                        bNsOver: isBridge && eval.overdriveBridgeNS.Contains(pos),
                        bEwLive: isBridge && eval.poweredBridgeEW.Contains(pos),
                        bEwOver: isBridge && eval.overdriveBridgeEW.Contains(pos));
                }
            }

            return eval;
        }

        private void ResetCascadeVisuals()
        {
            if (CurrentLevel == null || tileViews == null) return;
            for (int y = 0; y < CurrentLevel.height; y++)
            {
                for (int x = 0; x < CurrentLevel.width; x++)
                {
                    tileViews[x, y]?.SetPoweredState(false, false, false);
                }
            }
        }

        private void ClearAllHintHalos()
        {
            if (CurrentLevel == null || tileViews == null) return;
            for (int y = 0; y < CurrentLevel.height; y++)
            {
                for (int x = 0; x < CurrentLevel.width; x++)
                {
                    tileViews[x, y]?.ShowHintHalo(false);
                }
            }
        }

        public Vector3 CellToWorld(int x, int y)
        {
            return new Vector3(gridOrigin.x + x * tileSize, gridOrigin.y + y * tileSize, 0f);
        }

        private bool TryWorldToCell(Vector3 worldPos, out int gx, out int gy)
        {
            gx = Mathf.RoundToInt((worldPos.x - gridOrigin.x) / tileSize);
            gy = Mathf.RoundToInt((worldPos.y - gridOrigin.y) / tileSize);
            if (CurrentLevel == null) return false;
            return gx >= 0 && gx < CurrentLevel.width && gy >= 0 && gy < CurrentLevel.height;
        }

        private void SetState(RunState next)
        {
            if (State == next) return;
            State = next;
            StateChanged?.Invoke(State);
        }
    }
}
