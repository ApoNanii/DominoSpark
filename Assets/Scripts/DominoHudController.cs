using System.Collections;
using TMPro;
using UnityEngine;

namespace DominoSpark
{
    /// <summary>
    /// Full Studio Portrait (9:16) Shell & HUD Controller respecting iPhone Safe Area:
    /// Live-Backdrop Title Screen, 20-Level + Infinite Selector with Stars,
    /// Animated Crystal Progress Bar, Streak Badge, Mechanic Intro Toast,
    /// Pause & Settings Modal (Music/SFX sliders, Haptics, Shake),
    /// Celebratory Star-Stamp Win Modal, Out-Of-Moves Modal, and smooth Palette Fades.
    /// </summary>
    public class DominoHudController : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private DominoBoardController board;
        [SerializeField] private MonetizationHooks monetizationHooks;
        [SerializeField] private DominoVisualTheme visualTheme;
        [SerializeField] private RectTransform safeAreaRoot;
        [SerializeField] private UnityEngine.UI.Image transitionFadeImage;

        [Header("Gameplay HUD Roots")]
        [SerializeField] private GameObject gameplayHudRoot;
        [SerializeField] private TextMeshProUGUI chapterTagText;
        [SerializeField] private TextMeshProUGUI levelTitleText;
        [SerializeField] private TextMeshProUGUI levelSubtitleText;
        [SerializeField] private UnityEngine.UI.Image crystalFillImage;
        [SerializeField] private TextMeshProUGUI crystalsGoalText;
        [SerializeField] private GameObject streakBadgeRoot;
        [SerializeField] private TextMeshProUGUI streakBadgeText;
        [SerializeField] private TextMeshProUGUI movesCountText;
        [SerializeField] private UnityEngine.UI.Image movesPillImage;
        [SerializeField] private UnityEngine.UI.Image[] hudStarImages;
        [SerializeField] private UnityEngine.UI.Button hudLevelsButton;
        [SerializeField] private UnityEngine.UI.Button pauseButton;

        [Header("Mechanic Toast")]
        [SerializeField] private RectTransform mechanicToastRect;
        [SerializeField] private TextMeshProUGUI mechanicToastText;

        [Header("Bottom Bar")]
        [SerializeField] private UnityEngine.UI.Button undoButton;
        [SerializeField] private UnityEngine.UI.Button hintButton;
        [SerializeField] private UnityEngine.UI.Button sparkButton;
        [SerializeField] private UnityEngine.UI.Button organizeButton;
        [SerializeField] private UnityEngine.UI.Button restartSmallButton;

        [Header("Title Overlay")]
        [SerializeField] private GameObject titleOverlayRoot;
        [SerializeField] private RectTransform titlePlayButtonRect;
        [SerializeField] private UnityEngine.UI.Button titlePlayButton;
        [SerializeField] private TextMeshProUGUI titlePlayButtonLabel;
        [SerializeField] private TextMeshProUGUI titleStatsText;
        [SerializeField] private TextMeshProUGUI titlePromptText;
        [SerializeField] private UnityEngine.UI.Button titleLevelsButton;
        [SerializeField] private UnityEngine.UI.Button titleSettingsButton;

        [Header("Level Select Overlay")]
        [SerializeField] private GameObject levelSelectOverlayRoot;
        [SerializeField] private RectTransform levelSelectCardRect;
        [SerializeField] private TextMeshProUGUI levelSelectStarsText;
        [SerializeField] private UnityEngine.UI.Button levelSelectCloseButton;
        [SerializeField] private UnityEngine.UI.Button[] levelGridButtons;
        [SerializeField] private UnityEngine.UI.Image[] levelGridBackgrounds;
        [SerializeField] private TextMeshProUGUI[] levelGridNumbers;
        [SerializeField] private UnityEngine.UI.Image[] levelGridStarSlots; // 20 * 3 = 60 flat array
        [SerializeField] private UnityEngine.UI.Button infiniteModeButton;
        [SerializeField] private TextMeshProUGUI infiniteModeLabel;

