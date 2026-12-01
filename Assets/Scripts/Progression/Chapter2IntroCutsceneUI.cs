using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FarmingSystem
{
    /// <summary>
    /// Motion-comic intro cutscene for Chapter 2: CHANGING SKIES.
    /// Plays upon waking up on Day 2 after completing the first Daily Quota.
    /// Introduces the Weather System and Village NPC Quests.
    /// </summary>
    public class Chapter2IntroCutsceneUI : MonoBehaviour
    {
        public static Chapter2IntroCutsceneUI Instance { get; private set; }

        private struct SlideEntry
        {
            public Sprite graphic;
            public string badge;
            public string title;
            public string narrative;
        }

        private GameObject cutsceneRoot;
        private Image slideImage;
        private Text badgeText;
        private Text titleText;
        private Text narrativeText;
        private Text counterText;
        private Button nextButton;
        private Text nextButtonText;
        private Button skipButton;

        private readonly List<SlideEntry> slides = new List<SlideEntry>();
        private int currentIndex = 0;
        private bool isTyping = false;
        private string fullNarrative = "";
        private Coroutine typeRoutine;
        private bool wasTimePaused = false;

        public bool IsOpen => cutsceneRoot != null && cutsceneRoot.activeSelf;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!IsOpen) return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                FinishCutscene();
                return;
            }

            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.RightArrow))
            {
                OnNextClicked();
            }
        }

        public void Show()
        {
            if (cutsceneRoot == null) BuildUI();
            if (cutsceneRoot == null) return;

            if (DialogueUI.Instance != null && DialogueUI.Instance.IsOpen)
                DialogueUI.Instance.CloseDialogue();
            if (GeneralStoreUI.Instance != null && GeneralStoreUI.Instance.IsOpen)
                GeneralStoreUI.Instance.CloseStore();
            if (VendorUI.Instance != null && VendorUI.Instance.IsOpen)
                VendorUI.Instance.CloseVendor();

            BuildSlides();
            currentIndex = 0;

            if (TimeManager.Instance != null)
            {
                wasTimePaused = TimeManager.Instance.IsTimePaused;
                TimeManager.Instance.SetTimePaused(true);
            }

            StartCoroutine(ShowChapter2PopupThenInfoRoutine());
        }

        private IEnumerator ShowChapter2PopupThenInfoRoutine()
        {
            yield return StartCoroutine(PlayChapter2FlashTransition());

            cutsceneRoot.SetActive(true);
            cutsceneRoot.transform.SetAsLastSibling();
            DisplaySlide(0);
            AudioManager.Play(SFXType.UIOpen, 0.85f);
        }

        private IEnumerator PlayChapter2FlashTransition()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                GameObject fc = GameObject.Find("FarmingCanvas");
                if (fc != null) canvas = fc.GetComponent<Canvas>();
            }
            if (canvas == null) yield break;

            Font font = UITheme.GetDefaultFont();

            var root = new GameObject("Chapter2FlashTransition");
            root.transform.SetParent(canvas.transform, false);
            var rootRT = root.AddComponent<RectTransform>();
            rootRT.anchorMin = Vector2.zero; rootRT.anchorMax = Vector2.one;
            rootRT.offsetMin = Vector2.zero; rootRT.offsetMax = Vector2.zero;

            var overrideCanvas = root.AddComponent<Canvas>();
            overrideCanvas.overrideSorting = true;
            overrideCanvas.sortingOrder = 330;

            var cg = root.AddComponent<CanvasGroup>();
            cg.alpha = 1f;
            cg.blocksRaycasts = false;
            cg.interactable = false;

            var bg = root.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.04f, 0.03f, 0.88f);
            bg.raycastTarget = false;

            var flashGO = new GameObject("FlashOverlay");
            flashGO.transform.SetParent(root.transform, false);
            var fRT = flashGO.AddComponent<RectTransform>();
            fRT.anchorMin = Vector2.zero; fRT.anchorMax = Vector2.one;
            fRT.offsetMin = Vector2.zero; fRT.offsetMax = Vector2.zero;
            var flashImg = flashGO.AddComponent<Image>();
            flashImg.color = new Color(1f, 0.95f, 0.82f, 0.85f);
            flashImg.raycastTarget = false;

            var stack = new GameObject("TitleStack");
            stack.transform.SetParent(root.transform, false);
            var sRT = stack.AddComponent<RectTransform>();
            sRT.anchorMin = new Vector2(0.5f, 0.5f); sRT.anchorMax = new Vector2(0.5f, 0.5f);
            sRT.sizeDelta = new Vector2(820f, 180f);

            var eyebrowGO = new GameObject("Eyebrow");
            eyebrowGO.transform.SetParent(stack.transform, false);
            var eRT = eyebrowGO.AddComponent<RectTransform>();
            eRT.anchorMin = new Vector2(0f, 1f); eRT.anchorMax = new Vector2(1f, 1f);
            eRT.pivot = new Vector2(0.5f, 1f);
            eRT.anchoredPosition = new Vector2(0f, -10f);
            eRT.sizeDelta = new Vector2(0f, 28f);
            var eyebrow = eyebrowGO.AddComponent<Text>();
            eyebrow.font = font;
            eyebrow.fontSize = 15;
            eyebrow.fontStyle = FontStyle.Bold;
            eyebrow.alignment = TextAnchor.MiddleCenter;
            eyebrow.color = UITheme.HarvestGoldLight;
            eyebrow.text = "THE LAST HARVEST";
            eyebrow.raycastTarget = false;

            var titleGO = new GameObject("ChapterTitle");
            titleGO.transform.SetParent(stack.transform, false);
            var tRT = titleGO.AddComponent<RectTransform>();
            tRT.anchorMin = new Vector2(0f, 0.5f); tRT.anchorMax = new Vector2(1f, 0.5f);
            tRT.pivot = new Vector2(0.5f, 0.5f);
            tRT.anchoredPosition = new Vector2(0f, 4f);
            tRT.sizeDelta = new Vector2(0f, 64f);
            var title = titleGO.AddComponent<Text>();
            title.font = font;
            title.fontSize = 42;
            title.fontStyle = FontStyle.Bold;
            title.alignment = TextAnchor.MiddleCenter;
            title.color = UITheme.ParchmentCream;
            title.text = "CHAPTER 2: CHANGING SKIES";
            title.raycastTarget = false;
            UITheme.AddTextShadow(titleGO, 2f, -2f, 0.85f);

            var subGO = new GameObject("Subtitle");
            subGO.transform.SetParent(stack.transform, false);
            var subRT = subGO.AddComponent<RectTransform>();
            subRT.anchorMin = new Vector2(0f, 0f); subRT.anchorMax = new Vector2(1f, 0f);
            subRT.pivot = new Vector2(0.5f, 0f);
            subRT.anchoredPosition = new Vector2(0f, 14f);
            subRT.sizeDelta = new Vector2(0f, 30f);
            var sub = subGO.AddComponent<Text>();
            sub.font = font;
            sub.fontSize = 16;
            sub.alignment = TextAnchor.MiddleCenter;
            sub.color = UITheme.ParchmentBeige;
            sub.text = "The weather shifts over Willowbrook, and your neighbors need your help.";
            sub.raycastTarget = false;

            AudioManager.Play(SFXType.CutsceneFlash, 0.85f);

            // 1. Bright flash decay (0.4s)
            float t = 0f;
            while (t < 0.4f)
            {
                t += Time.unscaledDeltaTime;
                flashImg.color = new Color(1f, 0.95f, 0.82f, Mathf.Lerp(0.85f, 0f, t / 0.4f));
                yield return null;
            }
            flashImg.color = new Color(1f, 0.95f, 0.82f, 0f);

            // 2. Hold title card (1.8s, skippable via Space/Enter/Esc/Click)
            float hold = 0f;
            while (hold < 1.8f)
            {
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(0))
                    break;
                hold += Time.unscaledDeltaTime;
                yield return null;
            }

            // 3. Smooth fade out (0.55s)
            float fade = 0f;
            while (fade < 0.55f)
            {
                fade += Time.unscaledDeltaTime;
                cg.alpha = Mathf.Lerp(1f, 0f, fade / 0.55f);
                yield return null;
            }

            Destroy(root);
        }

        private void BuildSlides()
        {
            slides.Clear();

            Sprite rainArt = Resources.Load<Sprite>("UI/weather_rain");
            if (rainArt == null) rainArt = Resources.Load<Sprite>("Cutscene/cutscene_slide_2");

            Sprite questArt = Resources.Load<Sprite>("UI/quest_exclamation");
            if (questArt == null) questArt = Resources.Load<Sprite>("Cutscene/cutscene_slide_1");

            slides.Add(new SlideEntry
            {
                graphic = rainArt,
                badge = "CHAPTER 2  •  CHANGING SKIES",
                title = "The Weather Shifts Over Willowbrook",
                narrative =
                    "You wake to the patter of morning rain on your cottage roof.\n\n" +
                    "From today onward, <b>Weather</b> shapes your harvest: <b>Rain</b> and <b>Storms</b> water your tilled soil automatically! " +
                    "<b>Turnips</b>, <b>Blueberries</b>, and <b>Strawberries</b> surge in the rain—while hardy <b>Carrots</b> and sun-loving <b>Golden Melons</b> are unaffected by rain. " +
                    "Watch for <b>Storms</b>, <b>Golden Breezes</b>, and <b>Misty Fogs</b>!"
            });

            slides.Add(new SlideEntry
            {
                graphic = questArt,
                badge = "CHAPTER 2  •  VILLAGE QUESTS",
                title = "Neighbors in Need",
                narrative =
                    "Fulfilling the Syndicate's rising Daily Quota is no longer your only trial.\n\n" +
                    "Look for golden <b>!</b> markers above <b>Old Farmer Bram</b>, <b>Baker Martha</b>, and <b>Herbalist Pip</b>. " +
                    "Deliver requested crops and plant seeds for them to earn rewards—and complete their quests to progress further!"
            });
        }

        private void DisplaySlide(int index)
        {
            if (index < 0 || index >= slides.Count)
            {
                FinishCutscene();
                return;
            }

            currentIndex = index;
            var s = slides[index];

            if (slideImage != null)
            {
                slideImage.sprite = s.graphic;
                slideImage.gameObject.SetActive(s.graphic != null);
            }

            if (badgeText != null) badgeText.text = s.badge;
            if (titleText != null) titleText.text = s.title;
            if (counterText != null) counterText.text = $"{index + 1} / {slides.Count}";
            if (nextButtonText != null)
                nextButtonText.text = index >= slides.Count - 1 ? "Begin Chapter 2" : "Continue";

            fullNarrative = s.narrative;
            if (typeRoutine != null) StopCoroutine(typeRoutine);
            typeRoutine = StartCoroutine(TypewriterRoutine(fullNarrative));
        }

        private IEnumerator TypewriterRoutine(string text)
        {
            isTyping = true;
            if (narrativeText != null) narrativeText.text = "";

            // Reveal rich-text tags atomically while typing
            int i = 0;
            while (i < text.Length)
            {
                if (text[i] == '<')
                {
                    int close = text.IndexOf('>', i);
                    if (close >= 0)
                    {
                        i = close + 1;
                        if (narrativeText != null) narrativeText.text = text.Substring(0, i);
                        continue;
                    }
                }
                i++;
                if (narrativeText != null) narrativeText.text = text.Substring(0, i);
                yield return new WaitForSecondsRealtime(0.012f);
            }

            isTyping = false;
        }

        private void OnNextClicked()
        {
            if (isTyping)
            {
                if (typeRoutine != null) StopCoroutine(typeRoutine);
                isTyping = false;
                if (narrativeText != null) narrativeText.text = fullNarrative;
                return;
            }

            AudioManager.Play(SFXType.UIClick, 0.85f);
            DisplaySlide(currentIndex + 1);
        }

        private void FinishCutscene()
        {
            if (typeRoutine != null) StopCoroutine(typeRoutine);
            isTyping = false;

            if (cutsceneRoot != null)
                cutsceneRoot.SetActive(false);

            if (TimeManager.Instance != null && !wasTimePaused)
                TimeManager.Instance.SetTimePaused(false);

            AudioManager.Play(SFXType.UIClose, 0.85f);

            if (Chapter1ObjectiveHUD.Instance != null)
                Chapter1ObjectiveHUD.Instance.RefreshDisplay();
        }

        private void BuildUI()
        {
            Canvas canvas = null;
            GameObject fc = GameObject.Find("FarmingCanvas");
            if (fc != null) canvas = fc.GetComponent<Canvas>();
            if (canvas == null)
            {
                var raycaster = FindObjectOfType<GraphicRaycaster>();
                if (raycaster != null) canvas = raycaster.GetComponent<Canvas>();
            }
            if (canvas == null) canvas = GetComponentInParent<Canvas>();
            if (canvas == null) canvas = FindObjectOfType<Canvas>();
            if (canvas == null) return;

            Font font = UITheme.GetDefaultFont();
            Sprite spWood = UITheme.LoadRuntimeSprite("ui_panel_wood");
            Sprite spParchment = UITheme.LoadRuntimeSprite("ui_panel_parchment");
            Sprite spBtn = UITheme.LoadRuntimeSprite("ui_button_chunky");

            cutsceneRoot = new GameObject("Chapter2IntroCutsceneRoot");
            cutsceneRoot.transform.SetParent(canvas.transform, false);
            var rootRT = cutsceneRoot.AddComponent<RectTransform>();
            rootRT.anchorMin = Vector2.zero;
            rootRT.anchorMax = Vector2.one;
            rootRT.offsetMin = Vector2.zero;
            rootRT.offsetMax = Vector2.zero;

            // Ensure this modal always renders on top and receives pointer clicks
            var modalCanvas = cutsceneRoot.AddComponent<Canvas>();
            modalCanvas.overrideSorting = true;
            modalCanvas.sortingOrder = 320;
            cutsceneRoot.AddComponent<GraphicRaycaster>();

            var bg = cutsceneRoot.AddComponent<Image>();
            bg.color = new Color(0.05f, 0.04f, 0.06f, 0.88f);

            // Center Card
            var card = new GameObject("Card");
            card.transform.SetParent(cutsceneRoot.transform, false);
            var cardRT = card.AddComponent<RectTransform>();
            cardRT.anchorMin = new Vector2(0.5f, 0.5f);
            cardRT.anchorMax = new Vector2(0.5f, 0.5f);
            cardRT.pivot = new Vector2(0.5f, 0.5f);
            cardRT.sizeDelta = new Vector2(680f, 430f);

            var cardImg = card.AddComponent<Image>();
            UITheme.ApplySlicedSprite(cardImg, spWood, Color.white);

            // Inner Parchment
            var inner = new GameObject("Inner");
            inner.transform.SetParent(card.transform, false);
            var inRT = inner.AddComponent<RectTransform>();
            inRT.anchorMin = Vector2.zero;
            inRT.anchorMax = Vector2.one;
            inRT.offsetMin = new Vector2(18f, 18f);
            inRT.offsetMax = new Vector2(-18f, -18f);
            var inImg = inner.AddComponent<Image>();
            UITheme.ApplySlicedSprite(inImg, spParchment, Color.white);

            // Badge
            var badgeGO = new GameObject("Badge");
            badgeGO.transform.SetParent(inner.transform, false);
            var bRT = badgeGO.AddComponent<RectTransform>();
            bRT.anchorMin = new Vector2(0f, 1f); bRT.anchorMax = new Vector2(1f, 1f);
            bRT.pivot = new Vector2(0.5f, 1f);
            bRT.anchoredPosition = new Vector2(0f, -18f);
            bRT.sizeDelta = new Vector2(-40f, 24f);
            badgeText = badgeGO.AddComponent<Text>();
            badgeText.font = font;
            badgeText.fontSize = 13;
            badgeText.fontStyle = FontStyle.Bold;
            badgeText.color = new Color(0.24f, 0.45f, 0.62f, 1f);
            badgeText.alignment = TextAnchor.MiddleCenter;

            // Title
            var titleGO = new GameObject("Title");
            titleGO.transform.SetParent(inner.transform, false);
            var tRT = titleGO.AddComponent<RectTransform>();
            tRT.anchorMin = new Vector2(0f, 1f); tRT.anchorMax = new Vector2(1f, 1f);
            tRT.pivot = new Vector2(0.5f, 1f);
            tRT.anchoredPosition = new Vector2(0f, -46f);
            tRT.sizeDelta = new Vector2(-40f, 34f);
            titleText = titleGO.AddComponent<Text>();
            titleText.font = font;
            titleText.fontSize = 22;
            titleText.fontStyle = FontStyle.Bold;
            titleText.color = UITheme.DarkEspresso;
            titleText.alignment = TextAnchor.MiddleCenter;

            // Graphic Icon
            var imgGO = new GameObject("SlideGraphic");
            imgGO.transform.SetParent(inner.transform, false);
            var iRT = imgGO.AddComponent<RectTransform>();
            iRT.anchorMin = new Vector2(0.5f, 1f); iRT.anchorMax = new Vector2(0.5f, 1f);
            iRT.pivot = new Vector2(0.5f, 1f);
            iRT.anchoredPosition = new Vector2(0f, -92f);
            iRT.sizeDelta = new Vector2(76f, 76f);
            slideImage = imgGO.AddComponent<Image>();
            slideImage.preserveAspect = true;

            // Narrative Body
            var bodyGO = new GameObject("Narrative");
            bodyGO.transform.SetParent(inner.transform, false);
            var bodyRT = bodyGO.AddComponent<RectTransform>();
            bodyRT.anchorMin = new Vector2(0f, 0f); bodyRT.anchorMax = new Vector2(1f, 1f);
            bodyRT.offsetMin = new Vector2(32f, 76f);
            bodyRT.offsetMax = new Vector2(-32f, -176f);
            narrativeText = bodyGO.AddComponent<Text>();
            narrativeText.font = font;
            narrativeText.fontSize = 15;
            narrativeText.color = UITheme.DarkEspresso;
            narrativeText.alignment = TextAnchor.UpperLeft;
            narrativeText.lineSpacing = 1.25f;
            narrativeText.supportRichText = true;

            // Counter
            var cntGO = new GameObject("Counter");
            cntGO.transform.SetParent(inner.transform, false);
            var cRT = cntGO.AddComponent<RectTransform>();
            cRT.anchorMin = new Vector2(0f, 0f); cRT.anchorMax = new Vector2(0f, 0f);
            cRT.pivot = new Vector2(0f, 0f);
            cRT.anchoredPosition = new Vector2(28f, 24f);
            cRT.sizeDelta = new Vector2(80f, 34f);
            counterText = cntGO.AddComponent<Text>();
            counterText.font = font;
            counterText.fontSize = 13;
            counterText.color = UITheme.WoodMedium;
            counterText.alignment = TextAnchor.MiddleLeft;

            // Skip Button
            var skipGO = new GameObject("SkipButton");
            skipGO.transform.SetParent(inner.transform, false);
            var skRT = skipGO.AddComponent<RectTransform>();
            skRT.anchorMin = new Vector2(1f, 0f); skRT.anchorMax = new Vector2(1f, 0f);
            skRT.pivot = new Vector2(1f, 0f);
            skRT.anchoredPosition = new Vector2(-216f, 20f);
            skRT.sizeDelta = new Vector2(96f, 40f);
            var skImg = skipGO.AddComponent<Image>();
            UITheme.ApplySlicedSprite(skImg, spBtn, UITheme.WoodMedium);
            skipButton = skipGO.AddComponent<Button>();
            skipButton.targetGraphic = skImg;
            UITheme.ConfigureButtonTransitions(skipButton, UITheme.WoodMedium);
            skipButton.onClick.AddListener(FinishCutscene);

            var skLblGO = new GameObject("Label");
            skLblGO.transform.SetParent(skipGO.transform, false);
            var skLblRT = skLblGO.AddComponent<RectTransform>();
            skLblRT.anchorMin = Vector2.zero; skLblRT.anchorMax = Vector2.one;
            skLblRT.offsetMin = Vector2.zero; skLblRT.offsetMax = Vector2.zero;
            var skLbl = skLblGO.AddComponent<Text>();
            skLbl.font = font;
            skLbl.fontSize = 14;
            skLbl.fontStyle = FontStyle.Bold;
            skLbl.color = UITheme.ParchmentCream;
            skLbl.alignment = TextAnchor.MiddleCenter;
            skLbl.text = "Skip";
            skLbl.raycastTarget = false;

            // Next / Begin Button
            var nextGO = new GameObject("NextButton");
            nextGO.transform.SetParent(inner.transform, false);
            var nRT = nextGO.AddComponent<RectTransform>();
            nRT.anchorMin = new Vector2(1f, 0f); nRT.anchorMax = new Vector2(1f, 0f);
            nRT.pivot = new Vector2(1f, 0f);
            nRT.anchoredPosition = new Vector2(-24f, 20f);
            nRT.sizeDelta = new Vector2(180f, 40f);
            var nImg = nextGO.AddComponent<Image>();
            UITheme.ApplySlicedSprite(nImg, spBtn, UITheme.ForestGreen);
            nextButton = nextGO.AddComponent<Button>();
            nextButton.targetGraphic = nImg;
            UITheme.ConfigureButtonTransitions(nextButton, UITheme.ForestGreen);
            nextButton.onClick.AddListener(OnNextClicked);

            var nLblGO = new GameObject("Label");
            nLblGO.transform.SetParent(nextGO.transform, false);
            var nLblRT = nLblGO.AddComponent<RectTransform>();
            nLblRT.anchorMin = Vector2.zero; nLblRT.anchorMax = Vector2.one;
            nLblRT.offsetMin = Vector2.zero; nLblRT.offsetMax = Vector2.zero;
            nextButtonText = nLblGO.AddComponent<Text>();
            nextButtonText.font = font;
            nextButtonText.fontSize = 15;
            nextButtonText.fontStyle = FontStyle.Bold;
            nextButtonText.color = UITheme.ParchmentCream;
            nextButtonText.alignment = TextAnchor.MiddleCenter;
            nextButtonText.text = "Continue";
            nextButtonText.raycastTarget = false;

            cutsceneRoot.SetActive(false);
        }
    }
}
