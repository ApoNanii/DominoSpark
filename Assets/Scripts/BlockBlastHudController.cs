using System.Collections;
using TMPro;
using UnityEngine;

namespace DominoSpark
{
    /// <summary>
    /// Vibrant glossy mobile HUD & Shell for Domino Spark v3.0 (Block Blast x Domino Spark):
    /// Clean minimal top HUD (Record, giant animated Score, Level progress bar, Combo Flame, Options),
    /// Bottom power-up bar (Hint, Bomb 3x3, Replay), Juicy Callout Banner,
    /// Glossy Title Screen, Pause/Settings Modal, and Game Over / Revive Modal.
    /// </summary>
    public class BlockBlastHudController : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private BlockBlastController game;
        [SerializeField] private MonetizationHooks monetizationHooks;
        [SerializeField] private RectTransform safeAreaRoot;

        [Header("Gameplay HUD")]
        [SerializeField] private GameObject gameplayHudRoot;
        [SerializeField] private TextMeshProUGUI scoreText;
        [SerializeField] private TextMeshProUGUI bestScoreText;
        [SerializeField] private TextMeshProUGUI levelLabelText;
        [SerializeField] private UnityEngine.UI.Image levelFillImage;
        [SerializeField] private GameObject comboBadgeRoot;
        [SerializeField] private TextMeshProUGUI comboBadgeText;
        [SerializeField] private UnityEngine.UI.Button pauseButton;

        [Header("Bottom Power-Ups")]
        [SerializeField] private UnityEngine.UI.Button hintButton;
        [SerializeField] private UnityEngine.UI.Button bombButton;
        [SerializeField] private UnityEngine.UI.Button restartButton;

        [Header("Juicy Callout Banner")]
        [SerializeField] private RectTransform calloutRect;
        [SerializeField] private TextMeshProUGUI calloutText;

        [Header("Title Overlay")]
        [SerializeField] private GameObject titleOverlayRoot;
        [SerializeField] private RectTransform titlePlayBtnRect;
        [SerializeField] private UnityEngine.UI.Button titlePlayButton;
        [SerializeField] private TextMeshProUGUI titleBestText;
        [SerializeField] private UnityEngine.UI.Button titleSettingsButton;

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
        [SerializeField] private UnityEngine.UI.Button pauseTitleButton;

        [Header("Game Over / Revive Modal")]
        [SerializeField] private GameObject gameOverModalRoot;
        [SerializeField] private RectTransform gameOverCardRect;
        [SerializeField] private TextMeshProUGUI finalScoreText;
        [SerializeField] private TextMeshProUGUI finalBestText;
        [SerializeField] private GameObject newRecordBadge;
        [SerializeField] private UnityEngine.UI.Button reviveButton;
        [SerializeField] private UnityEngine.UI.Button playAgainButton;

        private Rect lastSafeArea;
        private int displayedScore;
        private float displayedLevelFill;
        private Coroutine scoreTweenRoutine;
        private Coroutine fillTweenRoutine;
        private Coroutine calloutRoutine;

        private void Awake()
        {
            if (game == null) game = FindAnyObjectByType<BlockBlastController>();
            if (monetizationHooks == null) monetizationHooks = FindAnyObjectByType<MonetizationHooks>();

            if (pauseButton != null)
                pauseButton.onClick.AddListener(() => { AudioManager.Instance?.PlayUiTap(); game?.SetPaused(true); });

            if (hintButton != null)
                hintButton.onClick.AddListener(() => { AudioManager.Instance?.PlayUiTap(); monetizationHooks?.OnHintRequested(); });

            if (bombButton != null)
                bombButton.onClick.AddListener(() => { AudioManager.Instance?.PlayUiTap(); monetizationHooks?.OnOrganizeAllRequested(); });

            if (restartButton != null)
                restartButton.onClick.AddListener(() => game?.RestartRun());

            if (titlePlayButton != null)
                titlePlayButton.onClick.AddListener(() => game?.StartGameFromTitle());

            if (titleSettingsButton != null)
                titleSettingsButton.onClick.AddListener(() => { AudioManager.Instance?.PlayUiTap(); game?.SetPaused(true); });

            if (musicSlider != null)
                musicSlider.onValueChanged.AddListener(v => { if (AudioManager.Instance != null) AudioManager.Instance.MusicVolume = v; });

            if (sfxSlider != null)
                sfxSlider.onValueChanged.AddListener(v => { if (AudioManager.Instance != null) AudioManager.Instance.SfxVolume = v; });

            if (hapticsToggleButton != null)
                hapticsToggleButton.onClick.AddListener(() =>
                {
                    if (AudioManager.Instance != null)
                    {
                        AudioManager.Instance.HapticsEnabled = !AudioManager.Instance.HapticsEnabled;
                        AudioManager.Instance.PlayUiTap();
                        RefreshSettings();
                    }
                });

            if (shakeToggleButton != null)
                shakeToggleButton.onClick.AddListener(() =>
                {
                    if (AudioManager.Instance != null)
                    {
                        AudioManager.Instance.ScreenShakeEnabled = !AudioManager.Instance.ScreenShakeEnabled;
                        AudioManager.Instance.PlayUiTap();
                        RefreshSettings();
                    }
                });

            if (resumeButton != null)
                resumeButton.onClick.AddListener(() => { AudioManager.Instance?.PlayUiTap(); game?.SetPaused(false); });

            if (pauseRestartButton != null)
                pauseRestartButton.onClick.AddListener(() => { game?.SetPaused(false); game?.RestartRun(); });

            if (pauseTitleButton != null)
                pauseTitleButton.onClick.AddListener(() => game?.ReturnToTitle());

            if (reviveButton != null)
                reviveButton.onClick.AddListener(() => { AudioManager.Instance?.PlayUiTap(); monetizationHooks?.RequestExtraMovesContinue(); });

            if (playAgainButton != null)
                playAgainButton.onClick.AddListener(() => game?.RestartRun());
        }

