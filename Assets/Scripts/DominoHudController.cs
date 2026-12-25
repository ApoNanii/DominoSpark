using System.Collections;
using TMPro;
using UnityEngine;

namespace DominoSpark
{
    /// <summary>
    /// Responsive Portrait (9:16) HUD & End-State Modals respecting iPhone Safe Area.
    /// Uses fully qualified UnityEngine.UI types per uGUI best practices.
    /// </summary>
    public class DominoHudController : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private DominoBoardController board;
        [SerializeField] private MonetizationHooks monetizationHooks;
        [SerializeField] private DominoVisualTheme visualTheme;
        [SerializeField] private RectTransform safeAreaRoot;

        [Header("Top HUD")]
        [SerializeField] private TextMeshProUGUI levelTitleText;
        [SerializeField] private TextMeshProUGUI levelSubtitleText;
        [SerializeField] private TextMeshProUGUI crystalsGoalText;
        [SerializeField] private TextMeshProUGUI movesCountText;
        [SerializeField] private UnityEngine.UI.Image movesPillImage;
        [SerializeField] private UnityEngine.UI.Image[] hudStarImages;
        [SerializeField] private UnityEngine.UI.Button muteButton;
        [SerializeField] private TextMeshProUGUI muteButtonLabel;

        [Header("Bottom Bar")]
        [SerializeField] private UnityEngine.UI.Button hintButton;
        [SerializeField] private UnityEngine.UI.Button sparkButton;
        [SerializeField] private UnityEngine.UI.Button organizeButton;
        [SerializeField] private UnityEngine.UI.Button restartSmallButton;

        [Header("Win Modal")]
        [SerializeField] private GameObject winModalRoot;
        [SerializeField] private RectTransform winCardRect;
        [SerializeField] private UnityEngine.UI.Image[] winStarImages;
        [SerializeField] private TextMeshProUGUI winScoreText;
        [SerializeField] private TextMeshProUGUI winTotalScoreText;
        [SerializeField] private UnityEngine.UI.Button nextLevelButton;
        [SerializeField] private UnityEngine.UI.Button winReplayButton;

        [Header("Out Of Moves Modal")]
        [SerializeField] private GameObject loseModalRoot;
        [SerializeField] private RectTransform loseCardRect;
        [SerializeField] private UnityEngine.UI.Button retryButton;
        [SerializeField] private UnityEngine.UI.Button extraMovesButton;

        private Rect lastSafeArea;
        private int lastMovesShown = -1;

        private void Awake()
        {
            if (board == null) board = FindAnyObjectByType<DominoBoardController>();
            if (monetizationHooks == null) monetizationHooks = FindAnyObjectByType<MonetizationHooks>();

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
                sparkButton.onClick.AddListener(() =>
                {
                    board?.TriggerManualSpark();
                });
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

            if (muteButton != null)
            {
                muteButton.onClick.AddListener(() =>
                {
                    if (AudioManager.Instance != null)
                    {
                        AudioManager.Instance.IsMuted = !AudioManager.Instance.IsMuted;
                        if (!AudioManager.Instance.IsMuted) AudioManager.Instance.PlayUiTap();
                        RefreshMuteLabel();
                    }
                });
            }

            if (nextLevelButton != null)
            {
                nextLevelButton.onClick.AddListener(() => board?.NextLevel());
            }

            if (winReplayButton != null)
            {
                winReplayButton.onClick.AddListener(() => board?.RestartLevel());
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
            }
        }

        private void OnDisable()
        {
            if (board != null)
            {
                board.BoardStatsChanged -= RefreshHud;
                board.StateChanged -= OnRunStateChanged;
                board.LevelWon -= OnLevelWon;
            }
        }

        private void Start()
        {
            ApplySafeArea();
            ApplyStarSpriteIfPresent();
            RefreshMuteLabel();
            RefreshHud();
            if (winModalRoot != null) winModalRoot.SetActive(false);
            if (loseModalRoot != null) loseModalRoot.SetActive(false);
        }

        private void Update()
        {
            if (Screen.safeArea != lastSafeArea)
            {
                ApplySafeArea();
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

            if (hudStarImages != null)
            {
                foreach (var img in hudStarImages)
                {
                    if (img != null) img.sprite = starSp;
                }
            }

            if (winStarImages != null)
            {
                foreach (var img in winStarImages)
                {
                    if (img != null) img.sprite = starSp;
                }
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

        public void RefreshHud()
        {
            if (board == null || board.CurrentLevel == null) return;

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

            int moves = board.MovesRemaining;
            if (movesCountText != null)
            {
                movesCountText.text = moves.ToString();
                if (lastMovesShown != moves && lastMovesShown >= 0 && gameObject.activeInHierarchy)
                {
                    StartCoroutine(PopRectRoutine(movesCountText.rectTransform, 1.22f, 0.14f));
                }
                lastMovesShown = moves;
            }

            if (movesPillImage != null)
            {
                movesPillImage.color = moves <= 2
                    ? new Color(0.42f, 0.14f, 0.28f, 0.96f)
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
        }

        private void RefreshMuteLabel()
        {
            if (muteButtonLabel == null) return;
            bool muted = AudioManager.Instance != null && AudioManager.Instance.IsMuted;
            muteButtonLabel.text = muted ? "SON OFF" : "SON ON";
        }

        private void OnRunStateChanged(RunState state)
        {
            bool interactive = state == RunState.Playing;
            if (hintButton != null) hintButton.interactable = interactive;
            if (sparkButton != null) sparkButton.interactable = interactive;
            if (organizeButton != null) organizeButton.interactable = interactive;

            if (state == RunState.Playing || state == RunState.Ready)
            {
                if (winModalRoot != null) winModalRoot.SetActive(false);
                if (loseModalRoot != null) loseModalRoot.SetActive(false);
            }
            else if (state == RunState.OutOfMoves)
            {
                ShowLoseModal();
            }
        }

        private void OnLevelWon(int levelNumber, int stars, int score)
        {
            if (winModalRoot == null) return;
            winModalRoot.SetActive(true);
            if (loseModalRoot != null) loseModalRoot.SetActive(false);
            StartCoroutine(AnimateWinModalRoutine(stars, score));
        }

        private IEnumerator AnimateWinModalRoutine(int stars, int score)
        {
            if (winCardRect != null)
            {
                winCardRect.localScale = Vector3.zero;
            }

            if (winStarImages != null)
            {
                for (int i = 0; i < winStarImages.Length; i++)
                {
                    if (winStarImages[i] == null) continue;
                    winStarImages[i].color = new Color(0.25f, 0.31f, 0.46f, 0.6f);
                    winStarImages[i].rectTransform.localScale = Vector3.one;
                }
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

            // Count-up score & pop stars in sequence
            bool hasCustomWinStar = visualTheme != null && visualTheme.iconStar != null;
            Color winStarColor = hasCustomWinStar ? Color.white : DominoPalette.StarGold;
            if (winStarImages != null)
            {
                for (int i = 0; i < winStarImages.Length && i < stars; i++)
                {
                    UnityEngine.UI.Image starImg = winStarImages[i];
                    if (starImg != null)
                    {
                        starImg.color = winStarColor;
                        StartCoroutine(PopRectRoutine(starImg.rectTransform, 1.35f, 0.22f));
                    }
                    yield return new WaitForSecondsRealtime(0.11f);
                }
            }

            if (winScoreText != null)
            {
                yield return Ease.Tween(0.32f, t =>
                {
                    int current = Mathf.RoundToInt(Mathf.Lerp(0f, score, Ease.OutCubic(t)));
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
