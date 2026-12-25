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
    /// Builds and wires the complete Domino Spark v3.0 (Block Blast x Domino Spark) scene:
    /// Royal Sapphire Camera + URP HDR Bloom Volume, Living Backdrop, AudioManager,
    /// MonetizationHooks, Pooled SparkFxManager, BlockBlastController, and Glossy 3D-Pill uGUI Shell.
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

            // 1. Main Camera (Vibrant Royal Indigo-Sapphire background)
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = DominoPalette.Hex("#1A265E");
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

            // 3. Global Post-Process Volume (Crisp Bloom + Subtle Vignette)
            var volGo = new GameObject("Global Volume");
            volGo.layer = 0;
            var volume = volGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = volumeProfile;

            // 4. Atmospheric Backdrop
            var backdropGo = new GameObject("DominoBackdrop");
            var backdrop = backdropGo.AddComponent<DominoBackdropController>();
            SetSerializedField(backdrop, "theme", theme);

            // 5. Studio Managers
            var managersGo = new GameObject("DominoManagers");
            managersGo.AddComponent<AudioManager>();
            var hooks = managersGo.AddComponent<MonetizationHooks>();
            var fx = managersGo.AddComponent<SparkFxManager>();
            SetSerializedField(fx, "theme", theme);

            // 6. Block Blast x Domino Spark v3.0 Core Controller
            var boardGo = new GameObject("DominoBlastBoard");
            var game = boardGo.AddComponent<BlockBlastController>();
            SetSerializedField(game, "visualTheme", theme);
            SetSerializedField(game, "monetizationHooks", hooks);
            SetSerializedField(game, "backdrop", backdrop);

            // 7. EventSystem
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // 8. Glossy 3D-Pill ScreenSpaceCamera HUD
            BuildGlossyHudCanvas(cam, game, hooks, theme);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MainScenePath);
            AssetDatabase.SaveAssets();

            return $"Built Domino Spark v3.0 (Block Blast x Domino Spark) scene (ruby={theme.gemRuby != null}, amber={theme.gemAmber != null}, emerald={theme.gemEmerald != null}, sapphire={theme.gemSapphire != null}, amethyst={theme.gemAmethyst != null}, spark={theme.gemSpark != null})";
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

            if (!profile.TryGet(out Bloom bloom)) bloom = profile.Add<Bloom>(false);
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 0.92f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.85f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.62f;

            if (!profile.TryGet(out Vignette vignette)) vignette = profile.Add<Vignette>(false);
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0.16f;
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

            theme.gemRuby     = LoadSprite("Assets/Sprites/gem_ruby.png");
            theme.gemAmber    = LoadSprite("Assets/Sprites/gem_amber.png");
            theme.gemEmerald  = LoadSprite("Assets/Sprites/gem_emerald.png");
            theme.gemSapphire = LoadSprite("Assets/Sprites/gem_sapphire.png");
            theme.gemAmethyst = LoadSprite("Assets/Sprites/gem_amethyst.png");
            theme.gemSpark    = LoadSprite("Assets/Sprites/gem_spark.png");
            theme.fxSparkStar = LoadSprite("Assets/Sprites/fx_spark_star.png");
            theme.iconStar    = LoadSprite("Assets/Sprites/icon_star.png");

            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
        }

        private static Sprite LoadSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

        private static void BuildGlossyHudCanvas(Camera cam, BlockBlastController game, MonetizationHooks hooks, DominoVisualTheme theme)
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
            var hud = canvasGo.AddComponent<BlockBlastHudController>();

            RectTransform safeRoot = CreateRect("SafeAreaRoot", canvasGo.transform);
            StretchFull(safeRoot);

            // ==================== 1. GAMEPLAY HUD (CLEAN, MINIMAL, GLOSSY) ====================
            RectTransform gameplayRoot = CreateRect("GameplayHudRoot", safeRoot);
            StretchFull(gameplayRoot);

            // Top-Left: Golden Record Pill with Star Icon
            RectTransform recordPill = CreatePanel("RecordPill", gameplayRoot, uiRounded, DominoPalette.Hex("#111A44"));
            recordPill.anchorMin = new Vector2(0.04f, 1f);
            recordPill.anchorMax = new Vector2(0.42f, 1f);
            recordPill.pivot = new Vector2(0f, 1f);
            recordPill.anchoredPosition = new Vector2(0f, -24f);
            recordPill.sizeDelta = new Vector2(0f, 68f);

            RectTransform crownRt = CreateRect("RecordStar", recordPill);
            crownRt.anchorMin = new Vector2(0f, 0.5f);
            crownRt.anchorMax = new Vector2(0f, 0.5f);
            crownRt.anchoredPosition = new Vector2(36f, 0f);
            crownRt.sizeDelta = new Vector2(44f, 44f);
            var crownImg = crownRt.gameObject.AddComponent<UnityEngine.UI.Image>();
            crownImg.sprite = uiStar;
            crownImg.color = Color.white;
            crownImg.raycastTarget = false;

            TextMeshProUGUI bestTxt = CreateLabel("BestScoreText", recordPill, "RECORD  0", 24f, FontStyles.Bold, DominoPalette.StarGold, TextAlignmentOptions.MidlineLeft);
            bestTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
            bestTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            bestTxt.rectTransform.offsetMin = new Vector2(68f, 0f);
            bestTxt.rectTransform.offsetMax = new Vector2(-12f, 0f);

            // Top-Right: Glossy 3D Options Button
            UnityEngine.UI.Button pauseBtn = CreateGlossy3DButton("PauseButton", gameplayRoot, uiRounded,
                DominoPalette.Hex("#3955B8"), DominoPalette.Hex("#21347A"), "OPTIONS", 24f, DominoPalette.CrispFrost, out _);
            RectTransform pRt = pauseBtn.GetComponent<RectTransform>();
            pRt.anchorMin = new Vector2(1f, 1f);
            pRt.anchorMax = new Vector2(1f, 1f);
            pRt.pivot = new Vector2(1f, 1f);
            pRt.anchoredPosition = new Vector2(-42f, -24f);
            pRt.sizeDelta = new Vector2(180f, 68f);

            // Center-Top: Giant Bold Glossy Score
            TextMeshProUGUI scoreTxt = CreateLabel("ScoreText", gameplayRoot, "0", 98f, FontStyles.Bold, DominoPalette.CrispFrost, TextAlignmentOptions.Center);
            scoreTxt.rectTransform.anchorMin = new Vector2(0.10f, 1f);
            scoreTxt.rectTransform.anchorMax = new Vector2(0.90f, 1f);
            scoreTxt.rectTransform.pivot = new Vector2(0.5f, 1f);
            scoreTxt.rectTransform.anchoredPosition = new Vector2(0f, -96f);
            scoreTxt.rectTransform.sizeDelta = new Vector2(0f, 108f);

            // Level Progress Bar right under Score
            RectTransform lvlBarBg = CreatePanel("LevelBarBg", gameplayRoot, uiRounded, DominoPalette.Hex("#10173D"));
            lvlBarBg.anchorMin = new Vector2(0.18f, 1f);
            lvlBarBg.anchorMax = new Vector2(0.82f, 1f);
            lvlBarBg.pivot = new Vector2(0.5f, 1f);
            lvlBarBg.anchoredPosition = new Vector2(0f, -210f);
            lvlBarBg.sizeDelta = new Vector2(0f, 44f);

            RectTransform lvlFillRt = CreateRect("LevelFill", lvlBarBg);
            lvlFillRt.anchorMin = Vector2.zero;
            lvlFillRt.anchorMax = Vector2.one;
            lvlFillRt.offsetMin = new Vector2(4f, 4f);
            lvlFillRt.offsetMax = new Vector2(-4f, -4f);
            var lvlFillImg = lvlFillRt.gameObject.AddComponent<UnityEngine.UI.Image>();
            lvlFillImg.sprite = uiRounded;
            lvlFillImg.type = UnityEngine.UI.Image.Type.Filled;
            lvlFillImg.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            lvlFillImg.fillOrigin = 0;
            lvlFillImg.fillAmount = 0f;
            lvlFillImg.color = DominoPalette.Hex("#28D87B");
            lvlFillImg.raycastTarget = false;

            TextMeshProUGUI lvlTxt = CreateLabel("LevelLabel", lvlBarBg, "NIVEAU 1", 22f, FontStyles.Bold, DominoPalette.CrispFrost, TextAlignmentOptions.Center);
            StretchFull(lvlTxt.rectTransform);

            // Combo Flame Pill (floats right beside Level Bar when active)
            RectTransform comboPill = CreatePanel("ComboBadge", gameplayRoot, uiRounded, DominoPalette.Hex("#FF6A2B"));
            comboPill.anchorMin = new Vector2(0.5f, 1f);
            comboPill.anchorMax = new Vector2(0.5f, 1f);
            comboPill.pivot = new Vector2(0.5f, 1f);
            comboPill.anchoredPosition = new Vector2(0f, -264f);
            comboPill.sizeDelta = new Vector2(240f, 44f);
            TextMeshProUGUI comboTxt = CreateLabel("ComboText", comboPill, "COMBO ×2", 24f, FontStyles.Bold, DominoPalette.CrispFrost, TextAlignmentOptions.Center);
            StretchFull(comboTxt.rectTransform);
            comboPill.gameObject.SetActive(false);

            // Giant Juicy Floating Callout Banner (center of board)
            RectTransform calloutRt = CreateRect("CalloutBanner", gameplayRoot);
            calloutRt.anchorMin = new Vector2(0.06f, 0.52f);
            calloutRt.anchorMax = new Vector2(0.94f, 0.64f);
            calloutRt.offsetMin = Vector2.zero;
            calloutRt.offsetMax = Vector2.zero;
            TextMeshProUGUI calloutTxt = CreateLabel("CalloutText", calloutRt, "SUPER !", 68f, FontStyles.Bold, DominoPalette.StarGold, TextAlignmentOptions.Center);
            StretchFull(calloutTxt.rectTransform);
            calloutRt.gameObject.SetActive(false);

            // Bottom Power-Up Bar (3 chunky glossy 3D pill buttons below the 3-piece tray)
            UnityEngine.UI.Button hintBtn = CreateGlossy3DButton("HintButton", gameplayRoot, uiRounded,
                DominoPalette.Hex("#1EC8FF"), DominoPalette.Hex("#0D7CB5"), "INDICE", 26f, DominoPalette.Hex("#0D1538"), out _);
            RectTransform hRt = hintBtn.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0.05f, 0f);
            hRt.anchorMax = new Vector2(0.34f, 0f);
            hRt.pivot = new Vector2(0.5f, 0f);
            hRt.anchoredPosition = new Vector2(0f, 28f);
            hRt.sizeDelta = new Vector2(0f, 96f);

            UnityEngine.UI.Button bombBtn = CreateGlossy3DButton("BombButton", gameplayRoot, uiRounded,
                DominoPalette.Hex("#FF427A"), DominoPalette.Hex("#B3184A"), "BOMBE 3×3", 26f, DominoPalette.CrispFrost, out _);
            RectTransform bRt = bombBtn.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.36f, 0f);
            bRt.anchorMax = new Vector2(0.68f, 0f);
            bRt.pivot = new Vector2(0.5f, 0f);
            bRt.anchoredPosition = new Vector2(0f, 28f);
            bRt.sizeDelta = new Vector2(0f, 96f);

            UnityEngine.UI.Button restartBtn = CreateGlossy3DButton("RestartButton", gameplayRoot, uiRounded,
                DominoPalette.Hex("#4B63BD"), DominoPalette.Hex("#2B3D82"), "REJOUER", 24f, DominoPalette.CrispFrost, out _);
            RectTransform rRt = restartBtn.GetComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0.70f, 0f);
            rRt.anchorMax = new Vector2(0.95f, 0f);
            rRt.pivot = new Vector2(0.5f, 0f);
            rRt.anchoredPosition = new Vector2(0f, 28f);
            rRt.sizeDelta = new Vector2(0f, 96f);

            // ==================== 2. GLOSSY TITLE OVERLAY ====================
            RectTransform titleOverlay = CreatePanel("TitleOverlay", safeRoot, uiRounded, new Color(0.08f, 0.12f, 0.30f, 0.80f));
            StretchFull(titleOverlay);
            titleOverlay.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;

            RectTransform tagPill = CreatePanel("TitleTag", titleOverlay, uiRounded, DominoPalette.Hex("#FFAA22"));
            tagPill.anchorMin = new Vector2(0.20f, 0.745f);
            tagPill.anchorMax = new Vector2(0.80f, 0.79f);
            tagPill.offsetMin = Vector2.zero;
            tagPill.offsetMax = Vector2.zero;
            TextMeshProUGUI tagTxt = CreateLabel("TagTxt", tagPill, "BLOCK BLAST × DOMINO CHAIN", 22f, FontStyles.Bold, DominoPalette.Hex("#1A1338"), TextAlignmentOptions.Center);
            StretchFull(tagTxt.rectTransform);

            TextMeshProUGUI heroShadow = CreateLabel("HeroShadow", titleOverlay, "DOMINO\nSPARK", 122f, FontStyles.Bold, DominoPalette.Hex("#0B102E"), TextAlignmentOptions.Center);
            heroShadow.rectTransform.anchorMin = new Vector2(0.04f, 0.54f);
            heroShadow.rectTransform.anchorMax = new Vector2(0.96f, 0.74f);
            heroShadow.rectTransform.offsetMin = new Vector2(0f, -12f);
            heroShadow.rectTransform.offsetMax = new Vector2(0f, -12f);

            TextMeshProUGUI heroTitle = CreateLabel("HeroTitle", titleOverlay, "<color=#FFD24C>DOMINO</color>\n<color=#2EE8FF>SPARK</color>", 122f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            heroTitle.rectTransform.anchorMin = new Vector2(0.04f, 0.54f);
            heroTitle.rectTransform.anchorMax = new Vector2(0.96f, 0.74f);
            heroTitle.rectTransform.offsetMin = Vector2.zero;
            heroTitle.rectTransform.offsetMax = Vector2.zero;

            RectTransform titleBestPill = CreatePanel("TitleBestPill", titleOverlay, uiRounded, DominoPalette.Hex("#162152"));
            titleBestPill.anchorMin = new Vector2(0.16f, 0.455f);
            titleBestPill.anchorMax = new Vector2(0.84f, 0.515f);
            titleBestPill.offsetMin = Vector2.zero;
            titleBestPill.offsetMax = Vector2.zero;
            TextMeshProUGUI titleBestTxt = CreateLabel("TitleBestText", titleBestPill, "RECORD  0   ·   NIVEAU 1", 28f, FontStyles.Bold, DominoPalette.StarGold, TextAlignmentOptions.Center);
            StretchFull(titleBestTxt.rectTransform);

            UnityEngine.UI.Button titlePlayBtn = CreateGlossy3DButton("TitlePlayButton", titleOverlay, uiRounded,
                DominoPalette.Hex("#28E074"), DominoPalette.Hex("#14994C"), "JOUER !", 50f, DominoPalette.Hex("#0B2418"), out _);
            RectTransform tpRt = titlePlayBtn.GetComponent<RectTransform>();
            tpRt.anchorMin = new Vector2(0.14f, 0.24f);
            tpRt.anchorMax = new Vector2(0.86f, 0.345f);
            tpRt.offsetMin = Vector2.zero;
            tpRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Button titleSettingsBtn = CreateGlossy3DButton("TitleSettingsButton", titleOverlay, uiRounded,
                DominoPalette.Hex("#3955B8"), DominoPalette.Hex("#21347A"), "PARAMÈTRES", 30f, DominoPalette.CrispFrost, out _);
            RectTransform tsRt = titleSettingsBtn.GetComponent<RectTransform>();
            tsRt.anchorMin = new Vector2(0.24f, 0.14f);
            tsRt.anchorMax = new Vector2(0.76f, 0.215f);
            tsRt.offsetMin = Vector2.zero;
            tsRt.offsetMax = Vector2.zero;

            // ==================== 3. PAUSE & SETTINGS MODAL ====================
            RectTransform pauseOverlay = CreatePanel("PauseModalOverlay", safeRoot, uiRounded, new Color(0.04f, 0.07f, 0.20f, 0.86f));
            StretchFull(pauseOverlay);
            pauseOverlay.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;

            RectTransform pauseCard = CreatePanel("PauseCard", pauseOverlay, uiRounded, DominoPalette.Hex("#1B2863"));
            pauseCard.anchorMin = new Vector2(0.08f, 0.22f);
            pauseCard.anchorMax = new Vector2(0.92f, 0.78f);
            pauseCard.offsetMin = Vector2.zero;
            pauseCard.offsetMax = Vector2.zero;

            TextMeshProUGUI pauseHeader = CreateLabel("PauseHeader", pauseCard, "PAUSE & RÉGLAGES", 44f, FontStyles.Bold, DominoPalette.StarGold, TextAlignmentOptions.Center);
            pauseHeader.rectTransform.anchorMin = new Vector2(0.05f, 0.84f);
            pauseHeader.rectTransform.anchorMax = new Vector2(0.95f, 0.96f);
            pauseHeader.rectTransform.offsetMin = Vector2.zero;
            pauseHeader.rectTransform.offsetMax = Vector2.zero;

            UnityEngine.UI.Slider musicSlider = CreateStyledSlider("MusicSlider", pauseCard, uiRounded, "MUSIQUE", 0.70f, 0.80f, DominoPalette.Hex("#1EC8FF"));
            UnityEngine.UI.Slider sfxSlider = CreateStyledSlider("SfxSlider", pauseCard, uiRounded, "EFFETS SFX", 0.56f, 0.66f, DominoPalette.Hex("#FFAA22"));

            UnityEngine.UI.Button hapticsBtn = CreateGlossy3DButton("HapticsToggle", pauseCard, uiRounded,
                DominoPalette.Hex("#2F4596"), DominoPalette.Hex("#1B2A63"), "VIBRATIONS : ON", 22f, DominoPalette.CrispFrost, out TextMeshProUGUI hapticsLbl);
            RectTransform hapRt = hapticsBtn.GetComponent<RectTransform>();
            hapRt.anchorMin = new Vector2(0.06f, 0.42f);
            hapRt.anchorMax = new Vector2(0.485f, 0.52f);
            hapRt.offsetMin = Vector2.zero;
            hapRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Button shakeBtn = CreateGlossy3DButton("ShakeToggle", pauseCard, uiRounded,
                DominoPalette.Hex("#2F4596"), DominoPalette.Hex("#1B2A63"), "SECOUSSES : ON", 22f, DominoPalette.CrispFrost, out TextMeshProUGUI shakeLbl);
            RectTransform shkRt = shakeBtn.GetComponent<RectTransform>();
            shkRt.anchorMin = new Vector2(0.515f, 0.42f);
            shkRt.anchorMax = new Vector2(0.94f, 0.52f);
            shkRt.offsetMin = Vector2.zero;
            shkRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Button resumeBtn = CreateGlossy3DButton("ResumeButton", pauseCard, uiRounded,
                DominoPalette.Hex("#28E074"), DominoPalette.Hex("#14994C"), "REPRENDRE", 34f, DominoPalette.Hex("#0B2418"), out _);
            RectTransform resRt = resumeBtn.GetComponent<RectTransform>();
            resRt.anchorMin = new Vector2(0.06f, 0.24f);
            resRt.anchorMax = new Vector2(0.94f, 0.37f);
            resRt.offsetMin = Vector2.zero;
            resRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Button pauseRestartBtn = CreateGlossy3DButton("PauseRestart", pauseCard, uiRounded,
                DominoPalette.Hex("#FFAA22"), DominoPalette.Hex("#B86E0B"), "REJOUER", 26f, DominoPalette.Hex("#1F1406"), out _);
            RectTransform prRt = pauseRestartBtn.GetComponent<RectTransform>();
            prRt.anchorMin = new Vector2(0.06f, 0.08f);
            prRt.anchorMax = new Vector2(0.485f, 0.195f);
            prRt.offsetMin = Vector2.zero;
            prRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Button pauseTitleBtn = CreateGlossy3DButton("PauseTitle", pauseCard, uiRounded,
                DominoPalette.Hex("#3955B8"), DominoPalette.Hex("#21347A"), "ACCUEIL", 26f, DominoPalette.CrispFrost, out _);
            RectTransform ptRt = pauseTitleBtn.GetComponent<RectTransform>();
            ptRt.anchorMin = new Vector2(0.515f, 0.08f);
            ptRt.anchorMax = new Vector2(0.94f, 0.195f);
            ptRt.offsetMin = Vector2.zero;
            ptRt.offsetMax = Vector2.zero;

            pauseOverlay.gameObject.SetActive(false);

            // ==================== 4. GAME OVER / REVIVE MODAL ====================
            RectTransform overOverlay = CreatePanel("GameOverOverlay", safeRoot, uiRounded, new Color(0.04f, 0.07f, 0.20f, 0.88f));
            StretchFull(overOverlay);
            overOverlay.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;

            RectTransform overCard = CreatePanel("GameOverCard", overOverlay, uiRounded, DominoPalette.Hex("#1B2863"));
            overCard.anchorMin = new Vector2(0.08f, 0.24f);
            overCard.anchorMax = new Vector2(0.92f, 0.76f);
            overCard.offsetMin = Vector2.zero;
            overCard.offsetMax = Vector2.zero;

            TextMeshProUGUI overHeader = CreateLabel("OverHeader", overCard, "PLUS DE PLACE !", 50f, FontStyles.Bold, DominoPalette.Hex("#FF427A"), TextAlignmentOptions.Center);
            overHeader.rectTransform.anchorMin = new Vector2(0.05f, 0.80f);
            overHeader.rectTransform.anchorMax = new Vector2(0.95f, 0.94f);
            overHeader.rectTransform.offsetMin = Vector2.zero;
            overHeader.rectTransform.offsetMax = Vector2.zero;

            RectTransform newRecBadge = CreatePanel("NewRecordBadge", overCard, uiRounded, DominoPalette.StarGold);
            newRecBadge.anchorMin = new Vector2(0.24f, 0.71f);
            newRecBadge.anchorMax = new Vector2(0.76f, 0.79f);
            newRecBadge.offsetMin = Vector2.zero;
            newRecBadge.offsetMax = Vector2.zero;
            TextMeshProUGUI nrTxt = CreateLabel("NewRecText", newRecBadge, "NOUVEAU RECORD !", 24f, FontStyles.Bold, DominoPalette.Hex("#1F1406"), TextAlignmentOptions.Center);
            StretchFull(nrTxt.rectTransform);
            newRecBadge.gameObject.SetActive(false);

            TextMeshProUGUI finalScore = CreateLabel("FinalScoreText", overCard, "0", 96f, FontStyles.Bold, DominoPalette.CrispFrost, TextAlignmentOptions.Center);
            finalScore.rectTransform.anchorMin = new Vector2(0.06f, 0.50f);
            finalScore.rectTransform.anchorMax = new Vector2(0.94f, 0.69f);
            finalScore.rectTransform.offsetMin = Vector2.zero;
            finalScore.rectTransform.offsetMax = Vector2.zero;

            TextMeshProUGUI finalBest = CreateLabel("FinalBestText", overCard, "RECORD : 0", 28f, FontStyles.Bold, DominoPalette.StarGold, TextAlignmentOptions.Center);
            finalBest.rectTransform.anchorMin = new Vector2(0.06f, 0.41f);
            finalBest.rectTransform.anchorMax = new Vector2(0.94f, 0.49f);
            finalBest.rectTransform.offsetMin = Vector2.zero;
            finalBest.rectTransform.offsetMax = Vector2.zero;

            UnityEngine.UI.Button reviveBtn = CreateGlossy3DButton("ReviveButton", overCard, uiRounded,
                DominoPalette.Hex("#1EC8FF"), DominoPalette.Hex("#0D7CB5"), "CONTINUER (BOMBE)", 32f, DominoPalette.Hex("#0D1538"), out _);
            RectTransform revRt = reviveBtn.GetComponent<RectTransform>();
            revRt.anchorMin = new Vector2(0.07f, 0.23f);
            revRt.anchorMax = new Vector2(0.93f, 0.37f);
            revRt.offsetMin = Vector2.zero;
            revRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Button playAgainBtn = CreateGlossy3DButton("PlayAgainButton", overCard, uiRounded,
                DominoPalette.Hex("#28E074"), DominoPalette.Hex("#14994C"), "REJOUER", 34f, DominoPalette.Hex("#0B2418"), out _);
            RectTransform paRt = playAgainBtn.GetComponent<RectTransform>();
            paRt.anchorMin = new Vector2(0.07f, 0.06f);
            paRt.anchorMax = new Vector2(0.93f, 0.19f);
            paRt.offsetMin = Vector2.zero;
            paRt.offsetMax = Vector2.zero;

            overOverlay.gameObject.SetActive(false);

            // ==================== WIRE HUD FIELDS ====================
            SetSerializedField(hud, "game", game);
            SetSerializedField(hud, "monetizationHooks", hooks);
            SetSerializedField(hud, "safeAreaRoot", safeRoot);
            SetSerializedField(hud, "gameplayHudRoot", gameplayRoot.gameObject);
            SetSerializedField(hud, "scoreText", scoreTxt);
            SetSerializedField(hud, "bestScoreText", bestTxt);
            SetSerializedField(hud, "levelLabelText", lvlTxt);
            SetSerializedField(hud, "levelFillImage", lvlFillImg);
            SetSerializedField(hud, "comboBadgeRoot", comboPill.gameObject);
            SetSerializedField(hud, "comboBadgeText", comboTxt);
            SetSerializedField(hud, "pauseButton", pauseBtn);
            SetSerializedField(hud, "hintButton", hintBtn);
            SetSerializedField(hud, "bombButton", bombBtn);
            SetSerializedField(hud, "restartButton", restartBtn);
            SetSerializedField(hud, "calloutRect", calloutRt);
            SetSerializedField(hud, "calloutText", calloutTxt);
            SetSerializedField(hud, "titleOverlayRoot", titleOverlay.gameObject);
            SetSerializedField(hud, "titlePlayBtnRect", tpRt);
            SetSerializedField(hud, "titlePlayButton", titlePlayBtn);
            SetSerializedField(hud, "titleBestText", titleBestTxt);
            SetSerializedField(hud, "titleSettingsButton", titleSettingsBtn);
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
            SetSerializedField(hud, "pauseTitleButton", pauseTitleBtn);
            SetSerializedField(hud, "gameOverModalRoot", overOverlay.gameObject);
            SetSerializedField(hud, "gameOverCardRect", overCard);
            SetSerializedField(hud, "finalScoreText", finalScore);
            SetSerializedField(hud, "finalBestText", finalBest);
            SetSerializedField(hud, "newRecordBadge", newRecBadge.gameObject);
            SetSerializedField(hud, "reviveButton", reviveBtn);
            SetSerializedField(hud, "playAgainButton", playAgainBtn);
        }

        /// <summary>
        /// Creates a chunky glossy 3D mobile pill button (dark bottom 3D lip + vibrant face + subtle top gloss bar).
        /// </summary>
        private static UnityEngine.UI.Button CreateGlossy3DButton(
            string name,
            Transform parent,
            Sprite roundedSprite,
            Color faceColor,
            Color lipColor,
            string labelText,
            float fontSize,
            Color textColor,
            out TextMeshProUGUI labelOut)
        {
            RectTransform lipRt = CreatePanel(name, parent, roundedSprite, lipColor);
            var lipImg = lipRt.GetComponent<UnityEngine.UI.Image>();
            lipImg.raycastTarget = true;

            RectTransform faceRt = CreatePanel("Face", lipRt, roundedSprite, faceColor);
            faceRt.anchorMin = Vector2.zero;
            faceRt.anchorMax = Vector2.one;
            faceRt.offsetMin = new Vector2(0f, 10f);
            faceRt.offsetMax = Vector2.zero;

            RectTransform glossRt = CreatePanel("Gloss", faceRt, roundedSprite, new Color(1f, 1f, 1f, 0.22f));
            glossRt.anchorMin = new Vector2(0.06f, 0.58f);
            glossRt.anchorMax = new Vector2(0.94f, 0.90f);
            glossRt.offsetMin = Vector2.zero;
            glossRt.offsetMax = Vector2.zero;

            var btn = lipRt.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = faceRt.GetComponent<UnityEngine.UI.Image>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
            colors.pressedColor = new Color(0.84f, 0.88f, 0.94f, 1f);
            colors.fadeDuration = 0.06f;
            btn.colors = colors;

            labelOut = CreateLabel("Label", faceRt, labelText, fontSize, FontStyles.Bold, textColor, TextAlignmentOptions.Center);
            StretchFull(labelOut.rectTransform);
            return btn;
        }

        private static UnityEngine.UI.Slider CreateStyledSlider(
            string name, Transform parent, Sprite roundedSprite, string caption, float yMin, float yMax, Color fillColor)
        {
            RectTransform row = CreateRect(name + "_Row", parent);
            row.anchorMin = new Vector2(0.06f, yMin);
            row.anchorMax = new Vector2(0.94f, yMax);
            row.offsetMin = Vector2.zero;
            row.offsetMax = Vector2.zero;

            TextMeshProUGUI lbl = CreateLabel("Label", row, caption, 24f, FontStyles.Bold, DominoPalette.CrispFrost, TextAlignmentOptions.Left);
            lbl.rectTransform.anchorMin = new Vector2(0f, 0f);
            lbl.rectTransform.anchorMax = new Vector2(0.36f, 1f);
            lbl.rectTransform.offsetMin = Vector2.zero;
            lbl.rectTransform.offsetMax = Vector2.zero;

            RectTransform sliderRt = CreateRect(name, row);
            sliderRt.anchorMin = new Vector2(0.38f, 0.20f);
            sliderRt.anchorMax = new Vector2(1f, 0.80f);
            sliderRt.offsetMin = Vector2.zero;
            sliderRt.offsetMax = Vector2.zero;

            var slider = sliderRt.gameObject.AddComponent<UnityEngine.UI.Slider>();
            slider.minValue = 0f; slider.maxValue = 1f; slider.value = 0.8f;

            RectTransform bg = CreatePanel("Background", sliderRt, roundedSprite, DominoPalette.Hex("#10173D"));
            StretchFull(bg);

            RectTransform fillArea = CreateRect("Fill Area", sliderRt);
            fillArea.anchorMin = Vector2.zero; fillArea.anchorMax = Vector2.one;
            fillArea.offsetMin = new Vector2(6f, 6f); fillArea.offsetMax = new Vector2(-6f, -6f);

            RectTransform fill = CreatePanel("Fill", fillArea, roundedSprite, fillColor);
            StretchFull(fill);

            RectTransform handleArea = CreateRect("Handle Slide Area", sliderRt);
            handleArea.anchorMin = Vector2.zero; handleArea.anchorMax = Vector2.one;
            handleArea.offsetMin = new Vector2(16f, 0f); handleArea.offsetMax = new Vector2(-16f, 0f);

            RectTransform handle = CreatePanel("Handle", handleArea, roundedSprite, Color.white);
            handle.sizeDelta = new Vector2(38f, 0f);
            var handleImg = handle.GetComponent<UnityEngine.UI.Image>();
            handleImg.raycastTarget = true;

            slider.fillRect = fill; slider.handleRect = handle; slider.targetGraphic = handleImg;
            return slider;
        }

        private static Sprite CreateOrLoadUiRoundedSprite()
        {
            const string path = "Assets/Sprites/ui_rounded_rect.png";
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null) return existing;

            Sprite runtime = ProceduralSprites.RoundedRect(128, 28, 100f);
            File.WriteAllBytes(path, runtime.texture.EncodeToPNG());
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
            File.WriteAllBytes(path, runtime.texture.EncodeToPNG());
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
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
            string name, Transform parent, string text, float fontSize, FontStyles style, Color color, TextAlignmentOptions align)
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

        private static void SetSerializedField(object target, string fieldName, object value)
        {
            if (target == null) return;
            FieldInfo fi = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (fi != null)
            {
                fi.SetValue(target, value);
                if (target is Object uo) EditorUtility.SetDirty(uo);
            }
        }
    }
}