        private void OnEnable()
        {
            if (game != null)
            {
                game.StatsChanged += RefreshHud;
                game.StateChanged += OnStateChanged;
                game.CalloutTriggered += ShowCallout;
            }
        }

        private void OnDisable()
        {
            if (game != null)
            {
                game.StatsChanged -= RefreshHud;
                game.StateChanged -= OnStateChanged;
                game.CalloutTriggered -= ShowCallout;
            }
        }

        private void Start()
        {
            ApplySafeArea();
            if (calloutRect != null) calloutRect.gameObject.SetActive(false);
            if (pauseModalRoot != null) pauseModalRoot.SetActive(false);
            if (gameOverModalRoot != null) gameOverModalRoot.SetActive(false);
            RefreshSettings();
            RefreshHud();
            if (game != null) OnStateChanged(game.State);
        }

        private void Update()
        {
            if (Screen.safeArea != lastSafeArea) ApplySafeArea();

            if (titleOverlayRoot != null && titleOverlayRoot.activeSelf && titlePlayBtnRect != null)
            {
                float s = 1f + 0.032f * Mathf.Sin(Time.unscaledTime * 3.6f);
                titlePlayBtnRect.localScale = new Vector3(s, s, 1f);
            }
        }

        private void ApplySafeArea()
        {
            if (safeAreaRoot == null || Screen.width <= 0 || Screen.height <= 0) return;
            Rect sa = Screen.safeArea;
            lastSafeArea = sa;

            Vector2 min = sa.position;
            Vector2 max = sa.position + sa.size;
            min.x /= Screen.width; min.y /= Screen.height;
            max.x /= Screen.width; max.y /= Screen.height;
            safeAreaRoot.anchorMin = min;
            safeAreaRoot.anchorMax = max;
            safeAreaRoot.offsetMin = Vector2.zero;
            safeAreaRoot.offsetMax = Vector2.zero;
        }

        private void RefreshSettings()
        {
            if (AudioManager.Instance == null) return;
            if (musicSlider != null) musicSlider.SetValueWithoutNotify(AudioManager.Instance.MusicVolume);
            if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(AudioManager.Instance.SfxVolume);
            if (hapticsToggleLabel != null)
                hapticsToggleLabel.text = AudioManager.Instance.HapticsEnabled ? "VIBRATIONS : ON" : "VIBRATIONS : OFF";
            if (shakeToggleLabel != null)
                shakeToggleLabel.text = AudioManager.Instance.ScreenShakeEnabled ? "SECOUSSES : ON" : "SECOUSSES : OFF";
        }

