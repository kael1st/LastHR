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

            Sprite animeCs1 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Cutscene/cutscene_1_arrival.jpg");
            Sprite animeCs2 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Cutscene/cutscene_2_farming.jpg");
            Sprite animeCs3 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Cutscene/cutscene_3_merchant.jpg");
            Sprite animeCs4 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Cutscene/cutscene_4_quota.jpg");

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
            if (shot3 != null)
            {
                bgImg.sprite = shot3;
                bgImg.color = new Color(0.55f, 0.48f, 0.40f, 0.92f);
            }
            else
            {
                bgImg.color = new Color(0.14f, 0.10f, 0.07f, 1f);
            }

            // Warm twilight vignette overlay
            GameObject vigObj = new GameObject("Vignette");
            vigObj.transform.SetParent(bgObj.transform, false);
            var vigRT = vigObj.AddComponent<RectTransform>();
            vigRT.anchorMin = Vector2.zero; vigRT.anchorMax = Vector2.one;
            vigRT.offsetMin = vigRT.offsetMax = Vector2.zero;
            var vigImg = vigObj.AddComponent<Image>();
            vigImg.color = new Color(0.10f, 0.06f, 0.04f, 0.68f);

            // ── Main Menu Root Panel ──
            GameObject menuPanelObj = new GameObject("MenuRootPanel");
            menuPanelObj.transform.SetParent(canvasObj.transform, false);
            var mpRT = menuPanelObj.AddComponent<RectTransform>();
            mpRT.anchorMin = Vector2.zero; mpRT.anchorMax = Vector2.one;
            mpRT.offsetMin = mpRT.offsetMax = Vector2.zero;

            // Wooden Title Plaque
            GameObject plaqueObj = new GameObject("TitlePlaque");
            plaqueObj.transform.SetParent(menuPanelObj.transform, false);
            var pqRT = plaqueObj.AddComponent<RectTransform>();
            pqRT.anchorMin = new Vector2(0.5f, 0.74f);
            pqRT.anchorMax = new Vector2(0.5f, 0.74f);
            pqRT.pivot = new Vector2(0.5f, 0.5f);
            pqRT.anchoredPosition = Vector2.zero;
            pqRT.sizeDelta = new Vector2(720f, 165f);
            var pqImg = plaqueObj.AddComponent<Image>();
            UITheme.ApplySlicedSprite(pqImg, spPanelWood, Color.white);

            if (spLeafAccent != null)
            {
                AddCornerLeaf(plaqueObj.transform, "LeafLeft", spLeafAccent, new Vector2(0f, 1f), new Vector2(18f, -14f), 42f, 25f);
                AddCornerLeaf(plaqueObj.transform, "LeafRight", spLeafAccent, new Vector2(1f, 1f), new Vector2(-18f, -14f), 42f, -115f);
            }

            // Title Banner
            GameObject titleObj = new GameObject("GameTitle");
            titleObj.transform.SetParent(menuPanelObj.transform, false);
            var tRT = titleObj.AddComponent<RectTransform>();
            tRT.anchorMin = new Vector2(0.5f, 0.765f);
            tRT.anchorMax = new Vector2(0.5f, 0.765f);
            tRT.pivot = new Vector2(0.5f, 0.5f);
            tRT.anchoredPosition = Vector2.zero;
            tRT.sizeDelta = new Vector2(900f, 100f);
            Text titleText = titleObj.AddComponent<Text>();
            titleText.font = defaultFont;
            titleText.fontSize = 66;
            titleText.fontStyle = FontStyle.Bold;
            titleText.alignment = TextAnchor.MiddleCenter;
            titleText.color = UITheme.HarvestGoldLight;
            titleText.text = "LAST HARVEST";
            UITheme.AddTextOutline(titleObj, 2.2f, 0.95f);
            UITheme.AddTextShadow(titleObj, 4f, -4f, 0.90f);

            // Subtitle
            GameObject subObj = new GameObject("Subtitle");
            subObj.transform.SetParent(menuPanelObj.transform, false);
            var subRT = subObj.AddComponent<RectTransform>();
            subRT.anchorMin = new Vector2(0.5f, 0.695f);
            subRT.anchorMax = new Vector2(0.5f, 0.695f);
            subRT.pivot = new Vector2(0.5f, 0.5f);
            subRT.anchoredPosition = Vector2.zero;
            subRT.sizeDelta = new Vector2(640f, 36f);
            Text subText = subObj.AddComponent<Text>();
            subText.font = defaultFont;
            subText.fontSize = 17;
            subText.fontStyle = FontStyle.Italic;
            subText.alignment = TextAnchor.MiddleCenter;
            subText.color = UITheme.ParchmentCream;
            subText.text = "A Survival Farming Story — Meet the Quota or Lose the Farm";
            UITheme.AddTextShadow(subObj, 1.5f, -1.5f, 0.85f);

            // Buttons Container
            GameObject btnContainer = new GameObject("ButtonContainer");
            btnContainer.transform.SetParent(menuPanelObj.transform, false);
            var bcRT = btnContainer.AddComponent<RectTransform>();
            bcRT.anchorMin = new Vector2(0.5f, 0.40f);
            bcRT.anchorMax = new Vector2(0.5f, 0.40f);
            bcRT.pivot = new Vector2(0.5f, 0.5f);
            bcRT.anchoredPosition = Vector2.zero;
            bcRT.sizeDelta = new Vector2(360f, 230f);

            var layout = btnContainer.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 16f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            Button startBtn = CreateMenuButton(btnContainer.transform, "StartButton", "START GAME", UITheme.ForestGreen, defaultFont, 56f);
            Button settingsBtn = CreateMenuButton(btnContainer.transform, "SettingsButton", "SETTINGS & CONTROLS", UITheme.WoodMedium, defaultFont, 50f);
            Button quitBtn = CreateMenuButton(btnContainer.transform, "QuitButton", "QUIT GAME", UITheme.DangerRed, defaultFont, 50f);

            // Version info footer
            GameObject verObj = new GameObject("VersionFooter");
            verObj.transform.SetParent(menuPanelObj.transform, false);
            var vRT = verObj.AddComponent<RectTransform>();
            vRT.anchorMin = new Vector2(0.5f, 0f);
            vRT.anchorMax = new Vector2(0.5f, 0f);
            vRT.pivot = new Vector2(0.5f, 0f);
            vRT.anchoredPosition = new Vector2(0f, 20f);
            vRT.sizeDelta = new Vector2(500f, 30f);
            Text verText = verObj.AddComponent<Text>();
            verText.font = defaultFont;
            verText.fontSize = 12;
            verText.alignment = TextAnchor.MiddleCenter;
            verText.color = UITheme.ParchmentBeige;
            verText.text = "Last Harvest v1.2 — Quota Survival & Time Rewind Edition";
            UITheme.AddTextShadow(verObj, 1f, -1f, 0.8f);

            // ── Settings Modal Panel ──
            GameObject settingsPanelObj = new GameObject("SettingsPanel");
            settingsPanelObj.transform.SetParent(canvasObj.transform, false);
            var spRT = settingsPanelObj.AddComponent<RectTransform>();
            spRT.anchorMin = Vector2.zero; spRT.anchorMax = Vector2.one;
            spRT.offsetMin = spRT.offsetMax = Vector2.zero;
            var spBackdrop = settingsPanelObj.AddComponent<Image>();
            spBackdrop.color = UITheme.ScrimBackdrop;

            var sBoxObj = new GameObject("SettingsBox");
            sBoxObj.transform.SetParent(settingsPanelObj.transform, false);
            var sbRT = sBoxObj.AddComponent<RectTransform>();
            sbRT.anchorMin = new Vector2(0.5f, 0.5f); sbRT.anchorMax = new Vector2(0.5f, 0.5f);
            sbRT.pivot = new Vector2(0.5f, 0.5f);
            sbRT.sizeDelta = new Vector2(640f, 540f);
            var sbImg = sBoxObj.AddComponent<Image>();
            UITheme.ApplySlicedSprite(sbImg, spPanelWood, Color.white);

            // Settings Header
            var sHeadGO = new GameObject("Header");
            sHeadGO.transform.SetParent(sBoxObj.transform, false);
            var shRT = sHeadGO.AddComponent<RectTransform>();
            shRT.anchorMin = new Vector2(0f, 1f); shRT.anchorMax = new Vector2(1f, 1f);
            shRT.pivot = new Vector2(0.5f, 1f);
            shRT.anchoredPosition = new Vector2(0f, -8f);
            shRT.sizeDelta = new Vector2(-16f, 52f);
            var shImg = sHeadGO.AddComponent<Image>();
            UITheme.ApplySlicedSprite(shImg, spHeaderWood, Color.white);
            var shTxt = CreateText(sHeadGO.transform, "SETTINGS & CONTROLS", Vector2.zero, Vector2.zero, defaultFont, 19, TextAnchor.MiddleCenter, UITheme.HarvestGoldLight, FontStyle.Bold);
            shTxt.rectTransform.anchorMin = Vector2.zero; shTxt.rectTransform.anchorMax = Vector2.one;
            shTxt.rectTransform.offsetMin = shTxt.rectTransform.offsetMax = Vector2.zero;
            UITheme.AddTextShadow(shTxt.gameObject, 1.5f, -1.5f, 0.85f);

            // Volume Row
            var volLabel = CreateText(sBoxObj.transform, "Master Volume:", new Vector2(44f, -86f), new Vector2(165f, 26f), defaultFont, 14, TextAnchor.MiddleLeft, UITheme.ParchmentCream, FontStyle.Bold);
            UITheme.AddTextShadow(volLabel.gameObject);
            Slider volSlider = CreateSimpleSlider(sBoxObj.transform, new Vector2(220f, -86f), new Vector2(250f, 24f));
            Text volTxt = CreateText(sBoxObj.transform, "100%", new Vector2(486f, -86f), new Vector2(80f, 26f), defaultFont, 14, TextAnchor.MiddleLeft, UITheme.HarvestGoldLight, FontStyle.Bold);
            UITheme.AddTextShadow(volTxt.gameObject);

            // Fullscreen Row
            var fsLabel = CreateText(sBoxObj.transform, "Fullscreen Mode:", new Vector2(44f, -130f), new Vector2(165f, 26f), defaultFont, 14, TextAnchor.MiddleLeft, UITheme.ParchmentCream, FontStyle.Bold);
            UITheme.AddTextShadow(fsLabel.gameObject);
            Toggle fsToggle = CreateSimpleToggle(sBoxObj.transform, new Vector2(220f, -128f), new Vector2(30f, 30f));

            // Controls Guide Card (Warm Parchment Card)
            var ctrlCardGO = new GameObject("ControlsCard");
            ctrlCardGO.transform.SetParent(sBoxObj.transform, false);
            var ccRT = ctrlCardGO.AddComponent<RectTransform>();
            ccRT.anchorMin = new Vector2(0.5f, 0.5f); ccRT.anchorMax = new Vector2(0.5f, 0.5f);
            ccRT.pivot = new Vector2(0.5f, 0.5f);
            ccRT.anchoredPosition = new Vector2(0f, -40f);
            ccRT.sizeDelta = new Vector2(560f, 215f);
            var ccImg = ctrlCardGO.AddComponent<Image>();
            UITheme.ApplySlicedSprite(ccImg, spPanelParchment, Color.white);

            var guideTxt = CreateText(ctrlCardGO.transform,
                "<b>HOW TO PLAY & SURVIVE:</b>\n\n" +
                "• <b>WASD / Arrows</b>: Move Farmer\n" +
                "• <b>1 - 9 / Scroll Wheel</b>: Select Tool or Seed from Hotbar\n" +
                "• <b>Left Click</b>: Till soil (Hoe), Water crops, Plant seeds, Shovel ground\n" +
                "• <b>[E]</b>: Talk to The Merchant (Buy seeds / Sell harvested crops)\n" +
                "• <b>[T]</b> / Rest Button: Sleep & advance to next day (unlocked after 7:00 PM)\n" +
                "• <b>Pocket Watch</b>: Rewind time back to yesterday\n" +
                "• <b>Daily Quota</b>: Deliver coins before the deadline to prevent farm foreclosure!",
                Vector2.zero, Vector2.zero, defaultFont, 12, TextAnchor.UpperLeft, UITheme.DarkEspresso
            );
            guideTxt.lineSpacing = 1.25f;
            guideTxt.rectTransform.anchorMin = Vector2.zero; guideTxt.rectTransform.anchorMax = Vector2.one;
            guideTxt.rectTransform.offsetMin = new Vector2(20f, 14f);
            guideTxt.rectTransform.offsetMax = new Vector2(-20f, -14f);

            // Settings Close Button
            Button settingsCloseBtn = CreateMenuButton(sBoxObj.transform, "CloseBtn", "BACK TO MENU", UITheme.WoodWarm, defaultFont, 46f);
            var scbRT = settingsCloseBtn.GetComponent<RectTransform>();
            scbRT.anchorMin = new Vector2(0.5f, 0f); scbRT.anchorMax = new Vector2(0.5f, 0f);
            scbRT.pivot = new Vector2(0.5f, 0f);
            scbRT.anchoredPosition = new Vector2(0f, 22f);
            scbRT.sizeDelta = new Vector2(230f, 46f);

            settingsPanelObj.SetActive(false);

            // ── Opening Cutscene Panel ──
            GameObject cutscenePanelObj = new GameObject("OpeningCutscenePanel");
            cutscenePanelObj.transform.SetParent(canvasObj.transform, false);
            var cpRT = cutscenePanelObj.AddComponent<RectTransform>();
            cpRT.anchorMin = Vector2.zero; cpRT.anchorMax = Vector2.one;
            cpRT.offsetMin = cpRT.offsetMax = Vector2.zero;
            var cpBg = cutscenePanelObj.AddComponent<Image>();
            cpBg.color = new Color(0.10f, 0.06f, 0.04f, 1f);

            CanvasGroup csCG = cutscenePanelObj.AddComponent<CanvasGroup>();

            // Slide Frame Box
            var csBoxObj = new GameObject("SlideCard");
            csBoxObj.transform.SetParent(cutscenePanelObj.transform, false);
            var csbRT = csBoxObj.AddComponent<RectTransform>();
            csbRT.anchorMin = new Vector2(0.5f, 0.5f); csbRT.anchorMax = new Vector2(0.5f, 0.5f);
            csbRT.pivot = new Vector2(0.5f, 0.5f);
            csbRT.sizeDelta = new Vector2(980f, 650f);
            var csbImg = csBoxObj.AddComponent<Image>();
            UITheme.ApplySlicedSprite(csbImg, spPanelWood, Color.white);

            // Graphic Frame Inset
            var imgFrameGO = new GameObject("SlideImageFrame");
            imgFrameGO.transform.SetParent(csBoxObj.transform, false);
            var ifRT = imgFrameGO.AddComponent<RectTransform>();
            ifRT.anchorMin = new Vector2(0.5f, 1f); ifRT.anchorMax = new Vector2(0.5f, 1f);
            ifRT.pivot = new Vector2(0.5f, 1f);
            ifRT.anchoredPosition = new Vector2(0f, -20f);
            ifRT.sizeDelta = new Vector2(924f, 372f);
            var ifImg = imgFrameGO.AddComponent<Image>();
            UITheme.ApplySlicedSprite(ifImg, spPanelInset, Color.white);

            // Graphic / Illustration Display
            var imgGO = new GameObject("SlideImage");
            imgGO.transform.SetParent(csBoxObj.transform, false);
            var iRT = imgGO.AddComponent<RectTransform>();
            iRT.anchorMin = new Vector2(0.5f, 1f); iRT.anchorMax = new Vector2(0.5f, 1f);
            iRT.pivot = new Vector2(0.5f, 1f);
            iRT.anchoredPosition = new Vector2(0f, -28f);
            iRT.sizeDelta = new Vector2(900f, 356f);
            Image csImg = imgGO.AddComponent<Image>();
            csImg.preserveAspect = true;
            if (shot1 != null) csImg.sprite = shot1;

            // Slide Title Text
            var csTitleText = CreateText(csBoxObj.transform, "AN ISOLATED HORIZON", new Vector2(40f, -408f), new Vector2(880f, 32f), defaultFont, 21, TextAnchor.MiddleLeft, UITheme.HarvestGoldLight, FontStyle.Bold);
            UITheme.AddTextShadow(csTitleText.gameObject, 1.5f, -1.5f, 0.85f);

            // Narrative Story Text
            var csNarrativeText = CreateText(csBoxObj.transform, "You arrive at a desolate farmstead...", new Vector2(40f, -446f), new Vector2(880f, 100f), defaultFont, 15, TextAnchor.UpperLeft, UITheme.ParchmentCream);
            csNarrativeText.lineSpacing = 1.3f;
            UITheme.AddTextShadow(csNarrativeText.gameObject, 1f, -1f, 0.75f);

            // Slide Counter Text
            var csCounterText = CreateText(csBoxObj.transform, "1 / 5", new Vector2(40f, -575f), new Vector2(140f, 32f), defaultFont, 14, TextAnchor.MiddleLeft, UITheme.ParchmentBeige, FontStyle.Bold);

            // Next Slide Button
            Button csNextBtn = CreateMenuButton(csBoxObj.transform, "NextBtn", "CONTINUE →", UITheme.ForestGreen, defaultFont, 48f);
            var nRT = csNextBtn.GetComponent<RectTransform>();
            nRT.anchorMin = new Vector2(1f, 0f); nRT.anchorMax = new Vector2(1f, 0f);
            nRT.pivot = new Vector2(1f, 0f);
            nRT.anchoredPosition = new Vector2(-40f, 24f);
            nRT.sizeDelta = new Vector2(220f, 48f);
            Text csNextBtnText = csNextBtn.GetComponentInChildren<Text>();

            // Skip Button (Top Right)
            Button csSkipBtn = CreateMenuButton(cutscenePanelObj.transform, "SkipBtn", "SKIP ⏭", UITheme.WoodMedium, defaultFont, 40f);
            var skRT = csSkipBtn.GetComponent<RectTransform>();
            skRT.anchorMin = new Vector2(1f, 1f); skRT.anchorMax = new Vector2(1f, 1f);
            skRT.pivot = new Vector2(1f, 1f);
            skRT.anchoredPosition = new Vector2(-36f, -28f);
            skRT.sizeDelta = new Vector2(135f, 40f);

            cutscenePanelObj.SetActive(false);

            // Wire MainMenuController SerializedObject
            SerializedObject mcSo = new SerializedObject(menuController);
            mcSo.FindProperty("menuRootPanel").objectReferenceValue = menuPanelObj;
            mcSo.FindProperty("settingsPanel").objectReferenceValue = settingsPanelObj;
            mcSo.FindProperty("cutsceneController").objectReferenceValue = cutsceneController;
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
            ccSo.FindProperty("fadeDuration").floatValue = 0.25f;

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

            QuotaFailureUI failureUI = canvasObj.GetComponent<QuotaFailureUI>();
            if (failureUI == null) failureUI = canvasObj.AddComponent<QuotaFailureUI>();
            failureUI.BuildFailureUI();

            EditorSceneManager.MarkSceneDirty(gameplayScene);
            EditorSceneManager.SaveScene(gameplayScene, GAMEPLAY_SCENE_PATH);
            Debug.Log("<color=green>[Last Harvest] QuotaManager, QuotaHUD, and QuotaFailureUI configured and saved in SampleScene!</color>");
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
