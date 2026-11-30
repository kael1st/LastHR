using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FarmingSystem
{
    /// <summary>
    /// Motion-comic cutscene for Stage 6 (The Syndicate Arrives / Daily Quota Decree).
    /// Matches the visual presentation of OpeningCutsceneController and VictoryCutsceneUI
    /// with Ken Burns pan/zoom, comic flash transitions, and typewriter narrative.
    /// </summary>
    public class Stage6CutsceneUI : MonoBehaviour
    {
        public static Stage6CutsceneUI Instance { get; private set; }

        private struct CutsceneEntry
        {
            public Sprite graphic;
            public string badge;
            public string title;
            public string narrative;
            public float startScale;
            public float endScale;
            public Vector2 startOffset;
            public Vector2 endOffset;
        }

        private GameObject cutsceneRoot;
        private RectTransform slideImageRect;
        private Image slideImage;
        private Image flashOverlay;
        private Text badgeText;
        private Text titleText;
        private Text narrativeText;
        private Text counterText;
        private Button nextButton;
        private Text nextButtonText;
        private Button skipButton;

        private readonly List<CutsceneEntry> slides = new List<CutsceneEntry>();
        private int currentIndex = 0;
        private float slideElapsed = 0f;
        private bool isTyping = false;
        private string fullNarrative = "";
        private Coroutine typeRoutine;
        private Coroutine flashRoutine;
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
                return;
            }

            if (slideImageRect != null && currentIndex >= 0 && currentIndex < slides.Count)
            {
                slideElapsed += Time.unscaledDeltaTime;
                var s = slides[currentIndex];
                float t = Mathf.Clamp01(slideElapsed / 10f);
                float smoothT = Mathf.SmoothStep(0f, 1f, t);
                float scale = Mathf.Lerp(s.startScale, s.endScale, smoothT);
                slideImageRect.localScale = new Vector3(scale, scale, 1f);
                slideImageRect.anchoredPosition = Vector2.Lerp(s.startOffset, s.endOffset, smoothT);
            }
        }

        public void Show()
        {
            if (cutsceneRoot == null) BuildUI();
            if (cutsceneRoot == null) return;

            // Close any open shop/dialogue modals so the cutscene has clean focus
            if (VendorUI.Instance != null && VendorUI.Instance.IsOpen) VendorUI.Instance.CloseVendor();
            if (GeneralStoreUI.Instance != null && GeneralStoreUI.Instance.IsOpen) GeneralStoreUI.Instance.CloseStore();
            if (DialogueUI.Instance != null && DialogueUI.Instance.IsOpen) DialogueUI.Instance.CloseDialogue();

            PopulateSlides();
            currentIndex = 0;

            if (TimeManager.Instance != null)
            {
                wasTimePaused = TimeManager.Instance.IsTimePaused;
                TimeManager.Instance.SetTimePaused(true);
            }

            cutsceneRoot.transform.SetAsLastSibling();
            cutsceneRoot.SetActive(true);
            AudioManager.Play(SFXType.UIOpen, 0.9f);
            DisplaySlide(0);
        }

        private void PopulateSlides()
        {
            slides.Clear();

            long firstTarget = QuotaManager.Instance != null ? QuotaManager.Instance.CalculateQuotaTarget(1) : 75;

            slides.Add(new CutsceneEntry
            {
                graphic = LoadCutsceneSprite("Cutscene/stage6_1_syndicate_envoy"),
                badge = "CHAPTER 1  •  THE SYNDICATE ARRIVES",
                title = "THE SYNDICATE'S DECREE",
                narrative = "As dusk settles over Willowbrook, an Agricultural Syndicate inspector nails a crimson-sealed mandate to the village board. Your peaceful grace period is over—every active day now demands a Daily Quota.",
                startScale = 1.04f,
                endScale = 1.14f,
                startOffset = new Vector2(-14f, -6f),
                endOffset = new Vector2(14f, 6f)
            });

            slides.Add(new CutsceneEntry
            {
                graphic = LoadCutsceneSprite("Cutscene/stage6_2_daily_resolve"),
                badge = "CHAPTER 1  •  DAILY SURVIVAL",
                title = "EVERY HARVEST COUNTS",
                narrative = $"Sell harvested crops to meet each day's target (starting at {firstTarget:N0} G today) before nightfall, or lose your homestead. Plan wisely, trade with Clara, and keep your Pocket Watch close.",
                startScale = 1.05f,
                endScale = 1.15f,
                startOffset = new Vector2(14f, -8f),
                endOffset = new Vector2(-12f, 8f)
            });
        }

        private static Sprite LoadCutsceneSprite(string resourcePath)
        {
            Sprite sp = Resources.Load<Sprite>(resourcePath);
            if (sp != null) return sp;

            Texture2D tex = Resources.Load<Texture2D>(resourcePath);
            if (tex != null)
            {
                return Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            }
            return null;
        }

        private void DisplaySlide(int index)
        {
            if (index < 0 || index >= slides.Count) return;
            currentIndex = index;
            slideElapsed = 0f;

            var s = slides[index];
            if (slideImage != null)
            {
                slideImage.sprite = s.graphic;
                slideImage.color = s.graphic != null ? Color.white : new Color(0.16f, 0.11f, 0.08f, 1f);
            }
            if (slideImageRect != null)
            {
                slideImageRect.localScale = new Vector3(s.startScale, s.startScale, 1f);
                slideImageRect.anchoredPosition = s.startOffset;
            }

            if (badgeText != null) badgeText.text = s.badge;
            if (titleText != null) titleText.text = s.title;
            if (counterText != null) counterText.text = $"{index + 1} / {slides.Count}";
            if (nextButtonText != null)
                nextButtonText.text = index >= slides.Count - 1 ? "BEGIN DAILY QUOTA" : "NEXT  ▶";

            if (flashRoutine != null) StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(PlayFlash());

            if (typeRoutine != null) StopCoroutine(typeRoutine);
            fullNarrative = s.narrative;
            typeRoutine = StartCoroutine(TypeNarrative(fullNarrative));
        }

        private IEnumerator PlayFlash()
        {
            if (flashOverlay == null) yield break;
            float elapsed = 0f;
            float duration = 0.28f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float a = Mathf.Lerp(0.45f, 0f, elapsed / duration);
                flashOverlay.color = new Color(1f, 0.96f, 0.88f, a);
                yield return null;
            }
            flashOverlay.color = new Color(1f, 0.96f, 0.88f, 0f);
        }

        private IEnumerator TypeNarrative(string text)
        {
            isTyping = true;
            if (narrativeText != null) narrativeText.text = "";

            float shown = 0f;
            while (shown < text.Length)
            {
                shown += Time.unscaledDeltaTime * 70f;
                int count = Mathf.Clamp(Mathf.FloorToInt(shown), 0, text.Length);
                if (narrativeText != null) narrativeText.text = text.Substring(0, count);
                yield return null;
            }

            if (narrativeText != null) narrativeText.text = text;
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
            if (currentIndex < slides.Count - 1)
            {
                DisplaySlide(currentIndex + 1);
            }
            else
            {
                FinishCutscene();
            }
        }

        private void FinishCutscene()
        {
            if (typeRoutine != null) StopCoroutine(typeRoutine);
            if (flashRoutine != null) StopCoroutine(flashRoutine);
            isTyping = false;

            if (cutsceneRoot != null)
                cutsceneRoot.SetActive(false);

            if (TimeManager.Instance != null && !wasTimePaused)
                TimeManager.Instance.SetTimePaused(false);

            AudioManager.Play(SFXType.UIClick, 0.9f);

            if (Chapter1ProgressionManager.Instance != null)
                Chapter1ProgressionManager.Instance.CompleteStage6AndActivateQuota();
        }

        private void BuildUI()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) canvas = FindObjectOfType<Canvas>();
            if (canvas == null) return;

            Transform existing = canvas.transform.Find("Stage6CutscenePanel");
            if (existing != null) Destroy(existing.gameObject);

            Font font = UITheme.GetDefaultFont();
            Sprite spPanelWood = UITheme.LoadRuntimeSprite("ui_panel_wood");
            Sprite spBtnChunky = UITheme.LoadRuntimeSprite("ui_button_chunky");

            cutsceneRoot = new GameObject("Stage6CutscenePanel");
            cutsceneRoot.transform.SetParent(canvas.transform, false);
            var rootRT = cutsceneRoot.AddComponent<RectTransform>();
            rootRT.anchorMin = Vector2.zero; rootRT.anchorMax = Vector2.one;
            rootRT.offsetMin = Vector2.zero; rootRT.offsetMax = Vector2.zero;

            var overrideCanvas = cutsceneRoot.AddComponent<Canvas>();
            overrideCanvas.overrideSorting = true;
            overrideCanvas.sortingOrder = 250;
            cutsceneRoot.AddComponent<GraphicRaycaster>();

            var bgDim = cutsceneRoot.AddComponent<Image>();
            bgDim.color = new Color(0.05f, 0.04f, 0.03f, 0.94f);

            // Slide Card Container
            var card = new GameObject("SlideCard");
            card.transform.SetParent(cutsceneRoot.transform, false);
            var cardRT = card.AddComponent<RectTransform>();
            cardRT.anchorMin = new Vector2(0.5f, 0.5f); cardRT.anchorMax = new Vector2(0.5f, 0.5f);
            cardRT.sizeDelta = new Vector2(960f, 620f);
            var cardImg = card.AddComponent<Image>();
            UITheme.ApplySlicedSprite(cardImg, spPanelWood, Color.white);

            // Masked Artwork Frame (top 16:9 area)
            var frame = new GameObject("ArtworkFrame");
            frame.transform.SetParent(card.transform, false);
            var frameRT = frame.AddComponent<RectTransform>();
            frameRT.anchorMin = new Vector2(0.5f, 1f); frameRT.anchorMax = new Vector2(0.5f, 1f);
            frameRT.pivot = new Vector2(0.5f, 1f);
            frameRT.anchoredPosition = new Vector2(0f, -20f);
            frameRT.sizeDelta = new Vector2(900f, 380f);
            frame.AddComponent<RectMask2D>();
            var frameBg = frame.AddComponent<Image>();
            frameBg.color = UITheme.WoodInset;

            var imgGO = new GameObject("SlideImage");
            imgGO.transform.SetParent(frame.transform, false);
            slideImageRect = imgGO.AddComponent<RectTransform>();
            slideImageRect.anchorMin = Vector2.zero; slideImageRect.anchorMax = Vector2.one;
            slideImageRect.offsetMin = Vector2.zero; slideImageRect.offsetMax = Vector2.zero;
            slideImage = imgGO.AddComponent<Image>();
            slideImage.preserveAspect = false;

            var flashGO = new GameObject("FlashOverlay");
            flashGO.transform.SetParent(frame.transform, false);
            var flashRT = flashGO.AddComponent<RectTransform>();
            flashRT.anchorMin = Vector2.zero; flashRT.anchorMax = Vector2.one;
            flashRT.offsetMin = Vector2.zero; flashRT.offsetMax = Vector2.zero;
            flashOverlay = flashGO.AddComponent<Image>();
            flashOverlay.color = new Color(1f, 0.96f, 0.88f, 0f);
            flashOverlay.raycastTarget = false;

            // Chapter Badge
            var badgeGO = new GameObject("BadgeText");
            badgeGO.transform.SetParent(card.transform, false);
            var bRT = badgeGO.AddComponent<RectTransform>();
            bRT.anchorMin = new Vector2(0f, 1f); bRT.anchorMax = new Vector2(1f, 1f);
            bRT.pivot = new Vector2(0.5f, 1f);
            bRT.anchoredPosition = new Vector2(0f, -412f);
            bRT.sizeDelta = new Vector2(-60f, 20f);
            badgeText = badgeGO.AddComponent<Text>();
            badgeText.font = font;
            badgeText.fontSize = 12;
            badgeText.fontStyle = FontStyle.Bold;
            badgeText.color = UITheme.HarvestGoldLight;

            // Title
            var titleGO = new GameObject("TitleText");
            titleGO.transform.SetParent(card.transform, false);
            var tRT = titleGO.AddComponent<RectTransform>();
            tRT.anchorMin = new Vector2(0f, 1f); tRT.anchorMax = new Vector2(1f, 1f);
            tRT.pivot = new Vector2(0.5f, 1f);
            tRT.anchoredPosition = new Vector2(0f, -434f);
            tRT.sizeDelta = new Vector2(-60f, 30f);
            titleText = titleGO.AddComponent<Text>();
            titleText.font = font;
            titleText.fontSize = 22;
            titleText.fontStyle = FontStyle.Bold;
            titleText.color = UITheme.ParchmentCream;
            UITheme.AddTextShadow(titleGO, 1.5f, -1.5f, 0.8f);

            // Narrative
            var narGO = new GameObject("NarrativeText");
            narGO.transform.SetParent(card.transform, false);
            var nRT = narGO.AddComponent<RectTransform>();
            nRT.anchorMin = new Vector2(0f, 0f); nRT.anchorMax = new Vector2(1f, 1f);
            nRT.offsetMin = new Vector2(30f, 68f);
            nRT.offsetMax = new Vector2(-30f, -470f);
            narrativeText = narGO.AddComponent<Text>();
            narrativeText.font = font;
            narrativeText.fontSize = 16;
            narrativeText.color = UITheme.ParchmentBeige;
            narrativeText.alignment = TextAnchor.UpperLeft;

            // Slide Counter
            var cntGO = new GameObject("CounterText");
            cntGO.transform.SetParent(card.transform, false);
            var cRT = cntGO.AddComponent<RectTransform>();
            cRT.anchorMin = new Vector2(0f, 0f); cRT.anchorMax = new Vector2(0f, 0f);
            cRT.pivot = new Vector2(0f, 0f);
            cRT.anchoredPosition = new Vector2(30f, 22f);
            cRT.sizeDelta = new Vector2(120f, 28f);
            counterText = cntGO.AddComponent<Text>();
            counterText.font = font;
            counterText.fontSize = 14;
            counterText.color = UITheme.ParchmentDark;
            counterText.alignment = TextAnchor.MiddleLeft;

            // Next / Begin Button
            var nextGO = new GameObject("NextButton");
            nextGO.transform.SetParent(card.transform, false);
            var nbRT = nextGO.AddComponent<RectTransform>();
            nbRT.anchorMin = new Vector2(1f, 0f); nbRT.anchorMax = new Vector2(1f, 0f);
            nbRT.pivot = new Vector2(1f, 0f);
            nbRT.anchoredPosition = new Vector2(-28f, 18f);
            nbRT.sizeDelta = new Vector2(220f, 40f);
            var nbImg = nextGO.AddComponent<Image>();
            UITheme.ApplySlicedSprite(nbImg, spBtnChunky, UITheme.ForestGreen);
            nextButton = nextGO.AddComponent<Button>();
            nextButton.targetGraphic = nbImg;
            UITheme.ConfigureButtonTransitions(nextButton, UITheme.ForestGreen);
            nextButton.onClick.AddListener(OnNextClicked);

            var nbTxtGO = new GameObject("Text");
            nbTxtGO.transform.SetParent(nextGO.transform, false);
            var nbtRT = nbTxtGO.AddComponent<RectTransform>();
            nbtRT.anchorMin = Vector2.zero; nbtRT.anchorMax = Vector2.one;
            nbtRT.offsetMin = Vector2.zero; nbtRT.offsetMax = Vector2.zero;
            nextButtonText = nbTxtGO.AddComponent<Text>();
            nextButtonText.font = font;
            nextButtonText.fontSize = 14;
            nextButtonText.fontStyle = FontStyle.Bold;
            nextButtonText.alignment = TextAnchor.MiddleCenter;
            nextButtonText.color = UITheme.ParchmentCream;
            nextButtonText.raycastTarget = false;

            // Skip Button
            var skipGO = new GameObject("SkipButton");
            skipGO.transform.SetParent(card.transform, false);
            var sbRT = skipGO.AddComponent<RectTransform>();
            sbRT.anchorMin = new Vector2(1f, 0f); sbRT.anchorMax = new Vector2(1f, 0f);
            sbRT.pivot = new Vector2(1f, 0f);
            sbRT.anchoredPosition = new Vector2(-260f, 18f);
            sbRT.sizeDelta = new Vector2(100f, 40f);
            var sbImg = skipGO.AddComponent<Image>();
            UITheme.ApplySlicedSprite(sbImg, spBtnChunky, UITheme.WoodMedium);
            skipButton = skipGO.AddComponent<Button>();
            skipButton.targetGraphic = sbImg;
            UITheme.ConfigureButtonTransitions(skipButton, UITheme.WoodMedium);
            skipButton.onClick.AddListener(FinishCutscene);

            var sbTxtGO = new GameObject("Text");
            sbTxtGO.transform.SetParent(skipGO.transform, false);
            var sbtRT = sbTxtGO.AddComponent<RectTransform>();
            sbtRT.anchorMin = Vector2.zero; sbtRT.anchorMax = Vector2.one;
            sbtRT.offsetMin = Vector2.zero; sbtRT.offsetMax = Vector2.zero;
            var sbt = sbTxtGO.AddComponent<Text>();
            sbt.font = font;
            sbt.fontSize = 13;
            sbt.fontStyle = FontStyle.Bold;
            sbt.alignment = TextAnchor.MiddleCenter;
            sbt.color = UITheme.ParchmentBeige;
            sbt.text = "SKIP";
            sbt.raycastTarget = false;

            cutsceneRoot.SetActive(false);
        }
    }
}
