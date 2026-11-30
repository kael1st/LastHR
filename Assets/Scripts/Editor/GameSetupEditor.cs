#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.IO;
using System.Collections.Generic;

namespace FarmingSystem.Editor
{
    public static class GameSetupEditor
    {
        private const string MAIN_MENU_SCENE_PATH = "Assets/Scenes/MainMenu.unity";
        private const string GAMEPLAY_SCENE_PATH = "Assets/Scenes/SampleScene.unity";
        private const string SPRITES_PATH = "Assets/Sprites/Farming";
        private const string SCREENSHOTS_PATH = "Assets/Screenshots";

        [MenuItem("Last Harvest/Setup All (Menu, Cutscene, Quota, Build Settings)")]
        public static void SetupAll()
        {
            UIThemeGenerator.GenerateAll();
            SetupBuildSettings();
            SetupMainMenuScene();
            var gameplayScene = EditorSceneManager.OpenScene(GAMEPLAY_SCENE_PATH, OpenSceneMode.Single);
            FarmingSceneSetup.SetupScene();
            EditorSceneManager.SaveScene(gameplayScene, GAMEPLAY_SCENE_PATH);
            SetupGameplayScene();
            Debug.Log("<color=green><b>[Last Harvest] Complete setup finished successfully! Main Menu, Cutscene, Quota System, and Build Settings are ready.</b></color>");
        }

        public static void RunFullOverhaulAndTests()
        {
            SetupAll();
            QuotaAndMenuIntegrationTests.RunAllTests();
        }

        [InitializeOnLoadMethod]
        public static void SetPlayModeStartScene()
        {
            var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(MAIN_MENU_SCENE_PATH);
            if (sceneAsset != null)
            {
                EditorSceneManager.playModeStartScene = sceneAsset;
                Debug.Log("[Last Harvest] PlayModeStartScene configured: " + MAIN_MENU_SCENE_PATH);
            }
        }

        [MenuItem("Last Harvest/Configure Build Settings")]
        public static void SetupBuildSettings()
        {
            SetPlayModeStartScene();
            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(MAIN_MENU_SCENE_PATH, true),
                new EditorBuildSettingsScene(GAMEPLAY_SCENE_PATH, true)
            };

            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("[Last Harvest] Build Settings configured: [0] MainMenu, [1] SampleScene");
        }

