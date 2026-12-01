using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FarmingSystem
{
    /// <summary>
    /// Motion-comic intro cutscene for Chapter 3: RICH EARTH & NIGHT RAIDERS.
    /// Introduces the Fertilizer / Soil Quality -> Crop Quality system and Night Raccoon Raids.
    /// </summary>
    public class Chapter3IntroCutsceneUI : MonoBehaviour
    {
        public static Chapter3IntroCutsceneUI Instance { get; private set; }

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

            StartCoroutine(ShowChapter3PopupThenInfoRoutine());
        }

        private IEnumerator ShowChapter3PopupThenInfoRoutine()
        {
            yield return StartCoroutine(PlayChapter3FlashTransition());

            cutsceneRoot.SetActive(true);
            cutsceneRoot.transform.SetAsLastSibling();
            AudioManager.Play(SFXType.UIOpen, 0.85f);
            ShowSlide(0);
        }

        private IEnumerator PlayChapter3FlashTransition()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                GameObject fc = GameObject.Find("FarmingCanvas");
                if (fc != null) canvas = fc.GetComponent<Canvas>();
            }
            if (canvas == null) yield break;

            Font font = UITheme.GetDefaultFont();

            var root = new GameObject("Chapter3FlashTransition");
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
            sRT.sizeDelta = new Vector2(860f, 180f);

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
            title.fontSize = 38;
            title.fontStyle = FontStyle.Bold;
            title.alignment = TextAnchor.MiddleCenter;
            title.color = UITheme.ParchmentCream;
            title.text = "CHAPTER 3: RICH EARTH & NIGHT RAIDERS";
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
            sub.text = "Enrich your soil for golden harvests—and guard your plots after dark.";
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

            slides.Add(new SlideEntry
            {
                graphic = Resources.Load<Sprite>("Chapter3/fertilizer_deluxe"),
                badge = "CHAPTER 3  •  SOIL QUALITY",
                title = "RICH EARTH & FERTILIZERS",
                narrative = "Clara's General Store now stocks Basic & Deluxe Fertilizers! Sprinkle them on tilled plots to enrich your soil to Rich or Pristine quality—boosting growth speed and crop value."
            });

            slides.Add(new SlideEntry
            {
                graphic = Resources.Load<Sprite>("UI/quality_gold"),
                badge = "CHAPTER 3  •  CROP GRADING",
                title = "SILVER & GOLD HARVESTS",
                narrative = "Crops grown in Rich soil harvest as ★ Silver Quality (+35% sell price), while Pristine soil produces ★★ Gold Quality (+85% sell price)! Sell them to the Street Vendor for huge profits."
            });

            slides.Add(new SlideEntry
            {
                graphic = Resources.Load<Sprite>("Chapter3/raccoon_flee_0"),
                badge = "CHAPTER 3  •  NIGHT EVENT",
                title = "BEWARE NIGHT RAIDERS!",
                narrative = "Word of your thriving farm has drawn hungry raccoons! Especially after dark (7:00 PM+), sneaky raccoons may creep into your garden to steal seeds and crops. Walk near or click them to scare them off!"
            });
        }

        private void ShowSlide(int index)
        {
            if (index < 0 || index >= slides.Count) return;

            var s = slides[index];
            if (slideImage != null)
            {
                slideImage.sprite = s.graphic;
                slideImage.enabled = s.graphic != null;
            }
            if (badgeText != null) badgeText.text = s.badge;
            if (titleText != null) titleText.text = s.title;
            if (counterText != null) counterText.text = $"{index + 1} / {slides.Count}";
            if (nextButtonText != null)
                nextButtonText.text = (index >= slides.Count - 1) ? "BEGIN CHAPTER 3  ▶" : "NEXT  ▶";

            if (typeRoutine != null) StopCoroutine(typeRoutine);
            fullNarrative = s.narrative;
            typeRoutine = StartCoroutine(TypeNarrativeRoutine(fullNarrative));
        }

        private IEnumerator TypeNarrativeRoutine(string text)
        {
            isTyping = true;
            if (narrativeText != null) narrativeText.text = "";

            for (int i = 0; i < text.Length; i++)
            {
                if (narrativeText != null) narrativeText.text = text.Substring(0, i + 1);
                yield return new WaitForSecondsRealtime(0.014f);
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

            AudioManager.Play(SFXType.UIClick, 0.8f);

            if (currentIndex < slides.Count - 1)
            {
                currentIndex++;
                ShowSlide(currentIndex);
            }
            else
            {
                FinishCutscene();
            }
        }

        private void FinishCutscene()
        {
            if (typeRoutine != null) StopCoroutine(typeRoutine);
            isTyping = false;

            if (cutsceneRoot != null)
                cutsceneRoot.SetActive(false);

            if (TimeManager.Instance != null)
                TimeManager.Instance.SetTimePaused(wasTimePaused);

            AudioManager.Play(SFXType.UIClose, 0.8f);

            if (InventoryUI.Instance != null)
            {
                InventoryUI.Instance.ShowNotification(
                    "Chapter 3 Active! Buy Fertilizer at Clara's Store & guard your plots at night!", true);
            }
        }

        private void BuildUI()
        {
            Font font = UITheme.GetDefaultFont();
            Sprite panelSprite = UITheme.LoadRuntimeSprite("ui_panel_parchment");
            Sprite btnSprite = UITheme.LoadRuntimeSprite("ui_button_chunky");

            cutsceneRoot = new GameObject("Chapter3IntroCutscene");
            cutsceneRoot.transform.SetParent(transform, false);
            var rootRt = cutsceneRoot.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            var backdrop = cutsceneRoot.AddComponent<Image>();
            backdrop.color = new Color(0.04f, 0.05f, 0.08f, 0.86f);

            var rootOverride = cutsceneRoot.AddComponent<Canvas>();
            rootOverride.overrideSorting = true;
            rootOverride.sortingOrder = 320;
            cutsceneRoot.AddComponent<GraphicRaycaster>();

            // Card
            GameObject card = new GameObject("Card");
            card.transform.SetParent(cutsceneRoot.transform, false);
            var cardRt = card.AddComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(680f, 440f);
            var cardImg = card.AddComponent<Image>();
            UITheme.ApplySlicedSprite(cardImg, panelSprite, UITheme.ParchmentCream);

            // Badge
            GameObject badgeObj = new GameObject("Badge");
            badgeObj.transform.SetParent(card.transform, false);
            var bRt = badgeObj.AddComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.5f, 1f); bRt.anchorMax = new Vector2(0.5f, 1f);
            bRt.pivot = new Vector2(0.5f, 1f);
            bRt.anchoredPosition = new Vector2(0f, -24f);
            bRt.sizeDelta = new Vector2(540f, 28f);
            badgeText = badgeObj.AddComponent<Text>();
            badgeText.font = font;
            badgeText.fontSize = 14;
            badgeText.fontStyle = FontStyle.Bold;
            badgeText.alignment = TextAnchor.MiddleCenter;
            badgeText.color = UITheme.ForestGreen;

            // Title
            GameObject titleObj = new GameObject("Title");
            titleObj.transform.SetParent(card.transform, false);
            var tRt = titleObj.AddComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.5f, 1f); tRt.anchorMax = new Vector2(0.5f, 1f);
            tRt.pivot = new Vector2(0.5f, 1f);
            tRt.anchoredPosition = new Vector2(0f, -54f);
            tRt.sizeDelta = new Vector2(600f, 40f);
            titleText = titleObj.AddComponent<Text>();
            titleText.font = font;
            titleText.fontSize = 26;
            titleText.fontStyle = FontStyle.Bold;
            titleText.alignment = TextAnchor.MiddleCenter;
            titleText.color = UITheme.DarkEspresso;

            // Graphic Frame + Art
            Sprite insetSprite = UITheme.LoadRuntimeSprite("ui_panel_inset");
            GameObject frameObj = new GameObject("SlideGraphicFrame");
            frameObj.transform.SetParent(card.transform, false);
            var fRt = frameObj.AddComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0.5f, 0.5f); fRt.anchorMax = new Vector2(0.5f, 0.5f);
            fRt.anchoredPosition = new Vector2(0f, 38f);
            fRt.sizeDelta = new Vector2(146f, 146f);
            var fImg = frameObj.AddComponent<Image>();
            UITheme.ApplySlicedSprite(fImg, insetSprite, new Color(0.22f, 0.16f, 0.12f, 0.95f));

            GameObject imgObj = new GameObject("SlideGraphic");
            imgObj.transform.SetParent(frameObj.transform, false);
            var iRt = imgObj.AddComponent<RectTransform>();
            iRt.anchorMin = Vector2.zero; iRt.anchorMax = Vector2.one;
            iRt.offsetMin = new Vector2(12f, 12f); iRt.offsetMax = new Vector2(-12f, -12f);
            slideImage = imgObj.AddComponent<Image>();
            slideImage.preserveAspect = true;

            // Narrative
            GameObject narObj = new GameObject("Narrative");
            narObj.transform.SetParent(card.transform, false);
            var nRt = narObj.AddComponent<RectTransform>();
            nRt.anchorMin = new Vector2(0.5f, 0f); nRt.anchorMax = new Vector2(0.5f, 0f);
            nRt.pivot = new Vector2(0.5f, 0f);
            nRt.anchoredPosition = new Vector2(0f, 88f);
            nRt.sizeDelta = new Vector2(580f, 96f);
            narrativeText = narObj.AddComponent<Text>();
            narrativeText.font = font;
            narrativeText.fontSize = 17;
            narrativeText.alignment = TextAnchor.MiddleCenter;
            narrativeText.color = UITheme.DarkEspresso;

            // Counter
            GameObject cntObj = new GameObject("Counter");
            cntObj.transform.SetParent(card.transform, false);
            var cRt = cntObj.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 0f); cRt.anchorMax = new Vector2(0f, 0f);
            cRt.pivot = new Vector2(0f, 0f);
            cRt.anchoredPosition = new Vector2(28f, 28f);
            cRt.sizeDelta = new Vector2(100f, 36f);
            counterText = cntObj.AddComponent<Text>();
            counterText.font = font;
            counterText.fontSize = 14;
            counterText.alignment = TextAnchor.MiddleLeft;
            counterText.color = UITheme.DarkEspresso;

            // Skip Button
            GameObject skipObj = new GameObject("SkipBtn");
            skipObj.transform.SetParent(card.transform, false);
            var sRt = skipObj.AddComponent<RectTransform>();
            sRt.anchorMin = new Vector2(1f, 1f); sRt.anchorMax = new Vector2(1f, 1f);
            sRt.pivot = new Vector2(1f, 1f);
            sRt.anchoredPosition = new Vector2(-18f, -18f);
            sRt.sizeDelta = new Vector2(84f, 32f);
            var sImg = skipObj.AddComponent<Image>();
            UITheme.ApplySlicedSprite(sImg, btnSprite, UITheme.WoodInset);
            skipButton = skipObj.AddComponent<Button>();
            skipButton.onClick.AddListener(FinishCutscene);
            var sTxtObj = new GameObject("Label");
            sTxtObj.transform.SetParent(skipObj.transform, false);
            var stRt = sTxtObj.AddComponent<RectTransform>();
            stRt.anchorMin = Vector2.zero; stRt.anchorMax = Vector2.one;
            stRt.offsetMin = Vector2.zero; stRt.offsetMax = Vector2.zero;
            var sTxt = sTxtObj.AddComponent<Text>();
            sTxt.font = font; sTxt.fontSize = 13; sTxt.fontStyle = FontStyle.Bold;
            sTxt.alignment = TextAnchor.MiddleCenter; sTxt.color = UITheme.ParchmentCream;
            sTxt.text = "SKIP";

            // Next Button
            GameObject nextObj = new GameObject("NextBtn");
            nextObj.transform.SetParent(card.transform, false);
            var nxRt = nextObj.AddComponent<RectTransform>();
            nxRt.anchorMin = new Vector2(1f, 0f); nxRt.anchorMax = new Vector2(1f, 0f);
            nxRt.pivot = new Vector2(1f, 0f);
            nxRt.anchoredPosition = new Vector2(-28f, 24f);
            nxRt.sizeDelta = new Vector2(210f, 44f);
            var nxImg = nextObj.AddComponent<Image>();
            UITheme.ApplySlicedSprite(nxImg, btnSprite, UITheme.ForestGreen);
            nextButton = nextObj.AddComponent<Button>();
            nextButton.onClick.AddListener(OnNextClicked);
            var nxTxtObj = new GameObject("Label");
            nxTxtObj.transform.SetParent(nextObj.transform, false);
            var nxtRt = nxTxtObj.AddComponent<RectTransform>();
            nxtRt.anchorMin = Vector2.zero; nxtRt.anchorMax = Vector2.one;
            nxtRt.offsetMin = Vector2.zero; nxtRt.offsetMax = Vector2.zero;
            nextButtonText = nxTxtObj.AddComponent<Text>();
            nextButtonText.font = font; nextButtonText.fontSize = 15; nextButtonText.fontStyle = FontStyle.Bold;
            nextButtonText.alignment = TextAnchor.MiddleCenter; nextButtonText.color = Color.white;
            nextButtonText.text = "NEXT  ▶";

            cutsceneRoot.SetActive(false);
        }
    }
}