        public void RefreshHud()
        {
            if (game == null) return;

            if (bestScoreText != null) bestScoreText.text = $"RECORD  {game.BestScore:N0}";
            if (titleBestText != null) titleBestText.text = $"RECORD  {game.BestScore:N0}   ·   NIVEAU {game.BestLevel}";
            if (levelLabelText != null) levelLabelText.text = $"NIVEAU {game.Level}";

            // Smooth count-up score
            if (scoreText != null)
            {
                if (!gameObject.activeInHierarchy || game.Score == 0)
                {
                    displayedScore = game.Score;
                    scoreText.text = displayedScore.ToString("N0");
                }
                else if (displayedScore != game.Score)
                {
                    if (scoreTweenRoutine != null) StopCoroutine(scoreTweenRoutine);
                    scoreTweenRoutine = StartCoroutine(ScoreTweenRoutine(displayedScore, game.Score));
                }
            }

            // Smooth level progress fill
            if (levelFillImage != null)
            {
                float target = game.LevelProgressRatio;
                if (!gameObject.activeInHierarchy)
                {
                    displayedLevelFill = target;
                    levelFillImage.fillAmount = target;
                }
                else
                {
                    if (fillTweenRoutine != null) StopCoroutine(fillTweenRoutine);
                    fillTweenRoutine = StartCoroutine(FillTweenRoutine(displayedLevelFill, target));
                }
            }

            if (comboBadgeRoot != null && comboBadgeText != null)
            {
                bool show = game.ComboStreak >= 2;
                comboBadgeRoot.SetActive(show);
                if (show)
                {
                    comboBadgeText.text = game.IsFeverMode
                        ? $"FEVER ×{game.ComboStreak} !"
                        : $"COMBO ×{game.ComboStreak}";
                }
            }
        }

        private IEnumerator ScoreTweenRoutine(int from, int to)
        {
            yield return Ease.Tween(0.26f, t =>
            {
                displayedScore = Mathf.RoundToInt(Mathf.Lerp(from, to, Ease.OutCubic(t)));
                if (scoreText != null) scoreText.text = displayedScore.ToString("N0");
            }, null, unscaled: true);
            displayedScore = to;
            if (scoreText != null) scoreText.text = to.ToString("N0");
            scoreTweenRoutine = null;
        }

        private IEnumerator FillTweenRoutine(float from, float to)
        {
            yield return Ease.Tween(0.28f, t =>
            {
                displayedLevelFill = Mathf.Lerp(from, to, Ease.OutCubic(t));
                if (levelFillImage != null) levelFillImage.fillAmount = displayedLevelFill;
            }, null, unscaled: true);
            displayedLevelFill = to;
            fillTweenRoutine = null;
        }

        private void ShowCallout(string text, Color color)
        {
            if (calloutRect == null || calloutText == null || !gameObject.activeInHierarchy) return;
            if (calloutRoutine != null) StopCoroutine(calloutRoutine);
            calloutRoutine = StartCoroutine(CalloutRoutine(text, color));
        }

        private IEnumerator CalloutRoutine(string text, Color color)
        {
            calloutText.text = text;
            calloutText.color = color;
            calloutRect.gameObject.SetActive(true);
            calloutRect.localScale = Vector3.zero;

            yield return Ease.Tween(0.24f, t =>
            {
                calloutRect.localScale = Vector3.one * Ease.OutBack(t);
            }, null, unscaled: true);

            yield return new WaitForSecondsRealtime(0.95f);

            yield return Ease.Tween(0.20f, t =>
            {
                calloutRect.localScale = Vector3.one * (1f - Ease.OutCubic(t));
            }, null, unscaled: true);

            calloutRect.gameObject.SetActive(false);
            calloutRoutine = null;
        }

        private void OnStateChanged(BlastRunState state)
        {
            bool isTitle = state == BlastRunState.Title;
            bool isPaused = state == BlastRunState.Paused;
            bool isOver = state == BlastRunState.GameOver;

            if (titleOverlayRoot != null) titleOverlayRoot.SetActive(isTitle);
            if (gameplayHudRoot != null) gameplayHudRoot.SetActive(!isTitle);

            if (pauseModalRoot != null)
            {
                if (isPaused) pauseModalRoot.transform.SetAsLastSibling();
                pauseModalRoot.SetActive(isPaused);
                if (isPaused)
                {
                    RefreshSettings();
                    if (pauseCardRect != null && gameObject.activeInHierarchy)
                        StartCoroutine(Ease.Tween(0.22f, t => pauseCardRect.localScale = Vector3.one * Ease.OutBack(t), null, true));
                }
            }

            if (gameOverModalRoot != null)
            {
                if (isOver) gameOverModalRoot.transform.SetAsLastSibling();
                gameOverModalRoot.SetActive(isOver);
                if (isOver && game != null)
                {
                    if (finalScoreText != null) finalScoreText.text = game.Score.ToString("N0");
                    if (finalBestText != null) finalBestText.text = $"RECORD : {game.BestScore:N0}";
                    if (newRecordBadge != null) newRecordBadge.SetActive(game.IsNewRecord);
                    if (gameOverCardRect != null && gameObject.activeInHierarchy)
                        StartCoroutine(Ease.Tween(0.26f, t => gameOverCardRect.localScale = Vector3.one * Ease.OutBack(t), null, true));
                }
            }
        }
    }
}