        [MenuItem("Last Harvest/Setup Main Menu Scene")]
        public static void SetupMainMenuScene()
        {
            // Open or create MainMenu scene
            UnityEngine.SceneManagement.Scene menuScene;
            if (File.Exists(MAIN_MENU_SCENE_PATH))
            {
                menuScene = EditorSceneManager.OpenScene(MAIN_MENU_SCENE_PATH, OpenSceneMode.Single);
            }
            else
            {
                menuScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }

            Font defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (defaultFont == null) defaultFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

            Sprite shot1 = AssetDatabase.LoadAssetAtPath<Sprite>($"{SCREENSHOTS_PATH}/screenshot-20261014-152715.png");
            Sprite shot2 = AssetDatabase.LoadAssetAtPath<Sprite>($"{SCREENSHOTS_PATH}/screenshot-20261014-155733.png");
            Sprite shot3 = AssetDatabase.LoadAssetAtPath<Sprite>($"{SCREENSHOTS_PATH}/screenshot-20261014-200701.png");
            Sprite stallSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SPRITES_PATH}/vendor_stall.png");
            Sprite watchSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SPRITES_PATH}/pocket_watch.png");
            Sprite coinSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SPRITES_PATH}/coin_icon.png");

            Sprite animeCs1 = EnsureSpriteImport("Assets/Sprites/Cutscene/cutscene_1_arrival.png") ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Cutscene/cutscene_1_arrival.jpg");
            Sprite animeCs2 = EnsureSpriteImport("Assets/Sprites/Cutscene/cutscene_2_farming.png") ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Cutscene/cutscene_2_farming.jpg");
            Sprite animeCs3 = EnsureSpriteImport("Assets/Sprites/Cutscene/cutscene_3_merchant.png") ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Cutscene/cutscene_3_merchant.jpg");
            Sprite animeCs4 = EnsureSpriteImport("Assets/Sprites/Cutscene/cutscene_4_quota.png") ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Cutscene/cutscene_4_quota.jpg");

            Sprite menuKeyArt = EnsureSpriteImport("Assets/Sprites/Menu/main_menu_key_art.png");
            Sprite menuLogo = EnsureSpriteImport("Assets/Sprites/Menu/last_harvest_logo.png");
            Sprite roundedRect = EnsureNineSlicedSprite("Assets/Sprites/Menu/ui_rounded_rect.png", 16);
            Sprite roundedBorder = EnsureNineSlicedSprite("Assets/Sprites/Menu/ui_rounded_border.png", 16);

            // 1. Camera
            GameObject camObj = GameObject.Find("Main Camera");
            if (camObj == null)
            {
                camObj = new GameObject("Main Camera");
                var cam = camObj.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = 5f;
                cam.backgroundColor = new Color(0.04f, 0.05f, 0.08f, 1f);
                cam.clearFlags = CameraClearFlags.SolidColor;
                camObj.AddComponent<AudioListener>();
            }

            // 2. EventSystem
            if (Object.FindObjectOfType<EventSystem>() == null)
            {
                GameObject esObj = new GameObject("EventSystem");
                esObj.AddComponent<EventSystem>();
                esObj.AddComponent<StandaloneInputModule>();
            }

            // 3. Canvas
            GameObject canvasObj = GameObject.Find("MenuCanvas");
            if (canvasObj == null)
            {
                canvasObj = new GameObject("MenuCanvas");
                var c = canvasObj.AddComponent<Canvas>();
                c.renderMode = RenderMode.ScreenSpaceOverlay;
                var cs = canvasObj.AddComponent<CanvasScaler>();
                cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                cs.referenceResolution = new Vector2(1920, 1080);
                cs.matchWidthOrHeight = 0.5f;
                canvasObj.AddComponent<GraphicRaycaster>();
            }

            // Remove existing children if re-running
            while (canvasObj.transform.childCount > 0)
            {
                Object.DestroyImmediate(canvasObj.transform.GetChild(0).gameObject);
            }

            MainMenuController menuController = canvasObj.GetComponent<MainMenuController>();
            if (menuController == null) menuController = canvasObj.AddComponent<MainMenuController>();

            OpeningCutsceneController cutsceneController = canvasObj.GetComponent<OpeningCutsceneController>();
            if (cutsceneController == null) cutsceneController = canvasObj.AddComponent<OpeningCutsceneController>();

            // ── Background ──
            Sprite spPanelWood = UITheme.LoadRuntimeSprite("ui_panel_wood");
            Sprite spPanelParchment = UITheme.LoadRuntimeSprite("ui_panel_parchment");
            Sprite spPanelInset = UITheme.LoadRuntimeSprite("ui_panel_inset");
            Sprite spHeaderWood = UITheme.LoadRuntimeSprite("ui_header_wood");
            Sprite spLeafAccent = UITheme.LoadRuntimeSprite("ui_leaf_accent");

            GameObject bgObj = new GameObject("Background");
            bgObj.transform.SetParent(canvasObj.transform, false);
            var bgRT = bgObj.AddComponent<RectTransform>();
            bgRT.anchorMin = Vector2.zero; bgRT.anchorMax = Vector2.one;
            bgRT.offsetMin = bgRT.offsetMax = Vector2.zero;
            var bgImg = bgObj.AddComponent<Image>();
            if (menuKeyArt != null)
            {
                bgImg.sprite = menuKeyArt;
                bgImg.preserveAspect = false;
                bgImg.color = Color.white;
            }
            else if (shot3 != null)
            {
                bgImg.sprite = shot3;
                bgImg.color = new Color(0.55f, 0.48f, 0.40f, 0.92f);
            }
            else
            {
                bgImg.color = new Color(0.14f, 0.10f, 0.07f, 1f);
            }

            // Subtle warm atmospheric overlay
            GameObject vigObj = new GameObject("Vignette");
            vigObj.transform.SetParent(bgObj.transform, false);
            var vigRT = vigObj.AddComponent<RectTransform>();
            vigRT.anchorMin = Vector2.zero; vigRT.anchorMax = Vector2.one;
            vigRT.offsetMin = vigRT.offsetMax = Vector2.zero;
            var vigImg = vigObj.AddComponent<Image>();
            vigImg.color = menuKeyArt != null
                ? new Color(0.08f, 0.05f, 0.03f, 0.08f)
                : new Color(0.10f, 0.06f, 0.04f, 0.68f);

            // ── Main Menu Root Panel ──
            GameObject menuPanelObj = new GameObject("MenuRootPanel");
            menuPanelObj.transform.SetParent(canvasObj.transform, false);
            var mpRT = menuPanelObj.AddComponent<RectTransform>();
            mpRT.anchorMin = Vector2.zero; mpRT.anchorMax = Vector2.one;
            mpRT.offsetMin = mpRT.offsetMax = Vector2.zero;

            // Left Vertical Sidebar (inspired by clean dark indie sidebar layout)
            GameObject sidebarObj = new GameObject("SidebarPanel");
            sidebarObj.transform.SetParent(menuPanelObj.transform, false);
            var sbLeftRT = sidebarObj.AddComponent<RectTransform>();
            sbLeftRT.anchorMin = new Vector2(0f, 0f);
            sbLeftRT.anchorMax = new Vector2(0.30f, 1f);
            sbLeftRT.offsetMin = sbLeftRT.offsetMax = Vector2.zero;
            var sbLeftImg = sidebarObj.AddComponent<Image>();
            sbLeftImg.color = new Color(0.105f, 0.100f, 0.118f, 0.94f);

            // Subtle golden-amber accent hairline on right edge of sidebar
            GameObject accentLineObj = new GameObject("SidebarAccentLine");
            accentLineObj.transform.SetParent(sidebarObj.transform, false);
            var alRT = accentLineObj.AddComponent<RectTransform>();
            alRT.anchorMin = new Vector2(1f, 0f);
            alRT.anchorMax = new Vector2(1f, 1f);
            alRT.pivot = new Vector2(1f, 0.5f);
            alRT.anchoredPosition = Vector2.zero;
            alRT.sizeDelta = new Vector2(2f, 0f);
            var alImg = accentLineObj.AddComponent<Image>();
            alImg.color = new Color(0.86f, 0.64f, 0.24f, 0.45f);
            alImg.raycastTarget = false;

            // Creative "LAST HARVEST" Logo Image (or fallback text if missing)
            if (menuLogo != null)
            {
                GameObject logoObj = new GameObject("GameLogo");
                logoObj.transform.SetParent(sidebarObj.transform, false);
                var lRT = logoObj.AddComponent<RectTransform>();
                lRT.anchorMin = new Vector2(0.08f, 0.57f);
                lRT.anchorMax = new Vector2(0.92f, 0.93f);
                lRT.offsetMin = lRT.offsetMax = Vector2.zero;
                var lImg = logoObj.AddComponent<Image>();
                lImg.sprite = menuLogo;
                lImg.preserveAspect = true;
                lImg.raycastTarget = false;
            }
            else
            {
                GameObject titleObj = new GameObject("GameTitle");
                titleObj.transform.SetParent(sidebarObj.transform, false);
                var tRT = titleObj.AddComponent<RectTransform>();
                tRT.anchorMin = new Vector2(0.06f, 0.65f);
                tRT.anchorMax = new Vector2(0.94f, 0.90f);
                tRT.offsetMin = tRT.offsetMax = Vector2.zero;
                Text titleText = titleObj.AddComponent<Text>();
                titleText.font = defaultFont;
                titleText.fontSize = 54;
                titleText.fontStyle = FontStyle.Bold;
                titleText.alignment = TextAnchor.MiddleCenter;
                titleText.color = UITheme.HarvestGoldLight;
                titleText.text = "LAST\nHARVEST";
                UITheme.AddTextOutline(titleObj, 2.2f, 0.95f);
                UITheme.AddTextShadow(titleObj, 4f, -4f, 0.90f);
            }

            // Subtitle below logo
            GameObject subObj = new GameObject("Subtitle");
            subObj.transform.SetParent(sidebarObj.transform, false);
            var subRT = subObj.AddComponent<RectTransform>();
            subRT.anchorMin = new Vector2(0.08f, 0.50f);
            subRT.anchorMax = new Vector2(0.92f, 0.56f);
            subRT.offsetMin = subRT.offsetMax = Vector2.zero;
            Text subText = subObj.AddComponent<Text>();
            subText.font = defaultFont;
            subText.fontSize = 15;
            subText.fontStyle = FontStyle.Italic;
            subText.alignment = TextAnchor.MiddleCenter;
            subText.color = new Color(0.90f, 0.84f, 0.70f, 0.85f);
            subText.text = "A Survival Farming Story";
            UITheme.AddTextShadow(subObj, 1.5f, -1.5f, 0.85f);

            // Buttons Container inside Sidebar
            GameObject btnContainer = new GameObject("ButtonContainer");
            btnContainer.transform.SetParent(sidebarObj.transform, false);
            var bcRT = btnContainer.AddComponent<RectTransform>();
            bcRT.anchorMin = new Vector2(0.11f, 0.16f);
            bcRT.anchorMax = new Vector2(0.89f, 0.48f);
            bcRT.offsetMin = bcRT.offsetMax = Vector2.zero;

            var layout = btnContainer.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 14f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            Color normalBg = new Color(0.13f, 0.125f, 0.155f, 0.55f);
            Color hoverGoldBg = new Color(0.84f, 0.57f, 0.16f, 0.90f);
            Color normalBorder = new Color(0.62f, 0.58f, 0.52f, 0.35f);
            Color hoverBorder = new Color(1.0f, 0.85f, 0.45f, 0.95f);
            Color normalText = new Color(0.92f, 0.90f, 0.86f, 1f);
            Color hoverText = Color.white;

            Button startBtn = CreateSleekSidebarButton(btnContainer.transform, "StartButton", "— ✦   START GAME   ✦ —", roundedRect, roundedBorder, normalBg, hoverGoldBg, normalBorder, hoverBorder, normalText, hoverText, defaultFont, 56f, 17);
            Button settingsBtn = CreateSleekSidebarButton(btnContainer.transform, "SettingsButton", "◦   SETTINGS & CONTROLS   ◦", roundedRect, roundedBorder, normalBg, hoverGoldBg, normalBorder, hoverBorder, normalText, hoverText, defaultFont, 48f, 15);
            Button quitBtn = CreateSleekSidebarButton(btnContainer.transform, "QuitButton", "—   EXIT   —", roundedRect, roundedBorder, normalBg, hoverGoldBg, normalBorder, hoverBorder, normalText, hoverText, defaultFont, 48f, 15);

            // Version info footer inside Sidebar
            GameObject verObj = new GameObject("VersionFooter");
            verObj.transform.SetParent(sidebarObj.transform, false);
            var vRT = verObj.AddComponent<RectTransform>();
            vRT.anchorMin = new Vector2(0.06f, 0.02f);
            vRT.anchorMax = new Vector2(0.94f, 0.07f);
            vRT.offsetMin = vRT.offsetMax = Vector2.zero;
            Text verText = verObj.AddComponent<Text>();
            verText.font = defaultFont;
            verText.fontSize = 12;
            verText.alignment = TextAnchor.MiddleCenter;
            verText.color = new Color(0.68f, 0.64f, 0.58f, 0.80f);
            verText.text = "Last Harvest v1.2 — Quota Survival Edition";
            UITheme.AddTextShadow(verObj, 1f, -1f, 0.8f);

            // ── Settings Modal Panel (Main Menu Dark & Harvest Gold Style) ──
            GameObject settingsPanelObj = new GameObject("SettingsPanel");
            settingsPanelObj.transform.SetParent(canvasObj.transform, false);
            var spRT = settingsPanelObj.AddComponent<RectTransform>();
            spRT.anchorMin = Vector2.zero; spRT.anchorMax = Vector2.one;
            spRT.offsetMin = spRT.offsetMax = Vector2.zero;
            var spBackdrop = settingsPanelObj.AddComponent<Image>();
            spBackdrop.color = new Color(0.04f, 0.04f, 0.06f, 0.82f);

            var sBoxObj = new GameObject("SettingsBox");
            sBoxObj.transform.SetParent(settingsPanelObj.transform, false);
            var sbRT = sBoxObj.AddComponent<RectTransform>();
            sbRT.anchorMin = new Vector2(0.5f, 0.5f); sbRT.anchorMax = new Vector2(0.5f, 0.5f);
            sbRT.pivot = new Vector2(0.5f, 0.5f);
            sbRT.sizeDelta = new Vector2(650f, 540f);
            var sbImg = sBoxObj.AddComponent<Image>();
            UITheme.ApplySlicedSprite(sbImg, roundedRect, new Color(0.105f, 0.100f, 0.122f, 0.93f));

            // Rounded Gold Border on SettingsBox
            var sbBorderObj = new GameObject("Border");
            sbBorderObj.transform.SetParent(sBoxObj.transform, false);
            var sbbRT = sbBorderObj.AddComponent<RectTransform>();
            sbbRT.anchorMin = Vector2.zero; sbbRT.anchorMax = Vector2.one;
            sbbRT.offsetMin = sbbRT.offsetMax = Vector2.zero;
            var sbbImg = sbBorderObj.AddComponent<Image>();
            UITheme.ApplySlicedSprite(sbbImg, roundedBorder, new Color(0.86f, 0.64f, 0.24f, 0.55f));
            sbbImg.raycastTarget = false;

            // Settings Header
            var sHeadGO = new GameObject("Header");
            sHeadGO.transform.SetParent(sBoxObj.transform, false);
            var shRT = sHeadGO.AddComponent<RectTransform>();
            shRT.anchorMin = new Vector2(0f, 1f); shRT.anchorMax = new Vector2(1f, 1f);
            shRT.pivot = new Vector2(0.5f, 1f);
            shRT.anchoredPosition = new Vector2(0f, -10f);
            shRT.sizeDelta = new Vector2(-24f, 50f);
            var shImg = sHeadGO.AddComponent<Image>();
            UITheme.ApplySlicedSprite(shImg, roundedRect, new Color(0.16f, 0.15f, 0.19f, 0.85f));
            var shTxt = CreateText(sHeadGO.transform, "— ✦   SETTINGS & CONTROLS   ✦ —", Vector2.zero, Vector2.zero, defaultFont, 18, TextAnchor.MiddleCenter, new Color(0.95f, 0.78f, 0.36f, 1f), FontStyle.Bold);
            shTxt.rectTransform.anchorMin = Vector2.zero; shTxt.rectTransform.anchorMax = Vector2.one;
            shTxt.rectTransform.offsetMin = shTxt.rectTransform.offsetMax = Vector2.zero;
            UITheme.AddTextShadow(shTxt.gameObject, 1.5f, -1.5f, 0.85f);

            // Header bottom hairline
            var shLineGO = new GameObject("HeaderAccent");
            shLineGO.transform.SetParent(sHeadGO.transform, false);
            var shlRT = shLineGO.AddComponent<RectTransform>();
            shlRT.anchorMin = new Vector2(0.06f, 0f); shlRT.anchorMax = new Vector2(0.94f, 0f);
            shlRT.pivot = new Vector2(0.5f, 0f);
            shlRT.sizeDelta = new Vector2(0f, 1.5f);
            var shlImg = shLineGO.AddComponent<Image>();
            shlImg.color = new Color(0.86f, 0.64f, 0.24f, 0.45f);
            shlImg.raycastTarget = false;

            // Volume Row
            var volLabel = CreateText(sBoxObj.transform, "Master Volume", new Vector2(44f, -88f), new Vector2(165f, 26f), defaultFont, 14, TextAnchor.MiddleLeft, new Color(0.92f, 0.90f, 0.86f, 1f), FontStyle.Bold);
            UITheme.AddTextShadow(volLabel.gameObject);
            Slider volSlider = CreateSleekSlider(sBoxObj.transform, new Vector2(220f, -88f), new Vector2(250f, 22f), roundedRect);
            Text volTxt = CreateText(sBoxObj.transform, "100%", new Vector2(486f, -88f), new Vector2(80f, 26f), defaultFont, 14, TextAnchor.MiddleLeft, new Color(0.95f, 0.78f, 0.36f, 1f), FontStyle.Bold);
            UITheme.AddTextShadow(volTxt.gameObject);

            // Fullscreen Row
            var fsLabel = CreateText(sBoxObj.transform, "Fullscreen Mode", new Vector2(44f, -132f), new Vector2(165f, 26f), defaultFont, 14, TextAnchor.MiddleLeft, new Color(0.92f, 0.90f, 0.86f, 1f), FontStyle.Bold);
            UITheme.AddTextShadow(fsLabel.gameObject);
            Toggle fsToggle = CreateSleekToggle(sBoxObj.transform, new Vector2(220f, -130f), new Vector2(28f, 28f), roundedRect, roundedBorder);

            // Controls Guide Card (Sleek Dark Translucent Card)
            var ctrlCardGO = new GameObject("ControlsCard");
            ctrlCardGO.transform.SetParent(sBoxObj.transform, false);
            var ccRT = ctrlCardGO.AddComponent<RectTransform>();
            ccRT.anchorMin = new Vector2(0.5f, 0.5f); ccRT.anchorMax = new Vector2(0.5f, 0.5f);
            ccRT.pivot = new Vector2(0.5f, 0.5f);
            ccRT.anchoredPosition = new Vector2(0f, -38f);
            ccRT.sizeDelta = new Vector2(566f, 218f);
            var ccImg = ctrlCardGO.AddComponent<Image>();
            UITheme.ApplySlicedSprite(ccImg, roundedRect, new Color(0.07f, 0.068f, 0.085f, 0.72f));

            var ccBorderObj = new GameObject("Border");
            ccBorderObj.transform.SetParent(ctrlCardGO.transform, false);
            var ccbRT = ccBorderObj.AddComponent<RectTransform>();
            ccbRT.anchorMin = Vector2.zero; ccbRT.anchorMax = Vector2.one;
            ccbRT.offsetMin = ccbRT.offsetMax = Vector2.zero;
            var ccbImg = ccBorderObj.AddComponent<Image>();
            UITheme.ApplySlicedSprite(ccbImg, roundedBorder, new Color(0.55f, 0.52f, 0.48f, 0.35f));
            ccbImg.raycastTarget = false;

            var guideTxt = CreateText(ctrlCardGO.transform,
                "<color=#F2C75C><b>HOW TO PLAY & SURVIVE</b></color>\n\n" +
                "<color=#F2C75C>• <b>WASD / Arrows</b></color>  —  Move Farmer\n" +
                "<color=#F2C75C>• <b>1 - 9 / Scroll</b></color>  —  Select Tool or Seed from Hotbar\n" +
                "<color=#F2C75C>• <b>Left Click</b></color>  —  Till soil (Hoe), Water crops, Plant seeds, Shovel\n" +
                "<color=#F2C75C>• <b>[E]</b></color>  —  Talk to Shopkeeper Clara (Buy seeds / Sell crops) & Villagers\n" +
                "<color=#F2C75C>• <b>[T] / Bed</b></color>  —  Sleep & advance to next day (after 7:00 PM)\n" +
                "<color=#F2C75C>• <b>Pocket Watch</b></color>  —  Rewind time back to yesterday\n" +
                "<color=#F2C75C>• <b>Daily Quota</b></color>  —  Deliver coins before the deadline to keep your farm!",
                Vector2.zero, Vector2.zero, defaultFont, 12, TextAnchor.UpperLeft, new Color(0.90f, 0.88f, 0.84f, 1f)
            );
            guideTxt.lineSpacing = 1.28f;
            guideTxt.rectTransform.anchorMin = Vector2.zero; guideTxt.rectTransform.anchorMax = Vector2.one;
            guideTxt.rectTransform.offsetMin = new Vector2(20f, 14f);
            guideTxt.rectTransform.offsetMax = new Vector2(-20f, -14f);

            // Settings Close Button (Sleek Rounded with Hover Effect)
            Button settingsCloseBtn = CreateSleekSidebarButton(sBoxObj.transform, "CloseBtn", "—   BACK TO MENU   —", roundedRect, roundedBorder, normalBg, hoverGoldBg, normalBorder, hoverBorder, normalText, hoverText, defaultFont, 46f, 15);
            var scbRT = settingsCloseBtn.GetComponent<RectTransform>();
            scbRT.anchorMin = new Vector2(0.5f, 0f); scbRT.anchorMax = new Vector2(0.5f, 0f);
            scbRT.pivot = new Vector2(0.5f, 0f);
            scbRT.anchoredPosition = new Vector2(0f, 22f);
            scbRT.sizeDelta = new Vector2(240f, 46f);

            settingsPanelObj.SetActive(false);

            // ── Opening Cutscene Panel (Main Menu Dark & Harvest Gold Motion-Comic Style) ──
            GameObject cutscenePanelObj = new GameObject("OpeningCutscenePanel");
            cutscenePanelObj.transform.SetParent(canvasObj.transform, false);
            var cpRT = cutscenePanelObj.AddComponent<RectTransform>();
            cpRT.anchorMin = Vector2.zero; cpRT.anchorMax = Vector2.one;
            cpRT.offsetMin = cpRT.offsetMax = Vector2.zero;
            var cpBg = cutscenePanelObj.AddComponent<Image>();
            cpBg.color = new Color(0.045f, 0.042f, 0.058f, 0.96f);

            CanvasGroup csCG = cutscenePanelObj.AddComponent<CanvasGroup>();

            // Slide Frame Box (Matches Main Menu SettingsBox dark translucent rounded card)
            var csBoxObj = new GameObject("SlideCard");
            csBoxObj.transform.SetParent(cutscenePanelObj.transform, false);
            var csbRT = csBoxObj.AddComponent<RectTransform>();
            csbRT.anchorMin = new Vector2(0.5f, 0.5f); csbRT.anchorMax = new Vector2(0.5f, 0.5f);
            csbRT.pivot = new Vector2(0.5f, 0.5f);
            csbRT.sizeDelta = new Vector2(1060f, 700f);
            var csbImg = csBoxObj.AddComponent<Image>();
            UITheme.ApplySlicedSprite(csbImg, roundedRect, new Color(0.105f, 0.100f, 0.122f, 0.94f));
            var csCardCG = csBoxObj.AddComponent<CanvasGroup>();

            // Rounded Gold Border on SlideCard
            var csBorderObj = new GameObject("Border");
            csBorderObj.transform.SetParent(csBoxObj.transform, false);
            var csbrRT = csBorderObj.AddComponent<RectTransform>();
            csbrRT.anchorMin = Vector2.zero; csbrRT.anchorMax = Vector2.one;
            csbrRT.offsetMin = csbrRT.offsetMax = Vector2.zero;
            var csbrImg = csBorderObj.AddComponent<Image>();
            UITheme.ApplySlicedSprite(csbrImg, roundedBorder, new Color(0.86f, 0.64f, 0.24f, 0.58f));
            csbrImg.raycastTarget = false;

            // Comic Panel Viewport (clipped with RectMask2D for smooth Ken Burns pan/zoom)
            var imgFrameGO = new GameObject("SlideImageFrame");
            imgFrameGO.transform.SetParent(csBoxObj.transform, false);
            var ifRT = imgFrameGO.AddComponent<RectTransform>();
            ifRT.anchorMin = new Vector2(0.5f, 1f); ifRT.anchorMax = new Vector2(0.5f, 1f);
            ifRT.pivot = new Vector2(0.5f, 1f);
            ifRT.anchoredPosition = new Vector2(0f, -20f);
            ifRT.sizeDelta = new Vector2(1008f, 430f);
            var ifImg = imgFrameGO.AddComponent<Image>();
            UITheme.ApplySlicedSprite(ifImg, roundedRect, new Color(0.05f, 0.048f, 0.065f, 1f));
            imgFrameGO.AddComponent<RectMask2D>();

            // Graphic / Illustration Display (oversized slightly for Ken Burns pan & zoom)
            var imgGO = new GameObject("SlideImage");
            imgGO.transform.SetParent(imgFrameGO.transform, false);
            var iRT = imgGO.AddComponent<RectTransform>();
            iRT.anchorMin = new Vector2(0.5f, 0.5f); iRT.anchorMax = new Vector2(0.5f, 0.5f);
            iRT.pivot = new Vector2(0.5f, 0.5f);
            iRT.anchoredPosition = Vector2.zero;
            iRT.sizeDelta = new Vector2(1008f, 567f); // 16:9 inside clipped 1008x430 comic frame
            Image csImg = imgGO.AddComponent<Image>();
            csImg.preserveAspect = true;
            if (animeCs1 != null) csImg.sprite = animeCs1;
            else if (shot1 != null) csImg.sprite = shot1;

            // Comic Impact Flash Overlay inside Frame
            var flashGO = new GameObject("FlashOverlay");
            flashGO.transform.SetParent(imgFrameGO.transform, false);
            var flRT = flashGO.AddComponent<RectTransform>();
            flRT.anchorMin = Vector2.zero; flRT.anchorMax = Vector2.one;
            flRT.offsetMin = flRT.offsetMax = Vector2.zero;
            var flashImg = flashGO.AddComponent<Image>();
            flashImg.color = new Color(1f, 0.96f, 0.85f, 0f);
            flashImg.raycastTarget = false;

            // Crisp Comic Panel Border Overlay on Frame
            var imgBorderGO = new GameObject("FrameBorder");
            imgBorderGO.transform.SetParent(imgFrameGO.transform, false);
            var ibRT = imgBorderGO.AddComponent<RectTransform>();
            ibRT.anchorMin = Vector2.zero; ibRT.anchorMax = Vector2.one;
            ibRT.offsetMin = ibRT.offsetMax = Vector2.zero;
            var ibImg = imgBorderGO.AddComponent<Image>();
            UITheme.ApplySlicedSprite(ibImg, roundedBorder, new Color(0.86f, 0.64f, 0.24f, 0.72f));
            ibImg.raycastTarget = false;

            // Sleek Top-Left Scene Badge inside Comic Panel
            var badgeGO = new GameObject("ChapterBadge");
            badgeGO.transform.SetParent(imgFrameGO.transform, false);
            var bgdRT = badgeGO.AddComponent<RectTransform>();
            bgdRT.anchorMin = new Vector2(0f, 1f); bgdRT.anchorMax = new Vector2(0f, 1f);
            bgdRT.pivot = new Vector2(0f, 1f);
            bgdRT.anchoredPosition = new Vector2(14f, -12f);
            bgdRT.sizeDelta = new Vector2(236f, 28f);
            var bgdImg = badgeGO.AddComponent<Image>();
            UITheme.ApplySlicedSprite(bgdImg, roundedRect, new Color(0.08f, 0.075f, 0.095f, 0.84f));
            var badgeBorder = new GameObject("Border");
            badgeBorder.transform.SetParent(badgeGO.transform, false);
            var bbRT = badgeBorder.AddComponent<RectTransform>();
            bbRT.anchorMin = Vector2.zero; bbRT.anchorMax = Vector2.one;
            bbRT.offsetMin = bbRT.offsetMax = Vector2.zero;
            var bbImg = badgeBorder.AddComponent<Image>();
            UITheme.ApplySlicedSprite(bbImg, roundedBorder, new Color(0.86f, 0.64f, 0.24f, 0.55f));
            bbImg.raycastTarget = false;
            var csBadgeText = CreateText(badgeGO.transform, "SCENE 01  •  WILLOWBROOK", Vector2.zero, Vector2.zero, defaultFont, 11, TextAnchor.MiddleCenter, new Color(0.95f, 0.78f, 0.36f, 1f), FontStyle.Bold);
            csBadgeText.rectTransform.anchorMin = Vector2.zero; csBadgeText.rectTransform.anchorMax = Vector2.one;
            csBadgeText.rectTransform.offsetMin = csBadgeText.rectTransform.offsetMax = Vector2.zero;

            // Narrative Caption Container
            var captionContainer = new GameObject("CaptionArea");
            captionContainer.transform.SetParent(csBoxObj.transform, false);
            var capRT = captionContainer.AddComponent<RectTransform>();
            capRT.anchorMin = new Vector2(0f, 0f); capRT.anchorMax = new Vector2(1f, 0f);
            capRT.pivot = new Vector2(0.5f, 0f);
            capRT.anchoredPosition = new Vector2(0f, 76f);
            capRT.sizeDelta = new Vector2(-52f, 162f);

            // Slide Title Text (Harvest Gold)
            var csTitleText = CreateText(captionContainer.transform, "WELCOME TO WILLOWBROOK", new Vector2(0f, -4f), new Vector2(960f, 32f), defaultFont, 21, TextAnchor.MiddleLeft, new Color(0.95f, 0.78f, 0.36f, 1f), FontStyle.Bold);
            UITheme.AddTextShadow(csTitleText.gameObject, 1.5f, -1.5f, 0.85f);

            // Animated Gold Accent Hairline below Title
            var titleLineGO = new GameObject("TitleAccentLine");
            titleLineGO.transform.SetParent(captionContainer.transform, false);
            var tlRT = titleLineGO.AddComponent<RectTransform>();
            tlRT.anchorMin = new Vector2(0f, 1f); tlRT.anchorMax = new Vector2(1f, 1f);
            tlRT.pivot = new Vector2(0f, 1f);
            tlRT.anchoredPosition = new Vector2(0f, -40f);
            tlRT.sizeDelta = new Vector2(0f, 1.5f);
            var tlImg = titleLineGO.AddComponent<Image>();
            tlImg.color = new Color(0.86f, 0.64f, 0.24f, 0.55f);
            tlImg.raycastTarget = false;

            // Narrative Story Card (Dark Inset Card matching Settings ControlsCard)
            var narrCardGO = new GameObject("NarrativeCard");
            narrCardGO.transform.SetParent(captionContainer.transform, false);
            var ncRT = narrCardGO.AddComponent<RectTransform>();
            ncRT.anchorMin = new Vector2(0f, 0f); ncRT.anchorMax = new Vector2(1f, 1f);
            ncRT.offsetMin = new Vector2(0f, 0f);
            ncRT.offsetMax = new Vector2(0f, -50f);
            var ncImg = narrCardGO.AddComponent<Image>();
            UITheme.ApplySlicedSprite(ncImg, roundedRect, new Color(0.07f, 0.068f, 0.085f, 0.72f));
            var ncCG = narrCardGO.AddComponent<CanvasGroup>();

            var ncBorderObj = new GameObject("Border");
            ncBorderObj.transform.SetParent(narrCardGO.transform, false);
            var ncbRT = ncBorderObj.AddComponent<RectTransform>();
            ncbRT.anchorMin = Vector2.zero; ncbRT.anchorMax = Vector2.one;
            ncbRT.offsetMin = ncbRT.offsetMax = Vector2.zero;
            var ncbImg = ncBorderObj.AddComponent<Image>();
            UITheme.ApplySlicedSprite(ncbImg, roundedBorder, new Color(0.55f, 0.52f, 0.48f, 0.30f));
            ncbImg.raycastTarget = false;

            // Narrative Story Text
            var csNarrativeText = CreateText(narrCardGO.transform, "You arrive at Willowbrook...", Vector2.zero, Vector2.zero, defaultFont, 16, TextAnchor.UpperLeft, new Color(0.92f, 0.90f, 0.86f, 1f));
            csNarrativeText.lineSpacing = 1.35f;
            csNarrativeText.rectTransform.anchorMin = Vector2.zero; csNarrativeText.rectTransform.anchorMax = Vector2.one;
            csNarrativeText.rectTransform.offsetMin = new Vector2(18f, 12f);
            csNarrativeText.rectTransform.offsetMax = new Vector2(-18f, -12f);
            UITheme.AddTextShadow(csNarrativeText.gameObject, 1f, -1f, 0.75f);

            // Slide Counter Text (Bottom Left)
            var csCounterText = CreateText(csBoxObj.transform, "1 / 4", new Vector2(28f, -648f), new Vector2(90f, 32f), defaultFont, 14, TextAnchor.MiddleLeft, new Color(0.95f, 0.78f, 0.36f, 1f), FontStyle.Bold);
            UITheme.AddTextShadow(csCounterText.gameObject, 1f, -1f, 0.8f);

            // Subtle Keyboard Hint (Bottom Center-Left)
            var csHintText = CreateText(csBoxObj.transform, "[SPACE / ENTER] Continue   •   [ESC] Skip", new Vector2(115f, -648f), new Vector2(420f, 32f), defaultFont, 12, TextAnchor.MiddleLeft, new Color(0.68f, 0.64f, 0.58f, 0.82f));

            // Next Slide Button (Main Menu Sleek Button Style)
            Button csNextBtn = CreateSleekSidebarButton(csBoxObj.transform, "NextBtn", "CONTINUE  →", roundedRect, roundedBorder, normalBg, hoverGoldBg, normalBorder, hoverBorder, normalText, hoverText, defaultFont, 46f, 15);
            var nRT = csNextBtn.GetComponent<RectTransform>();
            nRT.anchorMin = new Vector2(1f, 0f); nRT.anchorMax = new Vector2(1f, 0f);
            nRT.pivot = new Vector2(1f, 0f);
            nRT.anchoredPosition = new Vector2(-26f, 20f);
            nRT.sizeDelta = new Vector2(260f, 46f);
            Text csNextBtnText = csNextBtn.GetComponentInChildren<Text>();

            // Skip Button (Top Right - Main Menu Sleek Button Style)
            Button csSkipBtn = CreateSleekSidebarButton(cutscenePanelObj.transform, "SkipBtn", "SKIP  ⏭", roundedRect, roundedBorder, normalBg, hoverGoldBg, normalBorder, hoverBorder, normalText, hoverText, defaultFont, 42f, 14);
            var skRT = csSkipBtn.GetComponent<RectTransform>();
            skRT.anchorMin = new Vector2(1f, 1f); skRT.anchorMax = new Vector2(1f, 1f);
            skRT.pivot = new Vector2(1f, 1f);
            skRT.anchoredPosition = new Vector2(-36f, -26f);
            skRT.sizeDelta = new Vector2(140f, 42f);

            cutscenePanelObj.SetActive(false);

            // Fullscreen Start-Game Transition Flash Overlay (above menu & cutscene)
            GameObject transFlashObj = new GameObject("TransitionFlashOverlay");
            transFlashObj.transform.SetParent(canvasObj.transform, false);
            var tfRT = transFlashObj.AddComponent<RectTransform>();
            tfRT.anchorMin = Vector2.zero; tfRT.anchorMax = Vector2.one;
            tfRT.offsetMin = tfRT.offsetMax = Vector2.zero;
            var transFlashImg = transFlashObj.AddComponent<Image>();
            transFlashImg.color = new Color(1f, 0.94f, 0.78f, 0f);
            transFlashImg.raycastTarget = false;
            transFlashObj.SetActive(false);

            // Wire MainMenuController SerializedObject
            SerializedObject mcSo = new SerializedObject(menuController);
            mcSo.FindProperty("menuRootPanel").objectReferenceValue = menuPanelObj;
            mcSo.FindProperty("settingsPanel").objectReferenceValue = settingsPanelObj;
            mcSo.FindProperty("cutsceneController").objectReferenceValue = cutsceneController;
            mcSo.FindProperty("transitionFlashOverlay").objectReferenceValue = transFlashImg;
            mcSo.FindProperty("startButton").objectReferenceValue = startBtn;
            mcSo.FindProperty("settingsButton").objectReferenceValue = settingsBtn;
            mcSo.FindProperty("quitButton").objectReferenceValue = quitBtn;
            mcSo.FindProperty("masterVolumeSlider").objectReferenceValue = volSlider;
            mcSo.FindProperty("masterVolumeText").objectReferenceValue = volTxt;
            mcSo.FindProperty("fullscreenToggle").objectReferenceValue = fsToggle;
            mcSo.FindProperty("settingsCloseButton").objectReferenceValue = settingsCloseBtn;
            mcSo.ApplyModifiedProperties();

            // Wire OpeningCutsceneController SerializedObject
            SerializedObject ccSo = new SerializedObject(cutsceneController);
            ccSo.FindProperty("targetGameplayScene").stringValue = "SampleScene";
            ccSo.FindProperty("cutsceneRoot").objectReferenceValue = cutscenePanelObj;
            ccSo.FindProperty("contentCanvasGroup").objectReferenceValue = csCG;
            ccSo.FindProperty("slideImage").objectReferenceValue = csImg;
            ccSo.FindProperty("titleText").objectReferenceValue = csTitleText;
            ccSo.FindProperty("narrativeText").objectReferenceValue = csNarrativeText;
            ccSo.FindProperty("slideCounterText").objectReferenceValue = csCounterText;
            ccSo.FindProperty("nextButton").objectReferenceValue = csNextBtn;
            ccSo.FindProperty("nextButtonText").objectReferenceValue = csNextBtnText;
            ccSo.FindProperty("skipButton").objectReferenceValue = csSkipBtn;
            ccSo.FindProperty("slideCardRect").objectReferenceValue = csbRT;
            ccSo.FindProperty("slideCardCanvasGroup").objectReferenceValue = csCardCG;
            ccSo.FindProperty("slideImageRect").objectReferenceValue = iRT;
            ccSo.FindProperty("flashOverlay").objectReferenceValue = flashImg;
            ccSo.FindProperty("titleRect").objectReferenceValue = csTitleText.rectTransform;
            ccSo.FindProperty("titleAccentLine").objectReferenceValue = tlRT;
            ccSo.FindProperty("narrativeCanvasGroup").objectReferenceValue = ncCG;
            ccSo.FindProperty("chapterBadgeText").objectReferenceValue = csBadgeText;
            ccSo.FindProperty("fadeDuration").floatValue = 0.25f;
            ccSo.FindProperty("kenBurnsDuration").floatValue = 10f;
            ccSo.FindProperty("typewriterCharsPerSec").floatValue = 70f;

            // Configure Narrative Slides
            SerializedProperty slidesProp = ccSo.FindProperty("slides");
            slidesProp.ClearArray();

            var slideDefs = new[]
            {
                new { Title = "WELCOME TO WILLOWBROOK", Text = "You arrive at Willowbrook, a quiet borderland village, to claim a modest cottage and an empty plot of farmland. This land is now your sole responsibility — and your new home.", Graphic = animeCs1 != null ? animeCs1 : shot1 },
                new { Title = "EXPLORE & CULTIVATE", Text = "Your field begins completely bare. Meet your neighbors, visit Clara's General Store to acquire your first seeds, till the soil, and nurture your crops through every morning.", Graphic = animeCs2 != null ? animeCs2 : shot2 },
                new { Title = "THE VILLAGE MARKET", Text = "The Merchant in Willowbrook Square buys freshly harvested crops for gold and rotates rare seed stock. Speak with villagers and check the Notice Board to uncover every opportunity.", Graphic = animeCs3 != null ? animeCs3 : stallSprite },
                new { Title = "THE SYNDICATE'S QUOTA & FORECLOSURE", Text = "Peace here comes at a price. The Agricultural Syndicate demands steeper tribute quotas on strict deadlines. Fail to deliver the required gold before time expires, and your farm will be seized forever.", Graphic = animeCs4 != null ? animeCs4 : watchSprite }
            };

            for (int i = 0; i < slideDefs.Length; i++)
            {
                slidesProp.InsertArrayElementAtIndex(i);
                var elem = slidesProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("title").stringValue = slideDefs[i].Title;
                elem.FindPropertyRelative("narrative").stringValue = slideDefs[i].Text;
                elem.FindPropertyRelative("slideGraphic").objectReferenceValue = slideDefs[i].Graphic;
            }
            ccSo.ApplyModifiedProperties();

            // Save Main Menu Scene
            EditorSceneManager.MarkSceneDirty(menuScene);
            EditorSceneManager.SaveScene(menuScene, MAIN_MENU_SCENE_PATH);
            Debug.Log("<color=green>[Last Harvest] Main Menu & Opening Cutscene scene created and saved successfully!</color>");
        }

        [MenuItem("Last Harvest/Setup Quota in Gameplay Scene")]
        public static void SetupGameplayScene()
        {
            var gameplayScene = EditorSceneManager.OpenScene(GAMEPLAY_SCENE_PATH, OpenSceneMode.Single);

            // 1. Ensure QuotaManager GameObject in root
            GameObject qmObj = GameObject.Find("QuotaManager");
            if (qmObj == null)
            {
                qmObj = new GameObject("QuotaManager");
            }

            QuotaManager qm = qmObj.GetComponent<QuotaManager>();
            if (qm == null) qm = qmObj.AddComponent<QuotaManager>();

            if (qmObj.GetComponent<Chapter1ProgressionManager>() == null)
                qmObj.AddComponent<Chapter1ProgressionManager>();

            // 2. Ensure Canvas has QuotaHUD and QuotaFailureUI
            GameObject canvasObj = GameObject.Find("FarmingCanvas");
            if (canvasObj == null)
            {
                Debug.LogError("[Last Harvest] FarmingCanvas not found in SampleScene!");
                return;
            }

            QuotaHUD hud = canvasObj.GetComponent<QuotaHUD>();
            if (hud == null) hud = canvasObj.AddComponent<QuotaHUD>();
            hud.BuildHUD();

            if (canvasObj.GetComponent<Chapter1ObjectiveHUD>() == null)
                canvasObj.AddComponent<Chapter1ObjectiveHUD>();

            QuotaFailureUI failureUI = canvasObj.GetComponent<QuotaFailureUI>();
            if (failureUI == null) failureUI = canvasObj.AddComponent<QuotaFailureUI>();
            failureUI.BuildFailureUI();

            VictoryCutsceneUI victoryUI = canvasObj.GetComponent<VictoryCutsceneUI>();
            if (victoryUI == null) victoryUI = canvasObj.AddComponent<VictoryCutsceneUI>();
            Sprite playerIdleSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Character/player_idle_down.png");
            Sprite vic1 = EnsureSpriteImport("Assets/Sprites/Cutscene/victory_1_freedom.png") ?? EnsureSpriteImport("Assets/Sprites/Cutscene/victory_1_freedom.jpg");
            Sprite vic2 = EnsureSpriteImport("Assets/Sprites/Cutscene/victory_2_feast.png") ?? EnsureSpriteImport("Assets/Sprites/Cutscene/victory_2_feast.jpg");
            Sprite vic3 = EnsureSpriteImport("Assets/Sprites/Cutscene/victory_3_happy_life.png") ?? EnsureSpriteImport("Assets/Sprites/Cutscene/victory_3_happy_life.jpg");
            victoryUI.SetSlideGraphics(new Sprite[] { vic1, vic2, vic3 });
            if (playerIdleSprite != null)
            {
                var vso = new SerializedObject(victoryUI);
                var pProp = vso.FindProperty("playerSprite");
                if (pProp != null)
                {
                    pProp.objectReferenceValue = playerIdleSprite;
                    vso.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            victoryUI.BuildVictoryUI();

            EditorSceneManager.MarkSceneDirty(gameplayScene);
            EditorSceneManager.SaveScene(gameplayScene, GAMEPLAY_SCENE_PATH);
            Debug.Log("<color=green>[Last Harvest] QuotaManager, QuotaHUD, QuotaFailureUI, and VictoryCutsceneUI configured and saved in SampleScene!</color>");
        }

        // ── Helper UI Construction Utilities ──

        private static void AddCornerLeaf(Transform parent, string name, Sprite leafSprite, Vector2 anchor, Vector2 pos, float size, float rotationZ)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(size, size);
            rt.localRotation = Quaternion.Euler(0f, 0f, rotationZ);
            var img = go.AddComponent<Image>();
            img.sprite = leafSprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
        }

        private static Button CreateMenuButton(Transform parent, string name, string label, Color bgColor, Font font, float height)
        {
            var btnGO = new GameObject(name);
            btnGO.transform.SetParent(parent, false);
            var rt = btnGO.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(320f, height);
            var img = btnGO.AddComponent<Image>();
            Sprite btnSprite = UITheme.LoadRuntimeSprite("ui_button_chunky");
            UITheme.ApplySlicedSprite(img, btnSprite, bgColor);
            var btn = btnGO.AddComponent<Button>();
            btn.targetGraphic = img;
            UITheme.ConfigureButtonTransitions(btn, bgColor);

            var shadow = btnGO.AddComponent<Shadow>();
            shadow.effectColor = new Color(UITheme.DarkEspresso.r, UITheme.DarkEspresso.g, UITheme.DarkEspresso.b, 0.65f);
            shadow.effectDistance = new Vector2(0f, -3f);

            var txtGO = new GameObject("Text");
            txtGO.transform.SetParent(btnGO.transform, false);
            var txtRT = txtGO.AddComponent<RectTransform>();
            txtRT.anchorMin = Vector2.zero; txtRT.anchorMax = Vector2.one;
            txtRT.offsetMin = new Vector2(8f, 3f); txtRT.offsetMax = new Vector2(-8f, -1f);
            var txt = txtGO.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = 16;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = UITheme.ParchmentCream;
            txt.text = label;
            UITheme.AddTextShadow(txtGO, 1.5f, -1.5f, 0.85f);

            return btn;
        }

        private static Sprite EnsureSpriteImport(string assetPath)
        {
            if (!File.Exists(assetPath)) return null;
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static Sprite EnsureNineSlicedSprite(string assetPath, int border)
        {
            if (!File.Exists(assetPath)) return null;
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                bool changed = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.mipmapEnabled = false;
                    changed = true;
                }
                Vector4 targetBorder = new Vector4(border, border, border, border);
                if (importer.spriteBorder != targetBorder)
                {
                    importer.spriteBorder = targetBorder;
                    changed = true;
                }
                if (changed) importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static Button CreateSleekSidebarButton(
            Transform parent,
            string name,
            string label,
            Sprite fillSprite,
            Sprite borderSprite,
            Color normalBg,
            Color hoverBg,
            Color normalBorder,
            Color hoverBorder,
            Color normalText,
            Color hoverText,
            Font font,
            float height,
            int fontSize)
        {
            var btnGO = new GameObject(name);
            btnGO.transform.SetParent(parent, false);
            var rt = btnGO.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(360f, height);

            var img = btnGO.AddComponent<Image>();
            if (fillSprite != null)
                UITheme.ApplySlicedSprite(img, fillSprite, normalBg);
            else
                img.color = normalBg;

            var borderGO = new GameObject("Border");
            borderGO.transform.SetParent(btnGO.transform, false);
            var bRT = borderGO.AddComponent<RectTransform>();
            bRT.anchorMin = Vector2.zero; bRT.anchorMax = Vector2.one;
            bRT.offsetMin = bRT.offsetMax = Vector2.zero;
            var borderImg = borderGO.AddComponent<Image>();
            if (borderSprite != null)
                UITheme.ApplySlicedSprite(borderImg, borderSprite, normalBorder);
            else
                borderImg.color = normalBorder;
            borderImg.raycastTarget = false;

            var shadow = btnGO.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
            shadow.effectDistance = new Vector2(0f, -3f);

            var btn = btnGO.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.None;

            var txtGO = new GameObject("Text");
            txtGO.transform.SetParent(btnGO.transform, false);
            var txtRT = txtGO.AddComponent<RectTransform>();
            txtRT.anchorMin = Vector2.zero; txtRT.anchorMax = Vector2.one;
            txtRT.offsetMin = new Vector2(10f, 2f); txtRT.offsetMax = new Vector2(-10f, -2f);
            var txt = txtGO.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = normalText;
            txt.text = label;
            UITheme.AddTextShadow(txtGO, 1.5f, -1.5f, 0.85f);

            var hoverFx = btnGO.AddComponent<MenuButtonHoverEffect>();
            hoverFx.Configure(img, borderImg, txt, normalBg, hoverBg, normalBorder, hoverBorder, normalText, hoverText);

            return btn;
        }

        private static Slider CreateSleekSlider(Transform parent, Vector2 pos, Vector2 size, Sprite roundedSprite)
        {
            var sGO = new GameObject("Slider");
            sGO.transform.SetParent(parent, false);
            var sRT = sGO.AddComponent<RectTransform>();
            sRT.anchorMin = new Vector2(0f, 1f); sRT.anchorMax = new Vector2(0f, 1f);
            sRT.pivot = new Vector2(0f, 1f);
            sRT.anchoredPosition = pos;
            sRT.sizeDelta = size;

            var bg = new GameObject("Background");
            bg.transform.SetParent(sGO.transform, false);
            var bgRT = bg.AddComponent<RectTransform>();
            bgRT.anchorMin = Vector2.zero; bgRT.anchorMax = Vector2.one;
            bgRT.offsetMin = bgRT.offsetMax = Vector2.zero;
            var bgImg = bg.AddComponent<Image>();
            UITheme.ApplySlicedSprite(bgImg, roundedSprite, new Color(0.20f, 0.19f, 0.23f, 0.85f));

            var fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sGO.transform, false);
            var faRT = fillArea.AddComponent<RectTransform>();
            faRT.anchorMin = Vector2.zero; faRT.anchorMax = Vector2.one;
            faRT.offsetMin = new Vector2(3f, 3f); faRT.offsetMax = new Vector2(-3f, -3f);

            var fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            var fRT = fill.AddComponent<RectTransform>();
            fRT.anchorMin = Vector2.zero; fRT.anchorMax = Vector2.one;
            fRT.offsetMin = fRT.offsetMax = Vector2.zero;
            var fImg = fill.AddComponent<Image>();
            UITheme.ApplySlicedSprite(fImg, roundedSprite, new Color(0.84f, 0.57f, 0.16f, 0.95f));

            var handleSlideArea = new GameObject("Handle Slide Area");
            handleSlideArea.transform.SetParent(sGO.transform, false);
            var hsaRT = handleSlideArea.AddComponent<RectTransform>();
            hsaRT.anchorMin = Vector2.zero; hsaRT.anchorMax = Vector2.one;
            hsaRT.offsetMin = new Vector2(10f, 0f); hsaRT.offsetMax = new Vector2(-10f, 0f);

            var handle = new GameObject("Handle");
            handle.transform.SetParent(handleSlideArea.transform, false);
            var hRT = handle.AddComponent<RectTransform>();
            hRT.sizeDelta = new Vector2(20f, 26f);
            var hImg = handle.AddComponent<Image>();
            UITheme.ApplySlicedSprite(hImg, roundedSprite, new Color(0.98f, 0.85f, 0.45f, 1f));

            var slider = sGO.AddComponent<Slider>();
            slider.fillRect = fRT;
            slider.handleRect = hRT;
            slider.targetGraphic = hImg;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            return slider;
        }

        private static Toggle CreateSleekToggle(Transform parent, Vector2 pos, Vector2 size, Sprite roundedSprite, Sprite borderSprite)
        {
            var tGO = new GameObject("Toggle");
            tGO.transform.SetParent(parent, false);
            var tRT = tGO.AddComponent<RectTransform>();
            tRT.anchorMin = new Vector2(0f, 1f); tRT.anchorMax = new Vector2(0f, 1f);
            tRT.pivot = new Vector2(0f, 1f);
            tRT.anchoredPosition = pos;
            tRT.sizeDelta = size;

            var bg = new GameObject("Background");
            bg.transform.SetParent(tGO.transform, false);
            var bgRT = bg.AddComponent<RectTransform>();
            bgRT.anchorMin = Vector2.zero; bgRT.anchorMax = Vector2.one;
            bgRT.offsetMin = bgRT.offsetMax = Vector2.zero;
            var bgImg = bg.AddComponent<Image>();
            UITheme.ApplySlicedSprite(bgImg, roundedSprite, new Color(0.18f, 0.175f, 0.21f, 0.85f));

            var border = new GameObject("Border");
            border.transform.SetParent(bg.transform, false);
            var brRT = border.AddComponent<RectTransform>();
            brRT.anchorMin = Vector2.zero; brRT.anchorMax = Vector2.one;
            brRT.offsetMin = brRT.offsetMax = Vector2.zero;
            var brImg = border.AddComponent<Image>();
            UITheme.ApplySlicedSprite(brImg, borderSprite, new Color(0.86f, 0.64f, 0.24f, 0.65f));
            brImg.raycastTarget = false;

            var check = new GameObject("Checkmark");
            check.transform.SetParent(bg.transform, false);
            var cRT = check.AddComponent<RectTransform>();
            cRT.anchorMin = new Vector2(0.20f, 0.20f); cRT.anchorMax = new Vector2(0.80f, 0.80f);
            cRT.offsetMin = cRT.offsetMax = Vector2.zero;
            var cImg = check.AddComponent<Image>();
            UITheme.ApplySlicedSprite(cImg, roundedSprite, new Color(0.95f, 0.75f, 0.28f, 1f));

            var toggle = tGO.AddComponent<Toggle>();
            toggle.graphic = cImg;
            toggle.targetGraphic = bgImg;
            toggle.isOn = true;
            return toggle;
        }

        private static Text CreateText(Transform parent, string content, Vector2 anchoredPos, Vector2 size, Font font, int fontSize, TextAnchor alignment, Color color, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            var t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.alignment = alignment;
            t.color = color;
            t.text = content;
            t.supportRichText = true;
            return t;
        }

        private static Slider CreateSimpleSlider(Transform parent, Vector2 pos, Vector2 size)
        {
            var sGO = new GameObject("Slider");
            sGO.transform.SetParent(parent, false);
            var sRT = sGO.AddComponent<RectTransform>();
            sRT.anchorMin = new Vector2(0f, 1f); sRT.anchorMax = new Vector2(0f, 1f);
            sRT.pivot = new Vector2(0f, 1f);
            sRT.anchoredPosition = pos;
            sRT.sizeDelta = size;

            var bg = new GameObject("Background");
            bg.transform.SetParent(sGO.transform, false);
            var bgRT = bg.AddComponent<RectTransform>();
            bgRT.anchorMin = Vector2.zero; bgRT.anchorMax = Vector2.one;
            bgRT.offsetMin = bgRT.offsetMax = Vector2.zero;
            var bgImg = bg.AddComponent<Image>();
            UITheme.ApplySlicedSprite(bgImg, UITheme.LoadRuntimeSprite("ui_pill"), UITheme.WoodInset);

            var fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sGO.transform, false);
            var faRT = fillArea.AddComponent<RectTransform>();
            faRT.anchorMin = Vector2.zero; faRT.anchorMax = Vector2.one;
            faRT.offsetMin = new Vector2(4f, 4f); faRT.offsetMax = new Vector2(-4f, -4f);

            var fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            var fRT = fill.AddComponent<RectTransform>();
            fRT.anchorMin = Vector2.zero; fRT.anchorMax = Vector2.one;
            fRT.offsetMin = fRT.offsetMax = Vector2.zero;
            var fImg = fill.AddComponent<Image>();
            UITheme.ApplySlicedSprite(fImg, UITheme.LoadRuntimeSprite("ui_bar_fill"), UITheme.ForestGreenBright);

            var handleSlideArea = new GameObject("Handle Slide Area");
            handleSlideArea.transform.SetParent(sGO.transform, false);
            var hsaRT = handleSlideArea.AddComponent<RectTransform>();
            hsaRT.anchorMin = Vector2.zero; hsaRT.anchorMax = Vector2.one;
            hsaRT.offsetMin = new Vector2(10f, 0f); hsaRT.offsetMax = new Vector2(-10f, 0f);

            var handle = new GameObject("Handle");
            handle.transform.SetParent(handleSlideArea.transform, false);
            var hRT = handle.AddComponent<RectTransform>();
            hRT.sizeDelta = new Vector2(26f, 26f);
            var hImg = handle.AddComponent<Image>();
            Sprite knob = UITheme.LoadRuntimeSprite("ui_slider_knob");
            if (knob != null) hImg.sprite = knob;
            hImg.color = Color.white;

            var slider = sGO.AddComponent<Slider>();
            slider.fillRect = fRT;
            slider.handleRect = hRT;
            slider.targetGraphic = hImg;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;

            return slider;
        }

        private static Toggle CreateSimpleToggle(Transform parent, Vector2 pos, Vector2 size)
        {
            var tGO = new GameObject("Toggle");
            tGO.transform.SetParent(parent, false);
            var tRT = tGO.AddComponent<RectTransform>();
            tRT.anchorMin = new Vector2(0f, 1f); tRT.anchorMax = new Vector2(0f, 1f);
            tRT.pivot = new Vector2(0f, 1f);
            tRT.anchoredPosition = pos;
            tRT.sizeDelta = size;

            var bg = new GameObject("Background");
            bg.transform.SetParent(tGO.transform, false);
            var bgRT = bg.AddComponent<RectTransform>();
            bgRT.anchorMin = Vector2.zero; bgRT.anchorMax = Vector2.one;
            bgRT.offsetMin = bgRT.offsetMax = Vector2.zero;
            var bgImg = bg.AddComponent<Image>();
            UITheme.ApplySlicedSprite(bgImg, UITheme.LoadRuntimeSprite("ui_slot_frame"), Color.white);

            var check = new GameObject("Checkmark");
            check.transform.SetParent(bg.transform, false);
            var cRT = check.AddComponent<RectTransform>();
            cRT.anchorMin = new Vector2(0.16f, 0.16f); cRT.anchorMax = new Vector2(0.84f, 0.84f);
            cRT.offsetMin = cRT.offsetMax = Vector2.zero;
            var cImg = check.AddComponent<Image>();
            Sprite checkSprite = UITheme.LoadRuntimeSprite("ui_toggle_check");
            if (checkSprite != null) cImg.sprite = checkSprite;
            cImg.color = UITheme.ForestGreenBright;
            cImg.preserveAspect = true;

            var toggle = tGO.AddComponent<Toggle>();
            toggle.graphic = cImg;
            toggle.targetGraphic = bgImg;
            toggle.isOn = true;

            return toggle;
        }
    }
}
#endif
