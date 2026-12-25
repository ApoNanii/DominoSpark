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
    /// Builds and wires the complete Domino Spark v2.0 Studio scene:
    /// Camera + URP HDR Bloom/Vignette Volume, Living Horology Backdrop, Tutorial Hand,
    /// AudioManager, MonetizationHooks, Pooled SparkFxManager, DominoBoardController,
    /// and complete ScreenSpaceCamera Shell + HUD (Title, Level Select, HUD, Pause/Settings, Win, Lose, Transition Fade).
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
            SpriteImportPipeline.ProcessRawNanoBananaSprites();
            DominoVisualTheme theme = EnsureVisualThemeAsset();
            BindAvailableSprites(theme);

            Scene scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Object.DestroyImmediate(root);
            }

            // 1. Main Camera (Portrait 9:16 orthographic 2D + URP Post-Processing)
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

            // 2. URP 2D Global Light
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

            // 4. Atmospheric Horology Backdrop
            var backdropGo = new GameObject("DominoBackdrop");
            var backdrop = backdropGo.AddComponent<DominoBackdropController>();
            SetSerializedField(backdrop, "theme", theme);

            // 5. Studio Managers
            var managersGo = new GameObject("DominoManagers");
            managersGo.AddComponent<AudioManager>();
            var hooks = managersGo.AddComponent<MonetizationHooks>();
            var fx = managersGo.AddComponent<SparkFxManager>();
            SetSerializedField(fx, "theme", theme);

            var tutGo = new GameObject("TutorialHand");
            var tutHand = tutGo.AddComponent<TutorialHandView>();

            var boardGo = new GameObject("DominoBoard");
            var board = boardGo.AddComponent<DominoBoardController>();
            SetSerializedField(board, "visualTheme", theme);
            SetSerializedField(board, "monetizationHooks", hooks);
            SetSerializedField(board, "backdrop", backdrop);
            SetSerializedField(board, "tutorialHand", tutHand);

            // 6. EventSystem (InputSystemUIInputModule)
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // 7. Complete Studio ScreenSpaceCamera Shell & HUD
            BuildHudCanvas(cam, board, hooks, theme);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MainScenePath);
            AssetDatabase.SaveAssets();

            return $"Built Domino Spark v2.0 Studio scene at {MainScenePath} (customSprites={theme.HasCustomSprites}, bridge={theme.nodeBridge != null}, portal={theme.nodePortal != null}, socket={theme.tileCrystalSocket != null})";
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
            bloom.threshold.value = 0.86f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 1.05f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.65f;

            if (!profile.TryGet(out Vignette vignette))
            {
                vignette = profile.Add<Vignette>(false);
            }
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0.22f;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = 0.48f;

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

            theme.tileBase          = LoadSprite("Assets/Sprites/tile_base.png");
            theme.tileLocked        = LoadSprite("Assets/Sprites/tile_locked.png");
            theme.tileCrystalSocket = LoadSprite("Assets/Sprites/tile_crystal_socket.png");
            theme.nodeSource        = LoadSprite("Assets/Sprites/node_source.png");
            theme.nodeCrystalOff    = LoadSprite("Assets/Sprites/node_crystal_off.png");
            theme.nodeCrystalOn     = LoadSprite("Assets/Sprites/node_crystal_on.png");
            theme.nodeOverdrive     = LoadSprite("Assets/Sprites/node_overdrive.png");
            theme.nodeBridge        = LoadSprite("Assets/Sprites/node_bridge.png");
            theme.nodePortal        = LoadSprite("Assets/Sprites/node_portal.png");
            theme.fxSparkStar       = LoadSprite("Assets/Sprites/fx_spark_star.png");
            theme.iconStar          = LoadSprite("Assets/Sprites/icon_star.png");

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
            var backdrop = Object.FindAnyObjectByType<DominoBackdropController>();
            if (backdrop != null) SetSerializedField(backdrop, "theme", theme);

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

            RectTransform safeRoot = CreateRect("SafeAreaRoot", canvasGo.transform);
            StretchFull(safeRoot);

            // ==================== 1. GAMEPLAY HUD ROOT ====================
            RectTransform gameplayRoot = CreateRect("GameplayHudRoot", safeRoot);
            StretchFull(gameplayRoot);

            // TOP CARD
            RectTransform topBorder = CreatePanel("TopHudBorder", gameplayRoot, uiRounded, DominoPalette.CardBorder);
            topBorder.anchorMin = new Vector2(0.036f, 1f);
            topBorder.anchorMax = new Vector2(0.964f, 1f);
            topBorder.pivot = new Vector2(0.5f, 1f);
            topBorder.anchoredPosition = new Vector2(0f, -20f);
            topBorder.sizeDelta = new Vector2(0f, 266f);

            RectTransform topCard = CreatePanel("TopHudCard", topBorder, uiRounded, DominoPalette.CardSurface);
            topCard.anchorMin = Vector2.zero;
            topCard.anchorMax = Vector2.one;
            topCard.offsetMin = new Vector2(3f, 3f);
            topCard.offsetMax = new Vector2(-3f, -3f);

            // Chapter Tag (Top-Left micro label)
            TextMeshProUGUI chapterTag = CreateLabel("ChapterTagText", topCard, "CHAPITRE I · HORLOGERIE", 19f, FontStyles.Bold, DominoPalette.ElectricCyan, TextAlignmentOptions.TopLeft);
            chapterTag.rectTransform.anchorMin = new Vector2(0f, 1f);
            chapterTag.rectTransform.anchorMax = new Vector2(0.68f, 1f);
            chapterTag.rectTransform.pivot = new Vector2(0f, 1f);
            chapterTag.rectTransform.anchoredPosition = new Vector2(30f, -18f);
            chapterTag.rectTransform.sizeDelta = new Vector2(0f, 28f);

            // Level Title & Subtitle
            TextMeshProUGUI lvlTitle = CreateLabel("LevelTitleText", topCard, "NIVEAU 1", 42f, FontStyles.Bold, DominoPalette.CrispFrost, TextAlignmentOptions.TopLeft);
            lvlTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
            lvlTitle.rectTransform.anchorMax = new Vector2(0.58f, 1f);
            lvlTitle.rectTransform.pivot = new Vector2(0f, 1f);
            lvlTitle.rectTransform.anchoredPosition = new Vector2(30f, -48f);
            lvlTitle.rectTransform.sizeDelta = new Vector2(0f, 52f);

            TextMeshProUGUI lvlSub = CreateLabel("LevelSubtitleText", topCard, "PREMIER CONTACT", 22f, FontStyles.Bold, DominoPalette.MutedText, TextAlignmentOptions.TopLeft);
            lvlSub.rectTransform.anchorMin = new Vector2(0f, 1f);
            lvlSub.rectTransform.anchorMax = new Vector2(0.58f, 1f);
            lvlSub.rectTransform.pivot = new Vector2(0f, 1f);
            lvlSub.rectTransform.anchoredPosition = new Vector2(30f, -98f);
            lvlSub.rectTransform.sizeDelta = new Vector2(0f, 32f);

            // Animated Crystal Progress Bar Pill (Bottom-Left of Top Card)
            RectTransform crystalBg = CreatePanel("CrystalGoalPill", topCard, uiRounded, DominoPalette.DeepChassis);
            crystalBg.anchorMin = new Vector2(0f, 0f);
            crystalBg.anchorMax = new Vector2(0f, 0f);
            crystalBg.pivot = new Vector2(0f, 0f);
            crystalBg.anchoredPosition = new Vector2(26f, 22f);
            crystalBg.sizeDelta = new Vector2(348f, 64f);

            RectTransform fillRt = CreateRect("CrystalFillBar", crystalBg);
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(4f, 4f);
            fillRt.offsetMax = new Vector2(-4f, -4f);
            var crystalFillImg = fillRt.gameObject.AddComponent<UnityEngine.UI.Image>();
            crystalFillImg.sprite = uiRounded;
            crystalFillImg.type = UnityEngine.UI.Image.Type.Filled;
            crystalFillImg.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            crystalFillImg.fillOrigin = 0;
            crystalFillImg.fillAmount = 0f;
            crystalFillImg.color = DominoPalette.ElectricCyan;
            crystalFillImg.raycastTarget = false;

            TextMeshProUGUI crystalGoalTxt = CreateLabel("CrystalsGoalText", crystalBg, "CRISTAUX  0 / 1", 24f, FontStyles.Bold, DominoPalette.CrispFrost, TextAlignmentOptions.Center);
            StretchFull(crystalGoalTxt.rectTransform);

            // 3 HUD Stars (Bottom-Center)
            var hudStars = new UnityEngine.UI.Image[3];
            for (int i = 0; i < 3; i++)
            {
                RectTransform starRt = CreateRect($"HudStar_{i + 1}", topCard);
                starRt.anchorMin = new Vector2(0.5f, 0f);
                starRt.anchorMax = new Vector2(0.5f, 0f);
                starRt.pivot = new Vector2(0.5f, 0f);
                starRt.anchoredPosition = new Vector2(44f + (i - 1) * 48f, 32f);
                starRt.sizeDelta = new Vector2(42f, 42f);
                var img = starRt.gameObject.AddComponent<UnityEngine.UI.Image>();
                img.sprite = uiStar;
                img.color = DominoPalette.StarGold;
                img.raycastTarget = false;
                hudStars[i] = img;
            }

            // Streak Flame Badge (above HUD stars when streak >= 2)
            RectTransform streakPill = CreatePanel("StreakBadge", topCard, uiRounded, DominoPalette.StreakFlame);
            streakPill.anchorMin = new Vector2(0.5f, 1f);
            streakPill.anchorMax = new Vector2(0.5f, 1f);
            streakPill.pivot = new Vector2(0.5f, 1f);
            streakPill.anchoredPosition = new Vector2(46f, -92f);
            streakPill.sizeDelta = new Vector2(188f, 36f);
            TextMeshProUGUI streakTxt = CreateLabel("StreakText", streakPill, "SÉRIE 2 · ×1.25", 18f, FontStyles.Bold, DominoPalette.SlateNight, TextAlignmentOptions.Center);
            StretchFull(streakTxt.rectTransform);
            streakPill.gameObject.SetActive(false);

            // Moves Remaining Pill (Top-Right)
            RectTransform movesPill = CreatePanel("MovesPill", topCard, uiRounded, DominoPalette.DeepChassis);
            movesPill.anchorMin = new Vector2(1f, 1f);
            movesPill.anchorMax = new Vector2(1f, 1f);
            movesPill.pivot = new Vector2(1f, 1f);
            movesPill.anchoredPosition = new Vector2(-24f, -18f);
            movesPill.sizeDelta = new Vector2(216f, 134f);
            var movesPillImg = movesPill.GetComponent<UnityEngine.UI.Image>();

            TextMeshProUGUI movesCaption = CreateLabel("MovesCaption", movesPill, "COUPS", 20f, FontStyles.Bold, DominoPalette.MutedText, TextAlignmentOptions.Top);
            movesCaption.rectTransform.anchorMin = new Vector2(0f, 1f);
            movesCaption.rectTransform.anchorMax = new Vector2(1f, 1f);
            movesCaption.rectTransform.pivot = new Vector2(0.5f, 1f);
            movesCaption.rectTransform.anchoredPosition = new Vector2(0f, -12f);
            movesCaption.rectTransform.sizeDelta = new Vector2(0f, 28f);

            TextMeshProUGUI movesValue = CreateLabel("MovesValue", movesPill, "8", 66f, FontStyles.Bold, DominoPalette.SparkAmber, TextAlignmentOptions.Bottom);
            movesValue.rectTransform.anchorMin = new Vector2(0f, 0f);
            movesValue.rectTransform.anchorMax = new Vector2(1f, 0f);
            movesValue.rectTransform.pivot = new Vector2(0.5f, 0f);
            movesValue.rectTransform.anchoredPosition = new Vector2(0f, 10f);
            movesValue.rectTransform.sizeDelta = new Vector2(0f, 84f);

            // Mini Buttons below Moves Pill: NIVEAUX + MENU (Pause/Settings)
            UnityEngine.UI.Button hudLevelsBtn = CreateButton("HudLevelsButton", topCard, uiRounded, DominoPalette.CardElevated, "NIVEAUX", 18f, DominoPalette.CrispFrost, out _);
            RectTransform hlRt = hudLevelsBtn.GetComponent<RectTransform>();
            hlRt.anchorMin = new Vector2(1f, 0f);
            hlRt.anchorMax = new Vector2(1f, 0f);
            hlRt.pivot = new Vector2(1f, 0f);
            hlRt.anchoredPosition = new Vector2(-136f, 22f);
            hlRt.sizeDelta = new Vector2(104f, 64f);

            UnityEngine.UI.Button pauseBtn = CreateButton("PauseButton", topCard, uiRounded, DominoPalette.CardBorder, "OPTIONS", 18f, DominoPalette.CrispFrost, out _);
            RectTransform pRt = pauseBtn.GetComponent<RectTransform>();
            pRt.anchorMin = new Vector2(1f, 0f);
            pRt.anchorMax = new Vector2(1f, 0f);
            pRt.pivot = new Vector2(1f, 0f);
            pRt.anchoredPosition = new Vector2(-24f, 22f);
            pRt.sizeDelta = new Vector2(104f, 64f);

            // MECHANIC INTRO TOAST BANNER
            RectTransform toastRect = CreatePanel("MechanicToast", gameplayRoot, uiRounded, DominoPalette.CardElevated);
            toastRect.anchorMin = new Vector2(0.06f, 1f);
            toastRect.anchorMax = new Vector2(0.94f, 1f);
            toastRect.pivot = new Vector2(0.5f, 1f);
            toastRect.anchoredPosition = new Vector2(0f, -296f);
            toastRect.sizeDelta = new Vector2(0f, 64f);
            TextMeshProUGUI toastTxt = CreateLabel("MechanicToastText", toastRect, "PONT CROISÉ · LES FAISCEAUX SE CROISENT SANS CONTACT", 22f, FontStyles.Bold, DominoPalette.ElectricCyan, TextAlignmentOptions.Center);
            StretchFull(toastTxt.rectTransform);
            toastRect.gameObject.SetActive(false);

            // BOTTOM ACTION BAR (5 clean buttons: ANNULER, INDICE, SPARK !, ALIGNER, RESET)
            RectTransform bottomBorder = CreatePanel("BottomBarBorder", gameplayRoot, uiRounded, DominoPalette.CardBorder);
            bottomBorder.anchorMin = new Vector2(0.036f, 0f);
            bottomBorder.anchorMax = new Vector2(0.964f, 0f);
            bottomBorder.pivot = new Vector2(0.5f, 0f);
            bottomBorder.anchoredPosition = new Vector2(0f, 22f);
            bottomBorder.sizeDelta = new Vector2(0f, 174f);

            RectTransform bottomBar = CreatePanel("BottomActionBar", bottomBorder, uiRounded, DominoPalette.CardSurface);
            bottomBar.anchorMin = Vector2.zero;
            bottomBar.anchorMax = Vector2.one;
            bottomBar.offsetMin = new Vector2(3f, 3f);
            bottomBar.offsetMax = new Vector2(-3f, -3f);

            UnityEngine.UI.Button undoBtn = CreateButton("UndoButton", bottomBar, uiRounded, DominoPalette.DeepChassis, "ANNULER", 20f, DominoPalette.CrispFrost, out _);
            PositionBottomButton(undoBtn.GetComponent<RectTransform>(), 0.02f, 0.19f);

            UnityEngine.UI.Button hintBtn = CreateButton("HintButton", bottomBar, uiRounded, DominoPalette.DeepChassis, "INDICE", 21f, DominoPalette.ElectricCyan, out _);
            PositionBottomButton(hintBtn.GetComponent<RectTransform>(), 0.205f, 0.365f);

            UnityEngine.UI.Button sparkBtn = CreateButton("SparkButton", bottomBar, uiRounded, DominoPalette.SparkAmber, "SPARK !", 32f, DominoPalette.SlateNight, out _);
            PositionBottomButton(sparkBtn.GetComponent<RectTransform>(), 0.38f, 0.65f);

            UnityEngine.UI.Button orgBtn = CreateButton("OrganizeButton", bottomBar, uiRounded, DominoPalette.DeepChassis, "ALIGNER", 21f, DominoPalette.OverdriveMagenta, out _);
            PositionBottomButton(orgBtn.GetComponent<RectTransform>(), 0.665f, 0.825f);

            UnityEngine.UI.Button replaySmallBtn = CreateButton("RestartSmallButton", bottomBar, uiRounded, DominoPalette.CardBorder, "RESET", 20f, DominoPalette.CrispFrost, out _);
            PositionBottomButton(replaySmallBtn.GetComponent<RectTransform>(), 0.84f, 0.98f);

            // ==================== 2. TITLE SCREEN OVERLAY (LIVE BACKDROP) ====================
            RectTransform titleOverlay = CreatePanel("TitleOverlay", safeRoot, uiRounded, new Color(0.05f, 0.08f, 0.16f, 0.78f));
            StretchFull(titleOverlay);
            titleOverlay.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;

            // Hero Header Card at ~66% height
            RectTransform titleBadge = CreatePanel("TitleTagPill", titleOverlay, uiRounded, DominoPalette.CardElevated);
            titleBadge.anchorMin = new Vector2(0.20f, 0.755f);
            titleBadge.anchorMax = new Vector2(0.80f, 0.80f);
            titleBadge.offsetMin = Vector2.zero;
            titleBadge.offsetMax = Vector2.zero;
            TextMeshProUGUI badgeTxt = CreateLabel("TitleTagText", titleBadge, "HORLOGERIE ÉLECTRIQUE · 20 NIVEAUX", 22f, FontStyles.Bold, DominoPalette.SparkAmber, TextAlignmentOptions.Center);
            StretchFull(badgeTxt.rectTransform);

            TextMeshProUGUI heroTitleShadow = CreateLabel("HeroTitleShadow", titleOverlay, "DOMINO\nSPARK", 116f, FontStyles.Bold, DominoPalette.SlateNight, TextAlignmentOptions.Center);
            heroTitleShadow.rectTransform.anchorMin = new Vector2(0.05f, 0.56f);
            heroTitleShadow.rectTransform.anchorMax = new Vector2(0.95f, 0.75f);
            heroTitleShadow.rectTransform.offsetMin = new Vector2(6f, -8f);
            heroTitleShadow.rectTransform.offsetMax = new Vector2(6f, -8f);

            TextMeshProUGUI heroTitle = CreateLabel("HeroTitle", titleOverlay, "DOMINO\n<color=#3BE8FF>SPARK</color>", 116f, FontStyles.Bold, DominoPalette.CrispFrost, TextAlignmentOptions.Center);
            heroTitle.rectTransform.anchorMin = new Vector2(0.05f, 0.56f);
            heroTitle.rectTransform.anchorMax = new Vector2(0.95f, 0.75f);
            heroTitle.rectTransform.offsetMin = Vector2.zero;
            heroTitle.rectTransform.offsetMax = Vector2.zero;

            // Stats Pill
            RectTransform statsPill = CreatePanel("TitleStatsPill", titleOverlay, uiRounded, DominoPalette.CardSurface);
            statsPill.anchorMin = new Vector2(0.16f, 0.485f);
            statsPill.anchorMax = new Vector2(0.84f, 0.54f);
            statsPill.offsetMin = Vector2.zero;
            statsPill.offsetMax = Vector2.zero;
            TextMeshProUGUI titleStatsTxt = CreateLabel("TitleStatsText", statsPill, "ÉTOILES  0 / 60   ·   SÉRIE MAX 0", 25f, FontStyles.Bold, DominoPalette.StarGold, TextAlignmentOptions.Center);
            StretchFull(titleStatsTxt.rectTransform);

            // Primary Play CTA at ~30% height
            UnityEngine.UI.Button titlePlayBtn = CreateButton("TitlePlayButton", titleOverlay, uiRounded, DominoPalette.ElectricCyan, "JOUER · NIVEAU 1", 42f, DominoPalette.SlateNight, out TextMeshProUGUI titlePlayLbl);
            RectTransform tpRt = titlePlayBtn.GetComponent<RectTransform>();
            tpRt.anchorMin = new Vector2(0.12f, 0.25f);
            tpRt.anchorMax = new Vector2(0.88f, 0.345f);
            tpRt.offsetMin = Vector2.zero;
            tpRt.offsetMax = Vector2.zero;

            // Secondary Row: NIVEAUX + PARAMETRES
            UnityEngine.UI.Button titleLevelsBtn = CreateButton("TitleLevelsButton", titleOverlay, uiRounded, DominoPalette.CardElevated, "NIVEAUX", 30f, DominoPalette.CrispFrost, out _);
            RectTransform tlRt = titleLevelsBtn.GetComponent<RectTransform>();
            tlRt.anchorMin = new Vector2(0.12f, 0.155f);
            tlRt.anchorMax = new Vector2(0.485f, 0.23f);
            tlRt.offsetMin = Vector2.zero;
            tlRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Button titleSettingsBtn = CreateButton("TitleSettingsButton", titleOverlay, uiRounded, DominoPalette.CardElevated, "PARAMÈTRES", 28f, DominoPalette.MutedText, out _);
            RectTransform tsRt = titleSettingsBtn.GetComponent<RectTransform>();
            tsRt.anchorMin = new Vector2(0.515f, 0.155f);
            tsRt.anchorMax = new Vector2(0.88f, 0.23f);
            tsRt.offsetMin = Vector2.zero;
            tsRt.offsetMax = Vector2.zero;

            // Subtle pulsing prompt line at bottom
            TextMeshProUGUI titlePrompt = CreateLabel("TitlePromptText", titleOverlay, "UN DOIGT POUR PIVOTER · FERME LE CIRCUIT", 22f, FontStyles.Bold, DominoPalette.CrispFrost, TextAlignmentOptions.Center);
            titlePrompt.rectTransform.anchorMin = new Vector2(0.08f, 0.07f);
            titlePrompt.rectTransform.anchorMax = new Vector2(0.92f, 0.12f);
            titlePrompt.rectTransform.offsetMin = Vector2.zero;
            titlePrompt.rectTransform.offsetMax = Vector2.zero;

            // ==================== 3. LEVEL SELECT OVERLAY (20 LEVELS + INFINITE) ====================
            RectTransform lvlSelOverlay = CreatePanel("LevelSelectOverlay", safeRoot, uiRounded, DominoPalette.ScrimDark);
            StretchFull(lvlSelOverlay);
            lvlSelOverlay.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;

            RectTransform lvlSelCard = CreatePanel("LevelSelectCard", lvlSelOverlay, uiRounded, DominoPalette.CardSurface);
            lvlSelCard.anchorMin = new Vector2(0.05f, 0.10f);
            lvlSelCard.anchorMax = new Vector2(0.95f, 0.90f);
            lvlSelCard.offsetMin = Vector2.zero;
            lvlSelCard.offsetMax = Vector2.zero;

            TextMeshProUGUI lsHeader = CreateLabel("LevelSelectHeader", lvlSelCard, "NIVEAUX", 46f, FontStyles.Bold, DominoPalette.CrispFrost, TextAlignmentOptions.Left);
            lsHeader.rectTransform.anchorMin = new Vector2(0.05f, 0.90f);
            lsHeader.rectTransform.anchorMax = new Vector2(0.45f, 0.97f);
            lsHeader.rectTransform.offsetMin = Vector2.zero;
            lsHeader.rectTransform.offsetMax = Vector2.zero;

            TextMeshProUGUI lsStarsTxt = CreateLabel("LevelSelectStars", lvlSelCard, "ÉTOILES  0 / 60", 26f, FontStyles.Bold, DominoPalette.StarGold, TextAlignmentOptions.Center);
            lsStarsTxt.rectTransform.anchorMin = new Vector2(0.40f, 0.90f);
            lsStarsTxt.rectTransform.anchorMax = new Vector2(0.72f, 0.97f);
            lsStarsTxt.rectTransform.offsetMin = Vector2.zero;
            lsStarsTxt.rectTransform.offsetMax = Vector2.zero;

            UnityEngine.UI.Button lsCloseBtn = CreateButton("LevelSelectCloseButton", lvlSelCard, uiRounded, DominoPalette.CardBorder, "FERMER", 24f, DominoPalette.CrispFrost, out _);
            RectTransform lscRt = lsCloseBtn.GetComponent<RectTransform>();
            lscRt.anchorMin = new Vector2(0.74f, 0.905f);
            lscRt.anchorMax = new Vector2(0.95f, 0.965f);
            lscRt.offsetMin = Vector2.zero;
            lscRt.offsetMax = Vector2.zero;

            // 4x5 Grid of 20 Handcrafted Levels
            var lvlButtons = new UnityEngine.UI.Button[20];
            var lvlBgs = new UnityEngine.UI.Image[20];
            var lvlNums = new TextMeshProUGUI[20];
            var lvlStars = new UnityEngine.UI.Image[60];

            const int cols = 4;
            const int rows = 5;
            float gridLeft = 0.05f, gridRight = 0.95f, gridTop = 0.87f, gridBottom = 0.14f;
            float cellW = (gridRight - gridLeft) / cols;
            float cellH = (gridTop - gridBottom) / rows;

            for (int i = 0; i < 20; i++)
            {
                int r = i / cols;
                int c = i % cols;
                int lvl = i + 1;
                int ch = LevelDatabase.GetChapterForLevel(lvl);

                float x0 = gridLeft + c * cellW + 0.012f;
                float x1 = gridLeft + (c + 1) * cellW - 0.012f;
                float y1 = gridTop - r * cellH - 0.010f;
                float y0 = gridTop - (r + 1) * cellH + 0.010f;

                UnityEngine.UI.Button b = CreateButton($"LevelBtn_{lvl}", lvlSelCard, uiRounded, DominoPalette.DeepChassis, "", 32f, DominoPalette.CrispFrost, out TextMeshProUGUI dummyLbl);
                Object.DestroyImmediate(dummyLbl.gameObject);
                RectTransform brt = b.GetComponent<RectTransform>();
                brt.anchorMin = new Vector2(x0, y0);
                brt.anchorMax = new Vector2(x1, y1);
                brt.offsetMin = Vector2.zero;
                brt.offsetMax = Vector2.zero;

                // Chapter accent bar along top of tile
                RectTransform bar = CreatePanel($"ChapterBar_{lvl}", brt, uiRounded, DominoPalette.ChapterAccent(ch));
                bar.anchorMin = new Vector2(0.14f, 0.88f);
                bar.anchorMax = new Vector2(0.86f, 0.94f);
                bar.offsetMin = Vector2.zero;
                bar.offsetMax = Vector2.zero;

                TextMeshProUGUI numTxt = CreateLabel($"Num_{lvl}", brt, lvl.ToString(), 44f, FontStyles.Bold, DominoPalette.CrispFrost, TextAlignmentOptions.Center);
                numTxt.rectTransform.anchorMin = new Vector2(0f, 0.34f);
                numTxt.rectTransform.anchorMax = new Vector2(1f, 0.86f);
                numTxt.rectTransform.offsetMin = Vector2.zero;
                numTxt.rectTransform.offsetMax = Vector2.zero;

                for (int s = 0; s < 3; s++)
                {
                    RectTransform srt = CreateRect($"Star_{lvl}_{s + 1}", brt);
                    srt.anchorMin = new Vector2(0.5f, 0.18f);
                    srt.anchorMax = new Vector2(0.5f, 0.18f);
                    srt.anchoredPosition = new Vector2((s - 1) * 34f, 0f);
                    srt.sizeDelta = new Vector2(28f, 28f);
                    var simg = srt.gameObject.AddComponent<UnityEngine.UI.Image>();
                    simg.sprite = uiStar;
                    simg.color = DominoPalette.StarGold;
                    simg.raycastTarget = false;
                    lvlStars[i * 3 + s] = simg;
                }

                lvlButtons[i] = b;
                lvlBgs[i] = b.GetComponent<UnityEngine.UI.Image>();
                lvlNums[i] = numTxt;
            }

            // Infinite Mode Footer Button
            UnityEngine.UI.Button infBtn = CreateButton("InfiniteModeButton", lvlSelCard, uiRounded, DominoPalette.EmptySlot, "MODE INFINI (TERMINE LE NIVEAU 20)", 25f, DominoPalette.MutedText, out TextMeshProUGUI infLbl);
            RectTransform infRt = infBtn.GetComponent<RectTransform>();
            infRt.anchorMin = new Vector2(0.05f, 0.04f);
            infRt.anchorMax = new Vector2(0.95f, 0.115f);
            infRt.offsetMin = Vector2.zero;
            infRt.offsetMax = Vector2.zero;

            lvlSelOverlay.gameObject.SetActive(false);

            // ==================== 4. PAUSE & SETTINGS MODAL ====================
            RectTransform pauseOverlay = CreatePanel("PauseModalOverlay", safeRoot, uiRounded, DominoPalette.ScrimDark);
            StretchFull(pauseOverlay);
            pauseOverlay.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;

            RectTransform pauseCard = CreatePanel("PauseCard", pauseOverlay, uiRounded, DominoPalette.CardSurface);
            pauseCard.anchorMin = new Vector2(0.08f, 0.21f);
            pauseCard.anchorMax = new Vector2(0.92f, 0.79f);
            pauseCard.offsetMin = Vector2.zero;
            pauseCard.offsetMax = Vector2.zero;

            TextMeshProUGUI pauseHeader = CreateLabel("PauseHeader", pauseCard, "PAUSE & RÉGLAGES", 44f, FontStyles.Bold, DominoPalette.ElectricCyan, TextAlignmentOptions.Center);
            pauseHeader.rectTransform.anchorMin = new Vector2(0.05f, 0.85f);
            pauseHeader.rectTransform.anchorMax = new Vector2(0.95f, 0.96f);
            pauseHeader.rectTransform.offsetMin = Vector2.zero;
            pauseHeader.rectTransform.offsetMax = Vector2.zero;

            UnityEngine.UI.Slider musicSlider = CreateStyledSlider("MusicSlider", pauseCard, uiRounded, "MUSIQUE", 0.72f, 0.82f, DominoPalette.ElectricCyan);
            UnityEngine.UI.Slider sfxSlider = CreateStyledSlider("SfxSlider", pauseCard, uiRounded, "EFFETS SFX", 0.59f, 0.69f, DominoPalette.SparkAmber);

            UnityEngine.UI.Button hapticsBtn = CreateButton("HapticsToggleButton", pauseCard, uiRounded, DominoPalette.DeepChassis, "VIBRATIONS : ON", 23f, DominoPalette.CrispFrost, out TextMeshProUGUI hapticsLbl);
            RectTransform hapRt = hapticsBtn.GetComponent<RectTransform>();
            hapRt.anchorMin = new Vector2(0.07f, 0.45f);
            hapRt.anchorMax = new Vector2(0.485f, 0.545f);
            hapRt.offsetMin = Vector2.zero;
            hapRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Button shakeBtn = CreateButton("ShakeToggleButton", pauseCard, uiRounded, DominoPalette.DeepChassis, "SECOUSSES : ON", 23f, DominoPalette.CrispFrost, out TextMeshProUGUI shakeLbl);
            RectTransform shkRt = shakeBtn.GetComponent<RectTransform>();
            shkRt.anchorMin = new Vector2(0.515f, 0.45f);
            shkRt.anchorMax = new Vector2(0.93f, 0.545f);
            shkRt.offsetMin = Vector2.zero;
            shkRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Button resumeBtn = CreateButton("ResumeButton", pauseCard, uiRounded, DominoPalette.ElectricCyan, "REPRENDRE", 34f, DominoPalette.SlateNight, out _);
            RectTransform resRt = resumeBtn.GetComponent<RectTransform>();
            resRt.anchorMin = new Vector2(0.07f, 0.28f);
            resRt.anchorMax = new Vector2(0.93f, 0.40f);
            resRt.offsetMin = Vector2.zero;
            resRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Button pauseRestartBtn = CreateButton("PauseRestartButton", pauseCard, uiRounded, DominoPalette.CardElevated, "RECOMMENCER", 22f, DominoPalette.CrispFrost, out _);
            RectTransform prRt = pauseRestartBtn.GetComponent<RectTransform>();
            prRt.anchorMin = new Vector2(0.07f, 0.145f);
            prRt.anchorMax = new Vector2(0.485f, 0.245f);
            prRt.offsetMin = Vector2.zero;
            prRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Button pauseLevelsBtn = CreateButton("PauseLevelsButton", pauseCard, uiRounded, DominoPalette.CardElevated, "NIVEAUX", 24f, DominoPalette.CrispFrost, out _);
            RectTransform plRt = pauseLevelsBtn.GetComponent<RectTransform>();
            plRt.anchorMin = new Vector2(0.515f, 0.145f);
            plRt.anchorMax = new Vector2(0.93f, 0.245f);
            plRt.offsetMin = Vector2.zero;
            plRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Button pauseTitleBtn = CreateButton("PauseTitleButton", pauseCard, uiRounded, DominoPalette.DeepChassis, "ÉCRAN TITRE", 24f, DominoPalette.MutedText, out _);
            RectTransform ptRt = pauseTitleBtn.GetComponent<RectTransform>();
            ptRt.anchorMin = new Vector2(0.07f, 0.04f);
            ptRt.anchorMax = new Vector2(0.93f, 0.12f);
            ptRt.offsetMin = Vector2.zero;
            ptRt.offsetMax = Vector2.zero;

            pauseOverlay.gameObject.SetActive(false);

            // ==================== 5. WIN MODAL ====================
            RectTransform winOverlay = CreatePanel("WinModalOverlay", safeRoot, uiRounded, DominoPalette.ScrimDark);
            StretchFull(winOverlay);
            winOverlay.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;

            RectTransform winCard = CreatePanel("WinCard", winOverlay, uiRounded, DominoPalette.CardSurface);
            winCard.anchorMin = new Vector2(0.07f, 0.22f);
            winCard.anchorMax = new Vector2(0.93f, 0.78f);
            winCard.offsetMin = Vector2.zero;
            winCard.offsetMax = Vector2.zero;

            TextMeshProUGUI winHeader = CreateLabel("WinHeader", winCard, "CIRCUIT PARFAIT !", 48f, FontStyles.Bold, DominoPalette.ElectricCyan, TextAlignmentOptions.Center);
            winHeader.rectTransform.anchorMin = new Vector2(0.05f, 0.82f);
            winHeader.rectTransform.anchorMax = new Vector2(0.95f, 0.95f);
            winHeader.rectTransform.offsetMin = Vector2.zero;
            winHeader.rectTransform.offsetMax = Vector2.zero;

            var winStars = new UnityEngine.UI.Image[3];
            for (int i = 0; i < 3; i++)
            {
                RectTransform wsRt = CreateRect($"WinStar_{i + 1}", winCard);
                wsRt.anchorMin = new Vector2(0.5f, 0.64f);
                wsRt.anchorMax = new Vector2(0.5f, 0.64f);
                wsRt.anchoredPosition = new Vector2((i - 1) * 146f, 0f);
                wsRt.sizeDelta = new Vector2(122f, 122f);
                var img = wsRt.gameObject.AddComponent<UnityEngine.UI.Image>();
                img.sprite = uiStar;
                img.color = DominoPalette.StarGold;
                img.raycastTarget = false;
                winStars[i] = img;
            }

            TextMeshProUGUI winScore = CreateLabel("WinScoreText", winCard, "+500 PTS", 58f, FontStyles.Bold, DominoPalette.CrispFrost, TextAlignmentOptions.Center);
            winScore.rectTransform.anchorMin = new Vector2(0.06f, 0.44f);
            winScore.rectTransform.anchorMax = new Vector2(0.94f, 0.55f);
            winScore.rectTransform.offsetMin = Vector2.zero;
            winScore.rectTransform.offsetMax = Vector2.zero;

            TextMeshProUGUI winBreakdown = CreateLabel("WinBreakdownText", winCard, "CRISTAUX +240 · BONUS +450", 22f, FontStyles.Bold, DominoPalette.SparkAmber, TextAlignmentOptions.Center);
            winBreakdown.rectTransform.anchorMin = new Vector2(0.06f, 0.36f);
            winBreakdown.rectTransform.anchorMax = new Vector2(0.94f, 0.43f);
            winBreakdown.rectTransform.offsetMin = Vector2.zero;
            winBreakdown.rectTransform.offsetMax = Vector2.zero;

            TextMeshProUGUI winTotal = CreateLabel("WinTotalScoreText", winCard, "TOTAL : 500 PTS", 24f, FontStyles.Bold, DominoPalette.MutedText, TextAlignmentOptions.Center);
            winTotal.rectTransform.anchorMin = new Vector2(0.06f, 0.28f);
            winTotal.rectTransform.anchorMax = new Vector2(0.94f, 0.35f);
            winTotal.rectTransform.offsetMin = Vector2.zero;
            winTotal.rectTransform.offsetMax = Vector2.zero;

            UnityEngine.UI.Button nextBtn = CreateButton("NextLevelButton", winCard, uiRounded, DominoPalette.ElectricCyan, "NIVEAU SUIVANT", 34f, DominoPalette.SlateNight, out _);
            RectTransform nextRt = nextBtn.GetComponent<RectTransform>();
            nextRt.anchorMin = new Vector2(0.07f, 0.145f);
            nextRt.anchorMax = new Vector2(0.93f, 0.255f);
            nextRt.offsetMin = Vector2.zero;
            nextRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Button winReplayBtn = CreateButton("WinReplayButton", winCard, uiRounded, DominoPalette.DeepChassis, "REJOUER", 25f, DominoPalette.CrispFrost, out _);
            RectTransform wrRt = winReplayBtn.GetComponent<RectTransform>();
            wrRt.anchorMin = new Vector2(0.07f, 0.04f);
            wrRt.anchorMax = new Vector2(0.485f, 0.125f);
            wrRt.offsetMin = Vector2.zero;
            wrRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Button winLevelsBtn = CreateButton("WinLevelsButton", winCard, uiRounded, DominoPalette.CardElevated, "NIVEAUX", 25f, DominoPalette.CrispFrost, out _);
            RectTransform wlRt = winLevelsBtn.GetComponent<RectTransform>();
            wlRt.anchorMin = new Vector2(0.515f, 0.04f);
            wlRt.anchorMax = new Vector2(0.93f, 0.125f);
            wlRt.offsetMin = Vector2.zero;
            wlRt.offsetMax = Vector2.zero;

            winOverlay.gameObject.SetActive(false);

            // ==================== 6. OUT OF MOVES MODAL ====================
            RectTransform loseOverlay = CreatePanel("LoseModalOverlay", safeRoot, uiRounded, DominoPalette.ScrimDark);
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

            UnityEngine.UI.Button retryBtn = CreateButton("RetryButton", loseCard, uiRounded, DominoPalette.SparkAmber, "RECOMMENCER", 30f, DominoPalette.SlateNight, out _);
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

            // ==================== 7. TRANSITION FADE OVERLAY ====================
            RectTransform fadeRt = CreateRect("TransitionFadeOverlay", canvasGo.transform);
            StretchFull(fadeRt);
            var fadeImg = fadeRt.gameObject.AddComponent<UnityEngine.UI.Image>();
            fadeImg.color = new Color(DominoPalette.SlateNight.r, DominoPalette.SlateNight.g, DominoPalette.SlateNight.b, 0f);
            fadeImg.raycastTarget = false;
            fadeRt.gameObject.SetActive(false);

            // ==================== WIRE SERIALIZED FIELDS ====================
            SetSerializedField(hud, "board", board);
            SetSerializedField(hud, "monetizationHooks", hooks);
            SetSerializedField(hud, "visualTheme", theme);
            SetSerializedField(hud, "safeAreaRoot", safeRoot);
            SetSerializedField(hud, "transitionFadeImage", fadeImg);

            SetSerializedField(hud, "gameplayHudRoot", gameplayRoot.gameObject);
            SetSerializedField(hud, "chapterTagText", chapterTag);
            SetSerializedField(hud, "levelTitleText", lvlTitle);
            SetSerializedField(hud, "levelSubtitleText", lvlSub);
            SetSerializedField(hud, "crystalFillImage", crystalFillImg);
            SetSerializedField(hud, "crystalsGoalText", crystalGoalTxt);
            SetSerializedField(hud, "streakBadgeRoot", streakPill.gameObject);
            SetSerializedField(hud, "streakBadgeText", streakTxt);
            SetSerializedField(hud, "movesCountText", movesValue);
            SetSerializedField(hud, "movesPillImage", movesPillImg);
            SetSerializedField(hud, "hudStarImages", hudStars);
            SetSerializedField(hud, "hudLevelsButton", hudLevelsBtn);
            SetSerializedField(hud, "pauseButton", pauseBtn);

            SetSerializedField(hud, "mechanicToastRect", toastRect);
            SetSerializedField(hud, "mechanicToastText", toastTxt);

            SetSerializedField(hud, "undoButton", undoBtn);
            SetSerializedField(hud, "hintButton", hintBtn);
            SetSerializedField(hud, "sparkButton", sparkBtn);
            SetSerializedField(hud, "organizeButton", orgBtn);
            SetSerializedField(hud, "restartSmallButton", replaySmallBtn);

            SetSerializedField(hud, "titleOverlayRoot", titleOverlay.gameObject);
            SetSerializedField(hud, "titlePlayButtonRect", tpRt);
            SetSerializedField(hud, "titlePlayButton", titlePlayBtn);
            SetSerializedField(hud, "titlePlayButtonLabel", titlePlayLbl);
            SetSerializedField(hud, "titleStatsText", titleStatsTxt);
            SetSerializedField(hud, "titlePromptText", titlePrompt);
            SetSerializedField(hud, "titleLevelsButton", titleLevelsBtn);
            SetSerializedField(hud, "titleSettingsButton", titleSettingsBtn);

            SetSerializedField(hud, "levelSelectOverlayRoot", lvlSelOverlay.gameObject);
            SetSerializedField(hud, "levelSelectCardRect", lvlSelCard);
            SetSerializedField(hud, "levelSelectStarsText", lsStarsTxt);
            SetSerializedField(hud, "levelSelectCloseButton", lsCloseBtn);
            SetSerializedField(hud, "levelGridButtons", lvlButtons);
            SetSerializedField(hud, "levelGridBackgrounds", lvlBgs);
            SetSerializedField(hud, "levelGridNumbers", lvlNums);
            SetSerializedField(hud, "levelGridStarSlots", lvlStars);
            SetSerializedField(hud, "infiniteModeButton", infBtn);
            SetSerializedField(hud, "infiniteModeLabel", infLbl);

            SetSerializedField(hud, "pauseModalRoot", pauseOverlay.gameObject);
            SetSerializedField(hud, "pauseCardRect", pauseCard);
            SetSerializedField(hud, "musicSlider", musicSlider);
            SetSerializedField(hud, "sfxSlider", sfxSlider);
            SetSerializedField(hud, "hapticsToggleButton", hapticsBtn);
            SetSerializedField(hud, "hapticsToggleLabel", hapticsLbl);
            SetSerializedField(hud, "shakeToggleButton", shakeBtn);
            SetSerializedField(hud, "shakeToggleLabel", shakeLbl);
            SetSerializedField(hud, "resumeButton", resumeBtn);
            SetSerializedField(hud, "pauseRestartButton", pauseRestartBtn);
            SetSerializedField(hud, "pauseLevelsButton", pauseLevelsBtn);
            SetSerializedField(hud, "pauseTitleButton", pauseTitleBtn);

            SetSerializedField(hud, "winModalRoot", winOverlay.gameObject);
            SetSerializedField(hud, "winCardRect", winCard);
            SetSerializedField(hud, "winStarImages", winStars);
            SetSerializedField(hud, "winScoreText", winScore);
            SetSerializedField(hud, "winBreakdownText", winBreakdown);
            SetSerializedField(hud, "winTotalScoreText", winTotal);
            SetSerializedField(hud, "nextLevelButton", nextBtn);
            SetSerializedField(hud, "winReplayButton", winReplayBtn);
            SetSerializedField(hud, "winLevelsButton", winLevelsBtn);

            SetSerializedField(hud, "loseModalRoot", loseOverlay.gameObject);
            SetSerializedField(hud, "loseCardRect", loseCard);
            SetSerializedField(hud, "retryButton", retryBtn);
            SetSerializedField(hud, "extraMovesButton", extraBtn);
        }

        private static UnityEngine.UI.Slider CreateStyledSlider(
            string name,
            Transform parent,
            Sprite roundedSprite,
            string caption,
            float yMin,
            float yMax,
            Color fillColor)
        {
            RectTransform row = CreateRect(name + "_Row", parent);
            row.anchorMin = new Vector2(0.07f, yMin);
            row.anchorMax = new Vector2(0.93f, yMax);
            row.offsetMin = Vector2.zero;
            row.offsetMax = Vector2.zero;

            TextMeshProUGUI lbl = CreateLabel("Label", row, caption, 24f, FontStyles.Bold, DominoPalette.CrispFrost, TextAlignmentOptions.Left);
            lbl.rectTransform.anchorMin = new Vector2(0f, 0f);
            lbl.rectTransform.anchorMax = new Vector2(0.36f, 1f);
            lbl.rectTransform.offsetMin = Vector2.zero;
            lbl.rectTransform.offsetMax = Vector2.zero;

            RectTransform sliderRt = CreateRect(name, row);
            sliderRt.anchorMin = new Vector2(0.38f, 0.22f);
            sliderRt.anchorMax = new Vector2(1f, 0.78f);
            sliderRt.offsetMin = Vector2.zero;
            sliderRt.offsetMax = Vector2.zero;

            var slider = sliderRt.gameObject.AddComponent<UnityEngine.UI.Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.8f;

            RectTransform bg = CreatePanel("Background", sliderRt, roundedSprite, DominoPalette.DeepChassis);
            StretchFull(bg);

            RectTransform fillArea = CreateRect("Fill Area", sliderRt);
            fillArea.anchorMin = Vector2.zero;
            fillArea.anchorMax = Vector2.one;
            fillArea.offsetMin = new Vector2(6f, 6f);
            fillArea.offsetMax = new Vector2(-6f, -6f);

            RectTransform fill = CreatePanel("Fill", fillArea, roundedSprite, fillColor);
            StretchFull(fill);

            RectTransform handleArea = CreateRect("Handle Slide Area", sliderRt);
            handleArea.anchorMin = Vector2.zero;
            handleArea.anchorMax = Vector2.one;
            handleArea.offsetMin = new Vector2(16f, 0f);
            handleArea.offsetMax = new Vector2(-16f, 0f);

            RectTransform handle = CreatePanel("Handle", handleArea, roundedSprite, DominoPalette.CrispFrost);
            handle.sizeDelta = new Vector2(36f, 0f);
            var handleImg = handle.GetComponent<UnityEngine.UI.Image>();
            handleImg.raycastTarget = true;

            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImg;
            return slider;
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
            colors.disabledColor = new Color(1f, 1f, 1f, 0.36f);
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