        [Header("Pause & Settings Modal")]
        [SerializeField] private GameObject pauseModalRoot;
        [SerializeField] private RectTransform pauseCardRect;
        [SerializeField] private UnityEngine.UI.Slider musicSlider;
        [SerializeField] private UnityEngine.UI.Slider sfxSlider;
        [SerializeField] private UnityEngine.UI.Button hapticsToggleButton;
        [SerializeField] private TextMeshProUGUI hapticsToggleLabel;
        [SerializeField] private UnityEngine.UI.Button shakeToggleButton;
        [SerializeField] private TextMeshProUGUI shakeToggleLabel;
        [SerializeField] private UnityEngine.UI.Button resumeButton;
        [SerializeField] private UnityEngine.UI.Button pauseRestartButton;
        [SerializeField] private UnityEngine.UI.Button pauseLevelsButton;
        [SerializeField] private UnityEngine.UI.Button pauseTitleButton;

        [Header("Win Modal")]
        [SerializeField] private GameObject winModalRoot;
        [SerializeField] private RectTransform winCardRect;
        [SerializeField] private UnityEngine.UI.Image[] winStarImages;
        [SerializeField] private TextMeshProUGUI winScoreText;
        [SerializeField] private TextMeshProUGUI winBreakdownText;
        [SerializeField] private TextMeshProUGUI winTotalScoreText;
        [SerializeField] private UnityEngine.UI.Button nextLevelButton;
        [SerializeField] private UnityEngine.UI.Button winReplayButton;
        [SerializeField] private UnityEngine.UI.Button winLevelsButton;

        [Header("Out Of Moves Modal")]
        [SerializeField] private GameObject loseModalRoot;
        [SerializeField] private RectTransform loseCardRect;
        [SerializeField] private UnityEngine.UI.Button retryButton;
        [SerializeField] private UnityEngine.UI.Button extraMovesButton;

        private Rect lastSafeArea;
        private int lastMovesShown = -1;
        private float currentCrystalFill;
        private Coroutine crystalFillRoutine;
        private Coroutine toastRoutine;
        private Coroutine fadeRoutine;

        private void Awake()
        {
            if (board == null) board = FindAnyObjectByType<DominoBoardController>();
            if (monetizationHooks == null) monetizationHooks = FindAnyObjectByType<MonetizationHooks>();

            WireButtons();
        }

