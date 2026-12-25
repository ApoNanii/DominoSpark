using System.IO;
using System.Reflection;
using DominoSpark;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Studio.Editor
{
    /// <summary>
    /// Builds and wires the complete Domino Spark scene (Camera, URP Bloom Volume, Audio,
    /// MonetizationHooks, SparkFxManager, DominoBoardController, ScreenSpaceCamera HUD + Modals).
    /// </summary>
    public static class DominoSceneBuilder
    {
        private const string ThemeAssetPath = "Assets/Settings/DominoVisualTheme.asset";
        private const string VolumeProfilePath = "Assets/Settings/DominoPostProcess.asset";
        private const string MainScenePath = "Assets/Scenes/SampleScene.unity";

        [MenuItem("Tools/Studio/Build Domino Spark Scene")]
        public static void BuildSceneMenu()
        {
            BuildOrRefreshScene();
        }

        [MenuItem("Tools/Studio/Bind Nano Banana Sprites To Theme")]
        public static void BindSpritesMenu()
        {
            SpriteImportPipeline.ProcessRawNanoBananaSprites();
            DominoVisualTheme theme = EnsureVisualThemeAsset();
            BindAvailableSprites(theme);
            RefreshLiveThemeInOpenScene(theme);
        }

        public static string BuildOrRefreshScene()
        {
            EnsureTmpEssentials();
            EnsureUrpHdrAndVolumeProfile(out VolumeProfile volumeProfile);
            DominoVisualTheme theme = EnsureVisualThemeAsset();
            BindAvailableSprites(theme);

            Scene scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);

            // Clear previous objects cleanly so rebuilds are idempotent
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Object.DestroyImmediate(root);
            }

            // 1. Main Camera (Portrait 9:16 friendly orthographic 2D + URP Post-Processing)
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = DominoPalette.SlateNight;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            camGo.AddComponent<AudioListener>();

            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.renderType = CameraRenderType.Base;

            // 2. URP 2D Global Light (if Light2D exists in Universal 2D)
            var lightGo = new GameObject("Global Light 2D");
            var light2D = lightGo.AddComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Global;
            light2D.intensity = 1.0f;
            light2D.color = Color.white;

            // 3. Global Post-Process Volume (Bloom + Subtle Vignette)
            var volGo = new GameObject("Global Volume");
            volGo.layer = 0;
            var volume = volGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = volumeProfile;

            // 4. Studio Managers
            var managersGo = new GameObject("DominoManagers");
            managersGo.AddComponent<AudioManager>();
            var hooks = managersGo.AddComponent<MonetizationHooks>();
            var fx = managersGo.AddComponent<SparkFxManager>();
            SetSerializedField(fx, "theme", theme);

            var boardGo = new GameObject("DominoBoard");
            var board = boardGo.AddComponent<DominoBoardController>();
            SetSerializedField(board, "visualTheme", theme);
            SetSerializedField(board, "monetizationHooks", hooks);

            // 5. EventSystem (InputSystemUIInputModule for Unity 6 Input System)
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // 6. ScreenSpaceCamera uGUI HUD (renders identically in Game View, WebGL, and camera captures!)
            BuildHudCanvas(cam, board, hooks, theme);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MainScenePath);
            AssetDatabase.SaveAssets();

            return $"Built Domino Spark scene at {MainScenePath} (customSprites={theme.HasCustomSprites})";
        }

        private static void EnsureTmpEssentials()
        {
            if (!Directory.Exists("Assets/TextMesh Pro"))
            {
                TMP_PackageResourceImporter.ImportResources(true, false, false);
                AssetDatabase.Refresh();
            }
        }

        private static void EnsureUrpHdrAndVolumeProfile(out VolumeProfile profile)
        {
            var urpAsset = UniversalRenderPipeline.asset;
            if (urpAsset != null && !urpAsset.supportsHDR)
            {
                urpAsset.supportsHDR = true;
                EditorUtility.SetDirty(urpAsset);
            }

            profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }

            if (!profile.TryGet(out Bloom bloom))
            {
                bloom = profile.Add<Bloom>(false);
            }
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 0.85f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 1.05f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.65f;

            if (!profile.TryGet(out Vignette vignette))
            {
                vignette = profile.Add<Vignette>(false);
            }
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0.20f;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = 0.45f;

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
        }

        private static DominoVisualTheme EnsureVisualThemeAsset()
        {
            var theme = AssetDatabase.LoadAssetAtPath<DominoVisualTheme>(ThemeAssetPath);
            if (theme == null)
            {
                theme = ScriptableObject.CreateInstance<DominoVisualTheme>();
                AssetDatabase.CreateAsset(theme, ThemeAssetPath);
                AssetDatabase.SaveAssets();
            }
            return theme;
        }

        public static void BindAvailableSprites(DominoVisualTheme theme)
        {
            if (theme == null) return;
            AssetDatabase.Refresh();

            theme.tileBase       = LoadSprite("Assets/Sprites/tile_base.png");
            theme.tileLocked     = LoadSprite("Assets/Sprites/tile_locked.png");
            theme.nodeSource     = LoadSprite("Assets/Sprites/node_source.png");
            theme.nodeCrystalOff = LoadSprite("Assets/Sprites/node_crystal_off.png");
            theme.nodeCrystalOn  = LoadSprite("Assets/Sprites/node_crystal_on.png");
            theme.nodeOverdrive  = LoadSprite("Assets/Sprites/node_overdrive.png");
            theme.fxSparkStar    = LoadSprite("Assets/Sprites/fx_spark_star.png");
            theme.iconStar       = LoadSprite("Assets/Sprites/icon_star.png");

            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
        }

        private static void RefreshLiveThemeInOpenScene(DominoVisualTheme theme)
        {
            var board = Object.FindAnyObjectByType<DominoBoardController>();
            if (board != null) SetSerializedField(board, "visualTheme", theme);
            var hud = Object.FindAnyObjectByType<DominoHudController>();
            if (hud != null) SetSerializedField(hud, "visualTheme", theme);
            var fx = Object.FindAnyObjectByType<SparkFxManager>();
            if (fx != null) SetSerializedField(fx, "theme", theme);

            Scene active = SceneManager.GetActiveScene();
            if (active.IsValid())
            {
                EditorSceneManager.MarkSceneDirty(active);
                EditorSceneManager.SaveScene(active);
            }
        }

        private static Sprite LoadSprite(string path)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void BuildHudCanvas(Camera cam, DominoBoardController board, MonetizationHooks hooks, DominoVisualTheme theme)
        {
            Sprite uiRounded = CreateOrLoadUiRoundedSprite();
            Sprite uiStar = theme.iconStar != null ? theme.iconStar : CreateOrLoadUiStarSprite();

            var canvasGo = new GameObject("DominoHUDCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5f;
            canvas.sortingOrder = 100;

            var scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            var hud = canvasGo.AddComponent<DominoHudController>();

            // SafeArea container
            RectTransform safeRoot = CreateRect("SafeAreaRoot", canvasGo.transform);
            StretchFull(safeRoot);

            // ---------------- TOP BAR ----------------
            RectTransform topCard = CreatePanel("TopHudCard", safeRoot, uiRounded, DominoPalette.CardSurface);
            topCard.anchorMin = new Vector2(0.04f, 1f);
            topCard.anchorMax = new Vector2(0.96f, 1f);
            topCard.pivot = new Vector2(0.5f, 1f);
            topCard.anchoredPosition = new Vector2(0f, -24f);
            topCard.sizeDelta = new Vector2(0f, 246f);

            // Level Title & Subtitle (Top-Left)
            TextMeshProUGUI lvlTitle = CreateLabel("LevelTitleText", topCard, "NIVEAU 1", 44f, FontStyles.Bold, DominoPalette.CrispFrost, TextAlignmentOptions.TopLeft);
            lvlTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
            lvlTitle.rectTransform.anchorMax = new Vector2(0.62f, 1f);
            lvlTitle.rectTransform.pivot = new Vector2(0f, 1f);
            lvlTitle.rectTransform.anchoredPosition = new Vector2(34f, -26f);
            lvlTitle.rectTransform.sizeDelta = new Vector2(0f, 56f);

            TextMeshProUGUI lvlSub = CreateLabel("LevelSubtitleText", topCard, "PREMIER CONTACT", 24f, FontStyles.Bold, DominoPalette.ElectricCyan, TextAlignmentOptions.TopLeft);
            lvlSub.rectTransform.anchorMin = new Vector2(0f, 1f);
            lvlSub.rectTransform.anchorMax = new Vector2(0.62f, 1f);
            lvlSub.rectTransform.pivot = new Vector2(0f, 1f);
            lvlSub.rectTransform.anchoredPosition = new Vector2(34f, -84f);
            lvlSub.rectTransform.sizeDelta = new Vector2(0f, 36f);

            // Crystal Goal Pill (Bottom-Left of Top Card)
            RectTransform crystalPill = CreatePanel("CrystalGoalPill", topCard, uiRounded, DominoPalette.DeepChassis);
            crystalPill.anchorMin = new Vector2(0f, 0f);
            crystalPill.anchorMax = new Vector2(0f, 0f);
            crystalPill.pivot = new Vector2(0f, 0f);
            crystalPill.anchoredPosition = new Vector2(30f, 22f);
            crystalPill.sizeDelta = new Vector2(340f, 66f);

            TextMeshProUGUI crystalGoalTxt = CreateLabel("CrystalsGoalText", crystalPill, "CRISTAUX  0 / 1", 26f, FontStyles.Bold, DominoPalette.CrispFrost, TextAlignmentOptions.Center);
            StretchFull(crystalGoalTxt.rectTransform);

            // 3 HUD Stars (Bottom-Center of Top Card)
            var hudStars = new UnityEngine.UI.Image[3];
            for (int i = 0; i < 3; i++)
            {
                RectTransform starRt = CreateRect($"HudStar_{i + 1}", topCard);
                starRt.anchorMin = new Vector2(0.5f, 0f);
                starRt.anchorMax = new Vector2(0.5f, 0f);
                starRt.pivot = new Vector2(0.5f, 0f);
                starRt.anchoredPosition = new Vector2(54f + (i - 1) * 52f, 28f);
                starRt.sizeDelta = new Vector2(44f, 44f);
                var img = starRt.gameObject.AddComponent<UnityEngine.UI.Image>();
                img.sprite = uiStar;
                img.color = DominoPalette.StarGold;
                img.raycastTarget = false;
                hudStars[i] = img;
            }

            // Moves Remaining Pill (Top-Right of Top Card)
            RectTransform movesPill = CreatePanel("MovesPill", topCard, uiRounded, DominoPalette.DeepChassis);
            movesPill.anchorMin = new Vector2(1f, 0.5f);
            movesPill.anchorMax = new Vector2(1f, 0.5f);
            movesPill.pivot = new Vector2(1f, 0.5f);
            movesPill.anchoredPosition = new Vector2(-28f, 24f);
            movesPill.sizeDelta = new Vector2(204f, 128f);
            var movesPillImg = movesPill.GetComponent<UnityEngine.UI.Image>();

            TextMeshProUGUI movesCaption = CreateLabel("MovesCaption", movesPill, "COUPS", 22f, FontStyles.Bold, DominoPalette.MutedText, TextAlignmentOptions.Top);
            movesCaption.rectTransform.anchorMin = new Vector2(0f, 1f);
            movesCaption.rectTransform.anchorMax = new Vector2(1f, 1f);
            movesCaption.rectTransform.pivot = new Vector2(0.5f, 1f);
            movesCaption.rectTransform.anchoredPosition = new Vector2(0f, -14f);
            movesCaption.rectTransform.sizeDelta = new Vector2(0f, 32f);

            TextMeshProUGUI movesValue = CreateLabel("MovesValue", movesPill, "8", 64f, FontStyles.Bold, DominoPalette.SparkAmber, TextAlignmentOptions.Bottom);
            movesValue.rectTransform.anchorMin = new Vector2(0f, 0f);
            movesValue.rectTransform.anchorMax = new Vector2(1f, 0f);
            movesValue.rectTransform.pivot = new Vector2(0.5f, 0f);
            movesValue.rectTransform.anchoredPosition = new Vector2(0f, 10f);
            movesValue.rectTransform.sizeDelta = new Vector2(0f, 82f);

            // Audio Mute mini pill (below Moves Pill / Top-Right corner)
            UnityEngine.UI.Button muteBtn = CreateButton("MuteButton", topCard, uiRounded, DominoPalette.CardBorder, "SON ON", 20f, DominoPalette.MutedText, out TextMeshProUGUI muteLbl);
            RectTransform muteRt = muteBtn.GetComponent<RectTransform>();
            muteRt.anchorMin = new Vector2(1f, 0f);
            muteRt.anchorMax = new Vector2(1f, 0f);
            muteRt.pivot = new Vector2(1f, 0f);
            muteRt.anchoredPosition = new Vector2(-28f, 8f);
            muteRt.sizeDelta = new Vector2(210f, 36f);

            // ---------------- BOTTOM ACTION BAR ----------------
            RectTransform bottomBar = CreatePanel("BottomActionBar", safeRoot, uiRounded, DominoPalette.CardSurface);
            bottomBar.anchorMin = new Vector2(0.04f, 0f);
            bottomBar.anchorMax = new Vector2(0.96f, 0f);
            bottomBar.pivot = new Vector2(0.5f, 0f);
            bottomBar.anchoredPosition = new Vector2(0f, 26f);
            bottomBar.sizeDelta = new Vector2(0f, 176f);

            UnityEngine.UI.Button hintBtn = CreateButton("HintButton", bottomBar, uiRounded, DominoPalette.DeepChassis, "INDICE", 25f, DominoPalette.ElectricCyan, out _);
            PositionBottomButton(hintBtn.GetComponent<RectTransform>(), 0.03f, 0.27f);

            UnityEngine.UI.Button sparkBtn = CreateButton("SparkButton", bottomBar, uiRounded, DominoPalette.SparkAmber, "SPARK !", 34f, DominoPalette.SlateNight, out _);
            PositionBottomButton(sparkBtn.GetComponent<RectTransform>(), 0.29f, 0.63f);

            UnityEngine.UI.Button orgBtn = CreateButton("OrganizeButton", bottomBar, uiRounded, DominoPalette.DeepChassis, "ALIGNER", 25f, DominoPalette.OverdriveMagenta, out _);
            PositionBottomButton(orgBtn.GetComponent<RectTransform>(), 0.65f, 0.85f);

            UnityEngine.UI.Button replaySmallBtn = CreateButton("RestartSmallButton", bottomBar, uiRounded, DominoPalette.CardBorder, "RESET", 22f, DominoPalette.CrispFrost, out _);
            PositionBottomButton(replaySmallBtn.GetComponent<RectTransform>(), 0.87f, 0.97f);

            // ---------------- WIN MODAL ----------------
            RectTransform winOverlay = CreatePanel("WinModalOverlay", safeRoot, uiRounded, new Color(0.04f, 0.06f, 0.13f, 0.86f));
            StretchFull(winOverlay);
            winOverlay.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;

            RectTransform winCard = CreatePanel("WinCard", winOverlay, uiRounded, DominoPalette.CardSurface);
            winCard.anchorMin = new Vector2(0.08f, 0.26f);
            winCard.anchorMax = new Vector2(0.92f, 0.74f);
            winCard.offsetMin = Vector2.zero;
            winCard.offsetMax = Vector2.zero;

            TextMeshProUGUI winHeader = CreateLabel("WinHeader", winCard, "CIRCUIT PARFAIT !", 50f, FontStyles.Bold, DominoPalette.ElectricCyan, TextAlignmentOptions.Center);
            winHeader.rectTransform.anchorMin = new Vector2(0.05f, 0.78f);
            winHeader.rectTransform.anchorMax = new Vector2(0.95f, 0.94f);
            winHeader.rectTransform.offsetMin = Vector2.zero;
            winHeader.rectTransform.offsetMax = Vector2.zero;

            var winStars = new UnityEngine.UI.Image[3];
            for (int i = 0; i < 3; i++)
            {
                RectTransform wsRt = CreateRect($"WinStar_{i + 1}", winCard);
                wsRt.anchorMin = new Vector2(0.5f, 0.58f);
                wsRt.anchorMax = new Vector2(0.5f, 0.58f);
                wsRt.anchoredPosition = new Vector2((i - 1) * 145f, 0f);
                wsRt.sizeDelta = new Vector2(118f, 118f);
                var img = wsRt.gameObject.AddComponent<UnityEngine.UI.Image>();
                img.sprite = uiStar;
                img.color = DominoPalette.StarGold;
                img.raycastTarget = false;
                winStars[i] = img;
            }

            TextMeshProUGUI winScore = CreateLabel("WinScoreText", winCard, "+500 PTS", 56f, FontStyles.Bold, DominoPalette.CrispFrost, TextAlignmentOptions.Center);
            winScore.rectTransform.anchorMin = new Vector2(0.08f, 0.36f);
            winScore.rectTransform.anchorMax = new Vector2(0.92f, 0.48f);
            winScore.rectTransform.offsetMin = Vector2.zero;
            winScore.rectTransform.offsetMax = Vector2.zero;

            TextMeshProUGUI winTotal = CreateLabel("WinTotalScoreText", winCard, "TOTAL : 500 PTS", 26f, FontStyles.Bold, DominoPalette.MutedText, TextAlignmentOptions.Center);
            winTotal.rectTransform.anchorMin = new Vector2(0.08f, 0.28f);
            winTotal.rectTransform.anchorMax = new Vector2(0.92f, 0.36f);
            winTotal.rectTransform.offsetMin = Vector2.zero;
            winTotal.rectTransform.offsetMax = Vector2.zero;

            UnityEngine.UI.Button nextBtn = CreateButton("NextLevelButton", winCard, uiRounded, DominoPalette.ElectricCyan, "NIVEAU SUIVANT", 34f, DominoPalette.SlateNight, out _);
            RectTransform nextRt = nextBtn.GetComponent<RectTransform>();
            nextRt.anchorMin = new Vector2(0.08f, 0.07f);
            nextRt.anchorMax = new Vector2(0.68f, 0.23f);
            nextRt.offsetMin = Vector2.zero;
            nextRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Button winReplayBtn = CreateButton("WinReplayButton", winCard, uiRounded, DominoPalette.DeepChassis, "REJOUER", 26f, DominoPalette.CrispFrost, out _);
            RectTransform wrRt = winReplayBtn.GetComponent<RectTransform>();
            wrRt.anchorMin = new Vector2(0.71f, 0.07f);
            wrRt.anchorMax = new Vector2(0.92f, 0.23f);
            wrRt.offsetMin = Vector2.zero;
            wrRt.offsetMax = Vector2.zero;

            winOverlay.gameObject.SetActive(false);

            // ---------------- OUT OF MOVES MODAL ----------------
            RectTransform loseOverlay = CreatePanel("LoseModalOverlay", safeRoot, uiRounded, new Color(0.04f, 0.05f, 0.12f, 0.88f));
            StretchFull(loseOverlay);
            loseOverlay.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;

            RectTransform loseCard = CreatePanel("LoseCard", loseOverlay, uiRounded, DominoPalette.CardSurface);
            loseCard.anchorMin = new Vector2(0.08f, 0.30f);
            loseCard.anchorMax = new Vector2(0.92f, 0.70f);
            loseCard.offsetMin = Vector2.zero;
            loseCard.offsetMax = Vector2.zero;

            TextMeshProUGUI loseHeader = CreateLabel("LoseHeader", loseCard, "COURT-CIRCUIT", 50f, FontStyles.Bold, DominoPalette.OverdriveMagenta, TextAlignmentOptions.Center);
            loseHeader.rectTransform.anchorMin = new Vector2(0.06f, 0.72f);
            loseHeader.rectTransform.anchorMax = new Vector2(0.94f, 0.90f);
            loseHeader.rectTransform.offsetMin = Vector2.zero;
            loseHeader.rectTransform.offsetMax = Vector2.zero;

            TextMeshProUGUI loseSub = CreateLabel("LoseSubtitle", loseCard, "Plus de coups disponibles.\nRéessaie ou ajoute +3 coups !", 28f, FontStyles.Normal, DominoPalette.CrispFrost, TextAlignmentOptions.Center);
            loseSub.rectTransform.anchorMin = new Vector2(0.08f, 0.42f);
            loseSub.rectTransform.anchorMax = new Vector2(0.92f, 0.68f);
            loseSub.rectTransform.offsetMin = Vector2.zero;
            loseSub.rectTransform.offsetMax = Vector2.zero;

            UnityEngine.UI.Button retryBtn = CreateButton("RetryButton", loseCard, uiRounded, DominoPalette.SparkAmber, "RECOMMENCER", 32f, DominoPalette.SlateNight, out _);
            RectTransform retryRt = retryBtn.GetComponent<RectTransform>();
            retryRt.anchorMin = new Vector2(0.08f, 0.10f);
            retryRt.anchorMax = new Vector2(0.54f, 0.30f);
            retryRt.offsetMin = Vector2.zero;
            retryRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Button extraBtn = CreateButton("ExtraMovesButton", loseCard, uiRounded, DominoPalette.DeepChassis, "+3 COUPS", 30f, DominoPalette.ElectricCyan, out _);
            RectTransform extraRt = extraBtn.GetComponent<RectTransform>();
            extraRt.anchorMin = new Vector2(0.57f, 0.10f);
            extraRt.anchorMax = new Vector2(0.92f, 0.30f);
            extraRt.offsetMin = Vector2.zero;
            extraRt.offsetMax = Vector2.zero;

            loseOverlay.gameObject.SetActive(false);

            // Wire serialized fields on DominoHudController
            SetSerializedField(hud, "board", board);
            SetSerializedField(hud, "monetizationHooks", hooks);
            SetSerializedField(hud, "visualTheme", theme);
            SetSerializedField(hud, "safeAreaRoot", safeRoot);
            SetSerializedField(hud, "levelTitleText", lvlTitle);
            SetSerializedField(hud, "levelSubtitleText", lvlSub);
            SetSerializedField(hud, "crystalsGoalText", crystalGoalTxt);
            SetSerializedField(hud, "movesCountText", movesValue);
            SetSerializedField(hud, "movesPillImage", movesPillImg);
            SetSerializedField(hud, "hudStarImages", hudStars);
            SetSerializedField(hud, "muteButton", muteBtn);
            SetSerializedField(hud, "muteButtonLabel", muteLbl);
            SetSerializedField(hud, "hintButton", hintBtn);
            SetSerializedField(hud, "sparkButton", sparkBtn);
            SetSerializedField(hud, "organizeButton", orgBtn);
            SetSerializedField(hud, "restartSmallButton", replaySmallBtn);
            SetSerializedField(hud, "winModalRoot", winOverlay.gameObject);
            SetSerializedField(hud, "winCardRect", winCard);
            SetSerializedField(hud, "winStarImages", winStars);
            SetSerializedField(hud, "winScoreText", winScore);
            SetSerializedField(hud, "winTotalScoreText", winTotal);
            SetSerializedField(hud, "nextLevelButton", nextBtn);
            SetSerializedField(hud, "winReplayButton", winReplayBtn);
            SetSerializedField(hud, "loseModalRoot", loseOverlay.gameObject);
            SetSerializedField(hud, "loseCardRect", loseCard);
            SetSerializedField(hud, "retryButton", retryBtn);
            SetSerializedField(hud, "extraMovesButton", extraBtn);
        }

        private static Sprite CreateOrLoadUiRoundedSprite()
        {
            const string path = "Assets/Sprites/ui_rounded_rect.png";
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null) return existing;

            Sprite runtime = ProceduralSprites.RoundedRect(128, 28, 100f);
            byte[] png = runtime.texture.EncodeToPNG();
            File.WriteAllBytes(path, png);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spriteBorder = new Vector4(28f, 28f, 28f, 28f);
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite CreateOrLoadUiStarSprite()
        {
            const string path = "Assets/Sprites/ui_star_fallback.png";
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null) return existing;

            Sprite runtime = ProceduralSprites.Star5(128, 100f);
            byte[] png = runtime.texture.EncodeToPNG();
            File.WriteAllBytes(path, png);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void PositionBottomButton(RectTransform rt, float xMin, float xMax)
        {
            rt.anchorMin = new Vector2(xMin, 0.14f);
            rt.anchorMax = new Vector2(xMax, 0.86f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static RectTransform CreatePanel(string name, Transform parent, Sprite roundedSprite, Color color)
        {
            RectTransform rt = CreateRect(name, parent);
            var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            img.sprite = roundedSprite;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        private static TextMeshProUGUI CreateLabel(
            string name,
            Transform parent,
            string text,
            float fontSize,
            FontStyles style,
            Color color,
            TextAlignmentOptions align)
        {
            RectTransform rt = CreateRect(name, parent);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            tmp.enableAutoSizing = false;
            return tmp;
        }

        private static UnityEngine.UI.Button CreateButton(
            string name,
            Transform parent,
            Sprite roundedSprite,
            Color bgColor,
            string labelText,
            float fontSize,
            Color textColor,
            out TextMeshProUGUI labelOut)
        {
            RectTransform rt = CreatePanel(name, parent, roundedSprite, bgColor);
            var img = rt.GetComponent<UnityEngine.UI.Image>();
            img.raycastTarget = true;

            var btn = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.92f, 0.96f, 1f, 1f);
            colors.pressedColor = new Color(0.76f, 0.82f, 0.92f, 1f);
            colors.disabledColor = new Color(1f, 1f, 1f, 0.42f);
            colors.fadeDuration = 0.08f;
            btn.colors = colors;

            labelOut = CreateLabel("Label", rt, labelText, fontSize, FontStyles.Bold, textColor, TextAlignmentOptions.Center);
            StretchFull(labelOut.rectTransform);
            return btn;
        }

        private static void SetSerializedField(object target, string fieldName, object value)
        {
            if (target == null) return;
            FieldInfo fi = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (fi != null)
            {
                fi.SetValue(target, value);
                if (target is Object uo)
                {
                    EditorUtility.SetDirty(uo);
                }
            }
        }
    }
}
