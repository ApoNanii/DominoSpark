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
        Ready = 0,
        Playing = 1,
        Sparking = 2,
        Won = 3,
        OutOfMoves = 4
    }

    /// <summary>
    /// Single authoritative gameplay & run-state owner for Domino Spark.
    /// </summary>
    public class DominoBoardController : MonoBehaviour
    {
        private const string PrefCurrentLevel = "DominoSpark_Level";
        private const string PrefTotalScore   = "DominoSpark_TotalScore";

        [SerializeField] private DominoVisualTheme visualTheme;
        [SerializeField] private MonetizationHooks monetizationHooks;

        public RunState State { get; private set; } = RunState.Ready;
        public LevelDefinition CurrentLevel { get; private set; }
        public int CurrentLevelNumber { get; private set; } = 1;
        public int MovesRemaining { get; private set; }
        public int MovesUsed { get; private set; }
        public int LitCrystalsCount { get; private set; }
        public int TotalCrystalsCount { get; private set; }
        public int LastLevelScore { get; private set; }
        public int LastEarnedStars { get; private set; }
        public int TotalSavedScore { get; private set; }

        public event Action<RunState> StateChanged;
        public event Action BoardStatsChanged;
        public event Action<int, int, int> LevelWon; // (levelNumber, stars, score)

        private Transform boardRoot;
        private SpriteRenderer chassisRenderer;
        private SpriteRenderer chassisBorderRenderer;
        private TileView[,] tileViews;
        private float tileSize = 1f;
        private Vector2 gridOrigin;
        private int lastScreenW;
        private int lastScreenH;
        private Coroutine cascadeRoutine;

        private void Awake()
        {
            if (monetizationHooks == null)
            {
                monetizationHooks = FindAnyObjectByType<MonetizationHooks>();
            }

            if (monetizationHooks != null)
            {
                monetizationHooks.HintGranted += ApplyHint;
                monetizationHooks.OrganizeAllGranted += ApplyOrganizeAll;
                monetizationHooks.ExtraMovesGranted += OnExtraMovesGranted;
            }

            TotalSavedScore = PlayerPrefs.GetInt(PrefTotalScore, 0);
            CurrentLevelNumber = Mathf.Max(1, PlayerPrefs.GetInt(PrefCurrentLevel, 1));
        }

        private void OnDestroy()
        {
            if (monetizationHooks != null)
            {
                monetizationHooks.HintGranted -= ApplyHint;
                monetizationHooks.OrganizeAllGranted -= ApplyOrganizeAll;
                monetizationHooks.ExtraMovesGranted -= OnExtraMovesGranted;
            }
        }

        private void Start()
        {
            LoadLevel(CurrentLevelNumber);
        }

        public void SetVisualTheme(DominoVisualTheme theme)
        {
            visualTheme = theme;
            if (SparkFxManager.Instance != null)
            {
                SparkFxManager.Instance.SetTheme(theme);
            }
            if (CurrentLevel != null)
            {
                RebuildBoardVisuals();
            }
        }

        public void LoadLevel(int levelNumber)
        {
            StopAllCoroutines();
            cascadeRoutine = null;
            SparkFxManager.Instance?.ClearAllFx();

            CurrentLevelNumber = Mathf.Max(1, levelNumber);
            PlayerPrefs.SetInt(PrefCurrentLevel, CurrentLevelNumber);

            CurrentLevel = LevelDatabase.GetLevel(CurrentLevelNumber);
            MovesUsed = 0;
            MovesRemaining = CurrentLevel.moveLimit;
            TotalCrystalsCount = CurrentLevel.CountCrystals();
            LitCrystalsCount = 0;
            LastLevelScore = 0;
            LastEarnedStars = 0;

            SetState(RunState.Ready);
            RebuildBoardVisuals();
            RefreshPreviewAlignments();
            SetState(RunState.Playing);
            BoardStatsChanged?.Invoke();
        }

        public void RestartLevel()
        {
            AudioManager.Instance?.PlayUiTap();
            LoadLevel(CurrentLevelNumber);
        }

        public void NextLevel()
        {
            AudioManager.Instance?.PlayUiTap();
            LoadLevel(CurrentLevelNumber + 1);
        }

        private void Update()
        {
            if (Screen.width != lastScreenW || Screen.height != lastScreenH)
            {
                LayoutBoard();
            }

            if (State != RunState.Playing)
            {
                return;
            }

            Pointer pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasPressedThisFrame)
            {
                return;
            }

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
                TapCell(gx, gy);
            }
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

            ClearAllHintHalos();

            cell.rotation = (cell.rotation + 1) % 4;
            CurrentLevel.cells[gx, gy] = cell;
            MovesUsed++;
            MovesRemaining = Mathf.Max(0, MovesRemaining - 1);

            tileViews[gx, gy]?.UpdateData(cell, animateRotation: true);
            AudioManager.Instance?.PlayRotate();

            RefreshPreviewAlignments();
            BoardStatsChanged?.Invoke();

            SparkEvaluation eval = CircuitRules.Evaluate(CurrentLevel.cells, CurrentLevel.width, CurrentLevel.height);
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

        public void TriggerManualSpark()
        {
            if (State != RunState.Playing || CurrentLevel == null) return;
            SparkEvaluation eval = CircuitRules.Evaluate(CurrentLevel.cells, CurrentLevel.width, CurrentLevel.height);
            cascadeRoutine = StartCoroutine(DominoSparkCascadeRoutine(eval, isVictoryWave: eval.AllCrystalsLit));
        }

        public void ApplyHint()
        {
            if (State != RunState.Playing || CurrentLevel == null) return;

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
                        RefreshPreviewAlignments();
                        CheckImmediateVictory();
                        return;
                    }
                }
            }
        }

        public void ApplyOrganizeAll()
        {
            if (State != RunState.Playing || CurrentLevel == null) return;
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
                RefreshPreviewAlignments();
                yield return new WaitForSecondsRealtime(0.09f);
            }

            CheckImmediateVictory();
        }

        /// <summary>
        /// Helper used by Play Mode automated verification to align all solution tiles cleanly.
        /// </summary>
        public void SolveBoardForVerification()
        {
            if (CurrentLevel == null) return;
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
            RefreshPreviewAlignments();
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
            yield return new WaitForSecondsRealtime(0.22f);
            if (State == RunState.Playing && MovesRemaining <= 0)
            {
                HandleOutOfMoves();
            }
            cascadeRoutine = null;
        }

        private void HandleOutOfMoves()
        {
            monetizationHooks?.OnOutOfMoves();
            AudioManager.Instance?.PlayOutOfMoves();
            SetState(RunState.OutOfMoves);
        }

        private IEnumerator DominoSparkCascadeRoutine(SparkEvaluation eval, bool isVictoryWave)
        {
            SetState(RunState.Sparking);
            ResetPoweredVisuals();
            LitCrystalsCount = 0;
            BoardStatsChanged?.Invoke();

            // 1. Charge Source(s)
            AudioManager.Instance?.PlaySparkLaunch();
            for (int y = 0; y < CurrentLevel.height; y++)
            {
                for (int x = 0; x < CurrentLevel.width; x++)
                {
                    if (CurrentLevel.cells[x, y].kind == TileKind.Source)
                    {
                        TileView srcTv = tileViews[x, y];
                        srcTv.SetPoweredState(true, false, animateIgnite: true);
                        SparkFxManager.Instance?.SpawnShockwave(srcTv.transform.position, DominoPalette.HdrAmber(1.5f), 1.35f, 0.28f);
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
                foreach (SparkEdgeHop hop in eval.hops)
                {
                    if (hop.depth != d) continue;
                    hasHopAtDepth = true;
                    Vector3 fromPos = CellToWorld(hop.from.x, hop.from.y);
                    Vector3 toPos = CellToWorld(hop.to.x, hop.to.y);
                    SparkFxManager.Instance?.SpawnBeamHop(fromPos, toPos, hop.isOverdrive, hop.isDeadEndFizzle, 0.10f);
                    if (hop.isDeadEndFizzle) anyFizzle = true;
                }

                if (!hasHopAtDepth) continue;
                yield return new WaitForSeconds(0.10f);

                foreach (SparkEdgeHop hop in eval.hops)
                {
                    if (hop.depth != d || hop.isDeadEndFizzle) continue;
                    TileView targetTv = tileViews[hop.to.x, hop.to.y];
                    if (targetTv == null) continue;

                    targetTv.SetPoweredState(true, hop.isOverdrive, animateIgnite: true);

                    if (hop.hitsCrystal)
                    {
                        LitCrystalsCount++;
                        int pts = hop.isOverdrive ? 250 : 120;
                        waveScore += pts;
                        BoardStatsChanged?.Invoke();

                        AudioManager.Instance?.PlayCrystalNote(crystalComboIdx, hop.isOverdrive);
                        crystalComboIdx++;

                        Color fxColor = hop.isOverdrive ? DominoPalette.OverdriveMagenta : DominoPalette.ElectricCyan;
                        Color hdrColor = hop.isOverdrive ? DominoPalette.HdrMagenta(1.9f) : DominoPalette.HdrCyan(1.7f);
                        SparkFxManager.Instance?.SpawnShockwave(targetTv.transform.position, hdrColor, 1.75f, 0.38f);
                        SparkFxManager.Instance?.SpawnBurst(targetTv.transform.position, fxColor, 18, 1.15f);
                        SparkFxManager.Instance?.SpawnFloatingPopup(
                            targetTv.transform.position,
                            hop.isOverdrive ? $"+{pts} ×2 ★" : $"+{pts} ♪",
                            hop.isOverdrive ? DominoPalette.OverdriveMagenta : DominoPalette.ElectricCyan);
                        SparkFxManager.Instance?.TriggerCameraShake(0.065f, 0.13f);
                    }
                    else if (CurrentLevel.cells[hop.to.x, hop.to.y].kind == TileKind.Overdrive)
                    {
                        SparkFxManager.Instance?.SpawnShockwave(targetTv.transform.position, DominoPalette.HdrMagenta(1.7f), 1.5f, 0.30f);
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
                yield return new WaitForSeconds(0.45f);
                ResetPoweredVisuals();
                LitCrystalsCount = 0;
                RefreshPreviewAlignments();
                SetState(RunState.Playing);
                BoardStatsChanged?.Invoke();
                cascadeRoutine = null;
                yield break;
            }

            // 3. Victory Finale!
            LastEarnedStars = ComputeStars(MovesRemaining);
            LastLevelScore = waveScore + MovesRemaining * 50 + LastEarnedStars * 100;
            TotalSavedScore += LastLevelScore;

            PlayerPrefs.SetInt(PrefTotalScore, TotalSavedScore);
            int prevBestStars = PlayerPrefs.GetInt($"DominoSpark_Stars_{CurrentLevelNumber}", 0);
            if (LastEarnedStars > prevBestStars)
            {
                PlayerPrefs.SetInt($"DominoSpark_Stars_{CurrentLevelNumber}", LastEarnedStars);
            }
            PlayerPrefs.SetInt(PrefCurrentLevel, CurrentLevelNumber + 1);
            PlayerPrefs.Save();

            AudioManager.Instance?.PlayWin();
            SparkFxManager.Instance?.TriggerCameraShake(0.10f, 0.22f);
            SparkFxManager.Instance?.SpawnBurst(new Vector3(0f, 0.2f, 0f), DominoPalette.StarGold, 28, 1.4f);

            yield return new WaitForSeconds(0.38f);

            monetizationHooks?.OnLevelComplete();
            SetState(RunState.Won);
            LevelWon?.Invoke(CurrentLevelNumber, LastEarnedStars, LastLevelScore);
            cascadeRoutine = null;
        }

        public static int ComputeStars(int movesRemaining)
        {
            if (movesRemaining >= 3) return 3;
            if (movesRemaining >= 1) return 2;
            return 1;
        }

        private void RebuildBoardVisuals()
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
            chassisBorderRenderer.sortingOrder = -3;

            var chassisGo = new GameObject("Chassis");
            chassisGo.transform.SetParent(boardRoot, false);
            chassisRenderer = chassisGo.AddComponent<SpriteRenderer>();
            chassisRenderer.sprite = ProceduralSprites.RoundedRect(128, 20, 128f);
            chassisRenderer.drawMode = SpriteDrawMode.Sliced;
            chassisRenderer.color = DominoPalette.DeepChassis;
            chassisRenderer.sortingOrder = -2;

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

            // Leave clean vertical safe zones for Top HUD and Bottom Action Bar
            float maxBoardW = worldW * 0.86f;
            float maxBoardH = worldH * 0.56f;

            int w = CurrentLevel.width;
            int h = CurrentLevel.height;
            tileSize = Mathf.Min(maxBoardW / w, maxBoardH / h, 1.28f);

            float totalW = w * tileSize;
            float totalH = h * tileSize;
            Vector2 boardCenter = new Vector2(0f, 0.08f);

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
                chassisBorderRenderer.transform.position = new Vector3(boardCenter.x, boardCenter.y - 0.03f, 0f);
                chassisBorderRenderer.size = new Vector2(totalW + 0.44f, totalH + 0.46f);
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

        private void RefreshPreviewAlignments()
        {
            if (CurrentLevel == null || tileViews == null) return;
            int w = CurrentLevel.width;
            int h = CurrentLevel.height;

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
                    tileViews[x, y]?.SetPreviewAlignment(anyKiss);
                }
            }
        }

        private void ResetPoweredVisuals()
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