        private void WireButtons()
        {
            if (undoButton != null)
            {
                undoButton.onClick.AddListener(() => board?.UndoLastMove());
            }

            if (hintButton != null)
            {
                hintButton.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayUiTap();
                    monetizationHooks?.OnHintRequested();
                });
            }

            if (sparkButton != null)
            {
                sparkButton.onClick.AddListener(() => board?.TriggerManualSpark());
            }

            if (organizeButton != null)
            {
                organizeButton.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayUiTap();
                    monetizationHooks?.OnOrganizeAllRequested();
                });
            }

            if (restartSmallButton != null)
            {
                restartSmallButton.onClick.AddListener(() => board?.RestartLevel());
            }

            if (hudLevelsButton != null)
            {
                hudLevelsButton.onClick.AddListener(() => OpenLevelSelect());
            }

            if (pauseButton != null)
            {
                pauseButton.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayUiTap();
                    board?.SetPaused(true);
                });
            }

            // Title buttons
            if (titlePlayButton != null)
            {
                titlePlayButton.onClick.AddListener(() =>
                {
                    RunWithTransition(() => board?.StartGameFromTitle());
                });
            }

            if (titleLevelsButton != null)
            {
                titleLevelsButton.onClick.AddListener(() => OpenLevelSelect());
            }

            if (titleSettingsButton != null)
            {
                titleSettingsButton.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayUiTap();
                    board?.SetPaused(true);
                });
            }

            // Level Select buttons
            if (levelSelectCloseButton != null)
            {
                levelSelectCloseButton.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayUiTap();
                    if (levelSelectOverlayRoot != null) levelSelectOverlayRoot.SetActive(false);
                });
            }

            if (levelGridButtons != null)
            {
                for (int i = 0; i < levelGridButtons.Length; i++)
                {
                    int lvl = i + 1;
                    if (levelGridButtons[i] != null)
                    {
                        levelGridButtons[i].onClick.AddListener(() =>
                        {
                            if (board != null && lvl <= board.HighestUnlockedLevel)
                            {
                                if (levelSelectOverlayRoot != null) levelSelectOverlayRoot.SetActive(false);
                                RunWithTransition(() => board.SelectLevel(lvl));
                            }
                            else
                            {
                                AudioManager.Instance?.PlayLocked();
                            }
                        });
                    }
                }
            }

            if (infiniteModeButton != null)
            {
                infiniteModeButton.onClick.AddListener(() =>
                {
                    if (board != null && board.HighestUnlockedLevel > LevelDatabase.HandcraftedCount)
                    {
                        if (levelSelectOverlayRoot != null) levelSelectOverlayRoot.SetActive(false);
                        int target = Mathf.Max(LevelDatabase.HandcraftedCount + 1, board.CurrentLevelNumber);
                        RunWithTransition(() => board.SelectLevel(target));
                    }
                    else
                    {
                        AudioManager.Instance?.PlayLocked();
                    }
                });
            }

            // Pause & Settings controls
            if (musicSlider != null)
            {
                musicSlider.onValueChanged.AddListener(v =>
                {
                    if (AudioManager.Instance != null) AudioManager.Instance.MusicVolume = v;
                });
            }

            if (sfxSlider != null)
            {
                sfxSlider.onValueChanged.AddListener(v =>
                {
                    if (AudioManager.Instance != null) AudioManager.Instance.SfxVolume = v;
                });
            }

            if (hapticsToggleButton != null)
            {
                hapticsToggleButton.onClick.AddListener(() =>
                {
                    if (AudioManager.Instance != null)
                    {
                        AudioManager.Instance.HapticsEnabled = !AudioManager.Instance.HapticsEnabled;
                        AudioManager.Instance.PlayUiTap();
                        RefreshSettingsControls();
                    }
                });
            }

            if (shakeToggleButton != null)
            {
                shakeToggleButton.onClick.AddListener(() =>
                {
                    if (AudioManager.Instance != null)
                    {
                        AudioManager.Instance.ScreenShakeEnabled = !AudioManager.Instance.ScreenShakeEnabled;
                        AudioManager.Instance.PlayUiTap();
                        RefreshSettingsControls();
                    }
                });
            }

            if (resumeButton != null)
            {
                resumeButton.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayUiTap();
                    board?.SetPaused(false);
                });
            }

            if (pauseRestartButton != null)
            {
                pauseRestartButton.onClick.AddListener(() =>
                {
                    board?.SetPaused(false);
                    board?.RestartLevel();
                });
            }

            if (pauseLevelsButton != null)
            {
                pauseLevelsButton.onClick.AddListener(() =>
                {
                    board?.SetPaused(false);
                    OpenLevelSelect();
                });
            }

            if (pauseTitleButton != null)
            {
                pauseTitleButton.onClick.AddListener(() =>
                {
                    RunWithTransition(() => board?.ReturnToTitle());
                });
            }

            // Win & Lose modal buttons
            if (nextLevelButton != null)
            {
                nextLevelButton.onClick.AddListener(() => RunWithTransition(() => board?.NextLevel()));
            }

            if (winReplayButton != null)
            {
                winReplayButton.onClick.AddListener(() => board?.RestartLevel());
            }

            if (winLevelsButton != null)
            {
                winLevelsButton.onClick.AddListener(() => OpenLevelSelect());
            }

            if (retryButton != null)
            {
                retryButton.onClick.AddListener(() => board?.RestartLevel());
            }

            if (extraMovesButton != null)
            {
                extraMovesButton.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayUiTap();
                    monetizationHooks?.RequestExtraMovesContinue();
                });
            }
        }

        private void OnEnable()
        {
            if (board != null)
            {
                board.BoardStatsChanged += RefreshHud;
                board.StateChanged += OnRunStateChanged;
                board.LevelWon += OnLevelWon;
                board.MechanicHintTriggered += ShowMechanicToast;
            }
        }

        private void OnDisable()
        {
            if (board != null)
            {
                board.BoardStatsChanged -= RefreshHud;
                board.StateChanged -= OnRunStateChanged;
                board.LevelWon -= OnLevelWon;
                board.MechanicHintTriggered -= ShowMechanicToast;
            }
        }

        private void Start()
        {
            ApplySafeArea();
            ApplyStarSpriteIfPresent();
            if (winModalRoot != null) winModalRoot.SetActive(false);
            if (loseModalRoot != null) loseModalRoot.SetActive(false);
            if (pauseModalRoot != null) pauseModalRoot.SetActive(false);
            if (levelSelectOverlayRoot != null) levelSelectOverlayRoot.SetActive(false);
            if (mechanicToastRect != null) mechanicToastRect.gameObject.SetActive(false);
            if (transitionFadeImage != null)
            {
                transitionFadeImage.color = new Color(DominoPalette.SlateNight.r, DominoPalette.SlateNight.g, DominoPalette.SlateNight.b, 0f);
                transitionFadeImage.gameObject.SetActive(false);
            }

            RefreshSettingsControls();
            RefreshHud();
            if (board != null)
            {
                OnRunStateChanged(board.State);
            }
        }

        private void Update()
        {
            if (Screen.safeArea != lastSafeArea)
            {
                ApplySafeArea();
            }

            // Gentle title CTA pulse & prompt alpha wave (unscaled time)
            if (titleOverlayRoot != null && titleOverlayRoot.activeSelf)
            {
                float t = Time.unscaledTime;
                if (titlePlayButtonRect != null)
                {
                    float s = 1f + 0.025f * Mathf.Sin(t * 3.1f);
                    titlePlayButtonRect.localScale = new Vector3(s, s, 1f);
                }
                if (titlePromptText != null)
                {
                    Color c = DominoPalette.CrispFrost;
                    c.a = 0.50f + 0.45f * (0.5f + 0.5f * Mathf.Sin(t * 3.9f));
                    titlePromptText.color = c;
                }
            }
        }

        public void SetVisualTheme(DominoVisualTheme theme)
        {
            visualTheme = theme;
            ApplyStarSpriteIfPresent();
        }

        private void ApplyStarSpriteIfPresent()
        {
            Sprite starSp = (visualTheme != null && visualTheme.iconStar != null)
                ? visualTheme.iconStar
                : ProceduralSprites.Star5(128, 128f);

            ApplyStarArray(hudStarImages, starSp);
            ApplyStarArray(winStarImages, starSp);
            ApplyStarArray(levelGridStarSlots, starSp);
        }

        private static void ApplyStarArray(UnityEngine.UI.Image[] imgs, Sprite sp)
        {
            if (imgs == null) return;
            for (int i = 0; i < imgs.Length; i++)
            {
                if (imgs[i] != null) imgs[i].sprite = sp;
            }
        }

        private void ApplySafeArea()
        {
            if (safeAreaRoot == null || Screen.width <= 0 || Screen.height <= 0) return;
            Rect sa = Screen.safeArea;
            lastSafeArea = sa;

            Vector2 anchorMin = sa.position;
            Vector2 anchorMax = sa.position + sa.size;
            anchorMin.x /= Screen.width;
            anchorMin.y /= Screen.height;
            anchorMax.x /= Screen.width;
            anchorMax.y /= Screen.height;

            safeAreaRoot.anchorMin = anchorMin;
            safeAreaRoot.anchorMax = anchorMax;
            safeAreaRoot.offsetMin = Vector2.zero;
            safeAreaRoot.offsetMax = Vector2.zero;
        }

        public void OpenLevelSelect()
        {
            AudioManager.Instance?.PlayUiTap();
            if (levelSelectOverlayRoot == null || board == null) return;

            RefreshLevelSelectGrid();
            levelSelectOverlayRoot.transform.SetAsLastSibling();
            levelSelectOverlayRoot.SetActive(true);

            if (levelSelectCardRect != null && gameObject.activeInHierarchy)
            {
                StartCoroutine(Ease.Tween(0.24f, t =>
                {
                    levelSelectCardRect.localScale = Vector3.one * Ease.OutBack(t);
                }, null, unscaled: true));
            }
        }

        private void RefreshLevelSelectGrid()
        {
            if (board == null) return;

            int totalStars = board.GetTotalEarnedStars();
            int maxHandcraftedStars = LevelDatabase.HandcraftedCount * 3;
            if (levelSelectStarsText != null)
            {
                levelSelectStarsText.text = $"ÉTOILES  {totalStars} / {maxHandcraftedStars}";
            }

            bool hasCustomStar = visualTheme != null && visualTheme.iconStar != null;
            Color litStarCol = hasCustomStar ? Color.white : DominoPalette.StarGold;
            Color dimStarCol = new Color(0.26f, 0.33f, 0.48f, 0.40f);

            if (levelGridButtons != null)
            {
                for (int i = 0; i < levelGridButtons.Length; i++)
                {
                    int lvl = i + 1;
                    bool unlocked = lvl <= board.HighestUnlockedLevel;
                    bool isCurrent = lvl == board.CurrentLevelNumber;
                    int earned = board.GetLevelStars(lvl);
                    int ch = LevelDatabase.GetChapterForLevel(lvl);

                    if (levelGridBackgrounds != null && i < levelGridBackgrounds.Length && levelGridBackgrounds[i] != null)
                    {
                        if (!unlocked)
                        {
                            levelGridBackgrounds[i].color = DominoPalette.EmptySlot;
                        }
                        else if (isCurrent)
                        {
                            levelGridBackgrounds[i].color = Color.Lerp(DominoPalette.CardElevated, DominoPalette.ChapterAccent(ch), 0.28f);
                        }
                        else
                        {
                            levelGridBackgrounds[i].color = DominoPalette.DeepChassis;
                        }
                    }

                    if (levelGridNumbers != null && i < levelGridNumbers.Length && levelGridNumbers[i] != null)
                    {
                        levelGridNumbers[i].text = lvl.ToString();
                        Color mutedLocked = DominoPalette.MutedText;
                        mutedLocked.a = 0.35f;
                        levelGridNumbers[i].color = unlocked ? DominoPalette.CrispFrost : mutedLocked;
                    }

                    if (levelGridStarSlots != null)
                    {
                        for (int s = 0; s < 3; s++)
                        {
                            int idx = i * 3 + s;
                            if (idx < levelGridStarSlots.Length && levelGridStarSlots[idx] != null)
                            {
                                levelGridStarSlots[idx].gameObject.SetActive(unlocked);
                                levelGridStarSlots[idx].color = s < earned ? litStarCol : dimStarCol;
                            }
                        }
                    }
                }
            }

            if (infiniteModeButton != null && infiniteModeLabel != null)
            {
                bool infUnlocked = board.HighestUnlockedLevel > LevelDatabase.HandcraftedCount;
                infiniteModeLabel.text = infUnlocked
                    ? $"MODE INFINI · NIVEAU {Mathf.Max(LevelDatabase.HandcraftedCount + 1, board.CurrentLevelNumber)}"
                    : $"MODE INFINI (TERMINE LE NIVEAU {LevelDatabase.HandcraftedCount})";
                var img = infiniteModeButton.GetComponent<UnityEngine.UI.Image>();
                if (img != null)
                {
                    img.color = infUnlocked ? DominoPalette.PortalEmerald : DominoPalette.EmptySlot;
                }
                infiniteModeLabel.color = infUnlocked ? DominoPalette.SlateNight : DominoPalette.MutedText;
            }
        }

        private void RefreshSettingsControls()
        {
            if (AudioManager.Instance == null) return;

            if (musicSlider != null) musicSlider.SetValueWithoutNotify(AudioManager.Instance.MusicVolume);
            if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(AudioManager.Instance.SfxVolume);
            if (hapticsToggleLabel != null)
            {
                hapticsToggleLabel.text = AudioManager.Instance.HapticsEnabled ? "VIBRATIONS : ON" : "VIBRATIONS : OFF";
            }
            if (shakeToggleLabel != null)
            {
                shakeToggleLabel.text = AudioManager.Instance.ScreenShakeEnabled ? "SECOUSSES : ON" : "SECOUSSES : OFF";
            }
        }

        public void RefreshHud()
        {
            if (board == null || board.CurrentLevel == null) return;

            // Title screen dynamic labels
            if (titlePlayButtonLabel != null)
            {
                titlePlayButtonLabel.text = $"JOUER · NIVEAU {board.CurrentLevelNumber}";
            }
            if (titleStatsText != null)
            {
                int totalStars = board.GetTotalEarnedStars();
                titleStatsText.text = $"ÉTOILES  {totalStars} / {LevelDatabase.HandcraftedCount * 3}   ·   SÉRIE MAX {board.BestStreak}";
            }

            if (chapterTagText != null)
            {
                chapterTagText.text = DominoPalette.ChapterName(board.CurrentLevel.chapter);
                chapterTagText.color = DominoPalette.ChapterAccent(board.CurrentLevel.chapter);
            }
            if (levelTitleText != null)
            {
                levelTitleText.text = $"NIVEAU {board.CurrentLevelNumber}";
            }
            if (levelSubtitleText != null)
            {
                levelSubtitleText.text = board.CurrentLevel.title.ToUpperInvariant();
            }
            if (crystalsGoalText != null)
            {
                crystalsGoalText.text = $"CRISTAUX  {board.LitCrystalsCount} / {board.TotalCrystalsCount}";
            }

            float targetFill = board.TotalCrystalsCount > 0
                ? Mathf.Clamp01((float)board.LitCrystalsCount / board.TotalCrystalsCount)
                : 0f;
            AnimateCrystalBar(targetFill);

            if (streakBadgeRoot != null && streakBadgeText != null)
            {
                bool showStreak = board.CurrentStreak >= 2;
                streakBadgeRoot.SetActive(showStreak);
                if (showStreak)
                {
                    float mult = DominoBoardController.ComputeStreakMultiplier(board.CurrentStreak);
                    streakBadgeText.text = $"SÉRIE {board.CurrentStreak} · ×{mult:0.##}";
                }
            }

            int moves = board.MovesRemaining;
            if (movesCountText != null)
            {
                movesCountText.text = moves.ToString();
                if (lastMovesShown != moves && lastMovesShown >= 0 && gameObject.activeInHierarchy)
                {
                    StartCoroutine(PopRectRoutine(movesCountText.rectTransform, 1.24f, 0.14f));
                }
                lastMovesShown = moves;
            }

            if (movesPillImage != null)
            {
                movesPillImage.color = moves <= 2
                    ? new Color(0.45f, 0.14f, 0.28f, 0.96f)
                    : DominoPalette.DeepChassis;
            }

            int projectedStars = DominoBoardController.ComputeStars(moves);
            bool hasCustomStar = visualTheme != null && visualTheme.iconStar != null;
            Color activeStarColor = hasCustomStar ? Color.white : DominoPalette.StarGold;
            Color dimStarColor = new Color(0.30f, 0.36f, 0.52f, 0.42f);
            if (hudStarImages != null)
            {
                for (int i = 0; i < hudStarImages.Length; i++)
                {
                    if (hudStarImages[i] == null) continue;
                    hudStarImages[i].color = i < projectedStars ? activeStarColor : dimStarColor;
                }
            }

            if (undoButton != null)
            {
                undoButton.interactable = board.CanUndo;
            }
        }

        private void AnimateCrystalBar(float targetFill)
        {
            if (crystalFillImage == null) return;
            if (!gameObject.activeInHierarchy)
            {
                currentCrystalFill = targetFill;
                crystalFillImage.fillAmount = targetFill;
                return;
            }

            if (crystalFillRoutine != null) StopCoroutine(crystalFillRoutine);
            crystalFillRoutine = StartCoroutine(TweenCrystalFillRoutine(currentCrystalFill, targetFill));
        }

        private IEnumerator TweenCrystalFillRoutine(float startFill, float endFill)
        {
            yield return Ease.Tween(0.28f, t =>
            {
                currentCrystalFill = Mathf.Lerp(startFill, endFill, Ease.OutCubic(t));
                if (crystalFillImage != null)
                {
                    crystalFillImage.fillAmount = currentCrystalFill;
                    Color fillC = Color.Lerp(DominoPalette.TrackLiveCyan, DominoPalette.OverdriveMagenta, currentCrystalFill * 0.65f);
                    fillC *= 0.68f;
                    fillC.a = 0.92f;
                    crystalFillImage.color = fillC;
                }
            }, null, unscaled: true);
            currentCrystalFill = endFill;
            crystalFillRoutine = null;
        }

        private void ShowMechanicToast(string hintText)
        {
            if (mechanicToastRect == null || mechanicToastText == null || string.IsNullOrEmpty(hintText)) return;
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            toastRoutine = StartCoroutine(MechanicToastRoutine(hintText));
        }

        private IEnumerator MechanicToastRoutine(string text)
        {
            mechanicToastText.text = text;
            mechanicToastRect.gameObject.SetActive(true);
            Vector2 hiddenPos = new Vector2(0f, -200f);
            Vector2 shownPos = new Vector2(0f, -296f);

            yield return Ease.Tween(0.28f, t =>
            {
                float e = Ease.OutBack(t);
                mechanicToastRect.anchoredPosition = Vector2.LerpUnclamped(hiddenPos, shownPos, e);
                mechanicToastRect.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, t);
            }, null, unscaled: true);

            yield return new WaitForSecondsRealtime(2.8f);

            yield return Ease.Tween(0.24f, t =>
            {
                mechanicToastRect.anchoredPosition = Vector2.Lerp(shownPos, hiddenPos, Ease.OutCubic(t));
                mechanicToastRect.localScale = Vector3.one * Mathf.Lerp(1f, 0.85f, t);
            }, null, unscaled: true);

            mechanicToastRect.gameObject.SetActive(false);
            toastRoutine = null;
        }

        private void OnRunStateChanged(RunState state)
        {
            bool isTitle = state == RunState.Title;
            bool isPaused = state == RunState.Paused;
            bool isPlaying = state == RunState.Playing;

            if (titleOverlayRoot != null) titleOverlayRoot.SetActive(isTitle);
            if (gameplayHudRoot != null) gameplayHudRoot.SetActive(!isTitle);
            if (pauseModalRoot != null)
            {
                if (isPaused) pauseModalRoot.transform.SetAsLastSibling();
                pauseModalRoot.SetActive(isPaused);
                if (isPaused)
                {
                    RefreshSettingsControls();
                    if (pauseCardRect != null && gameObject.activeInHierarchy)
                    {
                        StartCoroutine(Ease.Tween(0.22f, t =>
                        {
                            pauseCardRect.localScale = Vector3.one * Ease.OutBack(t);
                        }, null, unscaled: true));
                    }
                }
            }

            if (undoButton != null) undoButton.interactable = isPlaying && board != null && board.CanUndo;
            if (hintButton != null) hintButton.interactable = isPlaying;
            if (sparkButton != null) sparkButton.interactable = isPlaying;
            if (organizeButton != null) organizeButton.interactable = isPlaying;

            if (state == RunState.Playing || state == RunState.Ready || state == RunState.Title)
            {
                if (winModalRoot != null) winModalRoot.SetActive(false);
                if (loseModalRoot != null) loseModalRoot.SetActive(false);
            }
            else if (state == RunState.OutOfMoves)
            {
                ShowLoseModal();
            }
        }

        private void OnLevelWon(WinSummary summary)
        {
            if (winModalRoot == null) return;
            winModalRoot.SetActive(true);
            if (loseModalRoot != null) loseModalRoot.SetActive(false);
            StartCoroutine(AnimateWinModalRoutine(summary));
        }

        private IEnumerator AnimateWinModalRoutine(WinSummary summary)
        {
            if (winCardRect != null) winCardRect.localScale = Vector3.zero;

            if (winStarImages != null)
            {
                for (int i = 0; i < winStarImages.Length; i++)
                {
                    if (winStarImages[i] == null) continue;
                    winStarImages[i].color = new Color(0.25f, 0.31f, 0.46f, 0.55f);
                    winStarImages[i].rectTransform.localScale = Vector3.one;
                }
            }

            if (winBreakdownText != null)
            {
                string multStr = summary.streakMultiplier > 1.01f
                    ? $"  ·  SÉRIE {summary.streakCount} (×{summary.streakMultiplier:0.##})"
                    : string.Empty;
                winBreakdownText.text = $"CRISTAUX +{summary.baseScore}  ·  BONUS +{summary.moveBonus}{multStr}";
            }

            if (winTotalScoreText != null && board != null)
            {
                winTotalScoreText.text = $"TOTAL : {board.TotalSavedScore:N0} PTS";
            }

            if (winCardRect != null)
            {
                yield return Ease.Tween(0.28f, t =>
                {
                    winCardRect.localScale = Vector3.one * Ease.OutBack(t);
                }, null, unscaled: true);
            }

            bool hasCustomWinStar = visualTheme != null && visualTheme.iconStar != null;
            Color winStarColor = hasCustomWinStar ? Color.white : DominoPalette.StarGold;
            if (winStarImages != null)
            {
                for (int i = 0; i < winStarImages.Length && i < summary.stars; i++)
                {
                    UnityEngine.UI.Image starImg = winStarImages[i];
                    if (starImg != null)
                    {
                        starImg.color = winStarColor;
                        AudioManager.Instance?.PlayStarChime(i);
                        StartCoroutine(PopRectRoutine(starImg.rectTransform, 1.42f, 0.24f));
                    }
                    yield return new WaitForSecondsRealtime(0.14f);
                }
            }

            if (winScoreText != null)
            {
                yield return Ease.Tween(0.36f, t =>
                {
                    int current = Mathf.RoundToInt(Mathf.Lerp(0f, summary.totalLevelScore, Ease.OutCubic(t)));
                    winScoreText.text = $"+{current} PTS";
                }, null, unscaled: true);
            }
        }

        private void ShowLoseModal()
        {
            if (loseModalRoot == null) return;
            loseModalRoot.SetActive(true);
            if (winModalRoot != null) winModalRoot.SetActive(false);

            if (loseCardRect != null)
            {
                StartCoroutine(Ease.Tween(0.26f, t =>
                {
                    loseCardRect.localScale = Vector3.one * Ease.OutBack(t);
                }, null, unscaled: true));
            }
        }

        private void RunWithTransition(System.Action action)
        {
            if (transitionFadeImage == null || !gameObject.activeInHierarchy)
            {
                action?.Invoke();
                return;
            }
            if (fadeRoutine != null) StopCoroutine(fadeRoutine);
            fadeRoutine = StartCoroutine(TransitionFadeRoutine(action));
        }

        private IEnumerator TransitionFadeRoutine(System.Action midAction)
        {
            transitionFadeImage.gameObject.SetActive(true);
            Color baseCol = DominoPalette.SlateNight;

            yield return Ease.Tween(0.14f, t =>
            {
                Color c = baseCol;
                c.a = Ease.OutCubic(t);
                transitionFadeImage.color = c;
            }, null, unscaled: true);

            midAction?.Invoke();

            yield return Ease.Tween(0.18f, t =>
            {
                Color c = baseCol;
                c.a = 1f - Ease.OutCubic(t);
                transitionFadeImage.color = c;
            }, null, unscaled: true);

            transitionFadeImage.gameObject.SetActive(false);
            fadeRoutine = null;
        }

        private static IEnumerator PopRectRoutine(RectTransform rect, float peakScale, float duration)
        {
            if (rect == null) yield break;
            yield return Ease.Tween(duration, t =>
            {
                if (rect == null) return;
                float s = 1f + (peakScale - 1f) * Mathf.Sin(t * Mathf.PI);
                rect.localScale = new Vector3(s, s, 1f);
            }, null, unscaled: true);
            if (rect != null) rect.localScale = Vector3.one;
        }
    }
}
