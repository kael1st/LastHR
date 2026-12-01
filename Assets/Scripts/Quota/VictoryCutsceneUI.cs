using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FarmingSystem
{
    /// <summary>
    /// Displays the Victory Cutscene when all 5 quotas are completed,
    /// showing the player and villagers living happily together, followed by
    /// a celebratory summary screen with Play Again and Main Menu options.
    /// </summary>
    public class VictoryCutsceneUI : MonoBehaviour
    {
        public static VictoryCutsceneUI Instance { get; private set; }

        [Header("Narrative Slides Configuration")]
        [SerializeField] private List<CutsceneSlide> slides = new List<CutsceneSlide>();

        [Tooltip("Optional player sprite shown in the fallback celebration diorama.")]
        [SerializeField] private Sprite playerSprite;

        [Header("Animation Settings")]
        [SerializeField] private float fadeDuration = 0.25f;
        [SerializeField] private float kenBurnsDuration = 10f;
        [SerializeField] private float typewriterCharsPerSec = 70f;

        // Runtime-built UI references
        private GameObject cutsceneRoot;
        private RectTransform slideCardRect;
        private CanvasGroup slideCardCanvasGroup;
        private RectTransform slideImageRect;
        private Image slideImage;
        private GameObject dioramaRoot;
        private readonly List<RectTransform> animatedCharacters = new List<RectTransform>();
        private readonly List<float> animatedBaseY = new List<float>();
        private Image flashOverlay;
        private Text chapterBadgeText;
        private RectTransform titleRect;
        private Text titleText;
        private RectTransform titleAccentLine;
        private CanvasGroup narrativeCanvasGroup;
        private Text narrativeText;
        private Text slideCounterText;
        private Button nextButton;
        private Text nextButtonText;
        private Button skipButton;

        // Summary modal references
        private GameObject summaryModalRoot;
        private Text summaryQuotasText;
        private Text summaryGoldText;
        private Text summaryDaysText;
        private Button playAgainButton;
        private Button mainMenuButton;

        private int currentSlideIndex = 0;
        private bool isTransitioning = false;
        private bool isShowingSummary = false;
        private bool isTyping = false;
        private string fullNarrative = "";
        private float slideElapsed = 0f;
        private Coroutine activeTransitionRoutine;
        private Coroutine activeTypeRoutine;

        private int pendingQuotasCompleted = 5;
        private long pendingTotalGold = 0;
        private int pendingDaysTaken = 1;

        private struct SlideMotionPreset
        {
            public float startScale;
            public float endScale;
            public Vector2 startOffset;
            public Vector2 endOffset;
            public float flashPeak;
        }

        private static readonly SlideMotionPreset[] MotionPresets =
        {
            new SlideMotionPreset { startScale = 1.04f, endScale = 1.14f, startOffset = new Vector2(-14f, -6f), endOffset = new Vector2(14f, 6f), flashPeak = 0.45f },
            new SlideMotionPreset { startScale = 1.05f, endScale = 1.15f, startOffset = new Vector2(16f, -8f), endOffset = new Vector2(-14f, 8f), flashPeak = 0.35f },
            new SlideMotionPreset { startScale = 1.03f, endScale = 1.14f, startOffset = new Vector2(0f, -10f), endOffset = new Vector2(0f, 8f), flashPeak = 0.40f },
        };

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            if (cutsceneRoot == null)
            {
                BuildVictoryUI();
            }

            if (cutsceneRoot != null)
            {
                cutsceneRoot.SetActive(false);
            }

            if (QuotaManager.Instance != null)
            {
                QuotaManager.Instance.OnVictory += ShowVictoryCutscene;
            }
        }

        private void OnDestroy()
        {
            if (QuotaManager.Instance != null)
            {
                QuotaManager.Instance.OnVictory -= ShowVictoryCutscene;
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (cutsceneRoot == null || !cutsceneRoot.activeInHierarchy || isShowingSummary)
                return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                OnSkipClicked();
                return;
            }

            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.RightArrow))
            {
                OnNextClicked();
                return;
            }

            if (slideImageRect != null)
            {
                slideElapsed += Time.unscaledDeltaTime;
                var preset = GetPreset(currentSlideIndex);
                float t = Mathf.Clamp01(slideElapsed / Mathf.Max(1f, kenBurnsDuration));
                float smoothT = Mathf.SmoothStep(0f, 1f, t);

                float scale = Mathf.Lerp(preset.startScale, preset.endScale, smoothT);
                Vector2 offset = Vector2.Lerp(preset.startOffset, preset.endOffset, smoothT);

                slideImageRect.localScale = new Vector3(scale, scale, 1f);
                slideImageRect.anchoredPosition = offset;
            }

            // Gentle joyful bobbing for the player and villagers in the diorama
            if (dioramaRoot != null && dioramaRoot.activeSelf)
            {
                float time = Time.unscaledTime;
                for (int i = 0; i < animatedCharacters.Count; i++)
                {
                    var rt = animatedCharacters[i];
                    if (rt == null) continue;
                    float bob = Mathf.Abs(Mathf.Sin(time * 3.2f + i * 0.9f)) * 6f;
                    var pos = rt.anchoredPosition;
                    pos.y = animatedBaseY[i] + bob;
                    rt.anchoredPosition = pos;
                }
            }
        }

        public void ShowVictoryCutscene(int quotasCompleted, long totalGoldContributed, int daysTaken)
        {
            pendingQuotasCompleted = quotasCompleted;
            pendingTotalGold = totalGoldContributed;
            pendingDaysTaken = daysTaken;

            if (cutsceneRoot == null)
            {
                BuildVictoryUI();
            }

            if (cutsceneRoot == null) return;

            EnsureDefaultSlides();

            isShowingSummary = false;
            isTransitioning = false;
            currentSlideIndex = 0;

            if (slideCardRect != null) slideCardRect.gameObject.SetActive(true);
            if (skipButton != null) skipButton.gameObject.SetActive(true);
            if (summaryModalRoot != null) summaryModalRoot.SetActive(false);

            cutsceneRoot.SetActive(true);
            cutsceneRoot.transform.SetAsLastSibling();

            DisplaySlide(0, immediate: true);
        }

        public void HideVictoryUI()
        {
            StopTypewriter();
            if (activeTransitionRoutine != null)
            {
                StopCoroutine(activeTransitionRoutine);
                activeTransitionRoutine = null;
            }
            if (cutsceneRoot != null)
            {
                cutsceneRoot.SetActive(false);
            }
        }

        public void SetSlideGraphics(Sprite[] graphics)
        {
            EnsureDefaultSlides();
            if (graphics == null || slides == null) return;
            for (int i = 0; i < graphics.Length && i < slides.Count; i++)
            {
                slides[i].slideGraphic = graphics[i];
            }
        }

        private void EnsureDefaultSlides()
        {
            var defaults = new List<CutsceneSlide>
            {
                new CutsceneSlide(
                    "DEBT CLEARED — FREEDOM AT LAST",
                    "The final Syndicate tribute is delivered, and the heavy ledger snaps shut for good. With your contract stamped PAID IN FULL, the farmstead, the soil, and every golden sunrise are finally yours."
                ),
                new CutsceneSlide(
                    "A FEAST IN WILLOWBROOK",
                    "Word spreads quickly through the square. The baker, the carpenter, the herbalist, and neighbors old and new gather around a long table of fresh bread and harvest fruit, laughing and celebrating together."
                ),
                new CutsceneSlide(
                    "HAPPILY EVER AFTER",
                    "Seasons now pass in gentle peace. Side by side with the villagers who became your family, you tend blooming fields under warm golden skies—living the joyful life you built together."
                )
            };

            if (slides == null || slides.Count == 0)
            {
                slides = defaults;
            }
            else
            {
                // Preserve any editor-assigned graphics while ensuring text is populated if empty
                for (int i = 0; i < defaults.Count; i++)
                {
                    if (i >= slides.Count)
                    {
                        slides.Add(defaults[i]);
                    }
                    else
                    {
                        if (string.IsNullOrEmpty(slides[i].title)) slides[i].title = defaults[i].title;
                        if (string.IsNullOrEmpty(slides[i].narrative)) slides[i].narrative = defaults[i].narrative;
                    }
                }
            }

            string[] resourcePaths =
            {
                "Cutscene/victory_1_debt_cleared",
                "Cutscene/victory_2_village_feast",
                "Cutscene/victory_3_happily_ever_after"
            };
            for (int i = 0; i < slides.Count && i < resourcePaths.Length; i++)
            {
                if (slides[i].slideGraphic == null)
                {
                    slides[i].slideGraphic = Resources.Load<Sprite>(resourcePaths[i]);
                }
            }
        }

        private void DisplaySlide(int index, bool immediate)
        {
            if (slides == null || index < 0 || index >= slides.Count)
            {
                ShowSummaryModal();
                return;
            }

            if (activeTransitionRoutine != null)
            {
                StopCoroutine(activeTransitionRoutine);
                activeTransitionRoutine = null;
            }

            if (immediate)
            {
                ApplySlideContent(slides[index], index);
                if (slideCardCanvasGroup != null) slideCardCanvasGroup.alpha = 1f;
                if (slideCardRect != null)
                {
                    slideCardRect.anchoredPosition = Vector2.zero;
                    slideCardRect.localScale = Vector3.one;
                }
                StartComicRevealEffects(index);
            }
            else
            {
                activeTransitionRoutine = StartCoroutine(ComicPanelTransitionRoutine(slides[index], index));
            }
        }

        private IEnumerator ComicPanelTransitionRoutine(CutsceneSlide slide, int index)
        {
            isTransitioning = true;
            StopTypewriter();

            float outDur = Mathf.Max(0.12f, fadeDuration * 0.75f);
            float inDur = Mathf.Max(0.22f, fadeDuration * 1.25f);

            float t = 0f;
            while (t < outDur)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / outDur);
                float ease = p * p;

                if (slideCardCanvasGroup != null)
                    slideCardCanvasGroup.alpha = Mathf.Lerp(1f, 0f, ease);

                if (slideCardRect != null)
                {
                    slideCardRect.anchoredPosition = new Vector2(Mathf.Lerp(0f, -45f, ease), 0f);
                    float s = Mathf.Lerp(1f, 0.96f, ease);
                    slideCardRect.localScale = new Vector3(s, s, 1f);
                }

                yield return null;
            }

            ApplySlideContent(slide, index);
            StartComicRevealEffects(index);

            t = 0f;
            while (t < inDur)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / inDur);
                float ease = 1f - Mathf.Pow(1f - p, 3f);

                if (slideCardCanvasGroup != null)
                    slideCardCanvasGroup.alpha = Mathf.Lerp(0f, 1f, ease);

                if (slideCardRect != null)
                {
                    slideCardRect.anchoredPosition = new Vector2(Mathf.Lerp(55f, 0f, ease), 0f);
                    float s = Mathf.Lerp(0.94f, 1f, ease);
                    slideCardRect.localScale = new Vector3(s, s, 1f);
                }

                yield return null;
            }

            if (slideCardCanvasGroup != null) slideCardCanvasGroup.alpha = 1f;
            if (slideCardRect != null)
            {
                slideCardRect.anchoredPosition = Vector2.zero;
                slideCardRect.localScale = Vector3.one;
            }

            isTransitioning = false;
            activeTransitionRoutine = null;
        }

        private void StartComicRevealEffects(int index)
        {
            slideElapsed = 0f;

            // Vary victory cutscene BGM: triumphant fanfare on Debt Cleared, warm peaceful on Feast & Happily Ever After
            BGMTrack targetBgm = index == 0 ? BGMTrack.CutsceneTriumph : BGMTrack.CutsceneCalm;
            AudioManager.EnsureInstance().PlayBGM(targetBgm, index == 0 ? 0.8f : 1.4f);
            if (index == 0)
                AudioManager.Play(SFXType.QuotaMet, 0.9f);
            else
                AudioManager.Play(SFXType.CutsceneFlash, 0.75f);

            if (slideImageRect != null)
            {
                var preset = GetPreset(index);
                slideImageRect.localScale = new Vector3(preset.startScale, preset.startScale, 1f);
                slideImageRect.anchoredPosition = preset.startOffset;
            }

            StartCoroutine(AnimateComicAccentsRoutine(GetPreset(index).flashPeak));
            StartTypewriter();
        }

        private IEnumerator AnimateComicAccentsRoutine(float flashPeak)
        {
            float dur = 0.34f;
            float t = 0f;

            if (flashOverlay != null)
                flashOverlay.color = new Color(1f, 0.96f, 0.85f, flashPeak);

            if (titleAccentLine != null)
                titleAccentLine.localScale = new Vector3(0f, 1f, 1f);

            if (titleRect != null)
                titleRect.anchoredPosition = new Vector2(-24f, titleRect.anchoredPosition.y);

            if (narrativeCanvasGroup != null)
                narrativeCanvasGroup.alpha = 0f;

            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / dur);
                float ease = 1f - Mathf.Pow(1f - p, 3f);

                if (flashOverlay != null)
                {
                    float flashAlpha = Mathf.Lerp(flashPeak, 0f, Mathf.Pow(p, 0.65f));
                    flashOverlay.color = new Color(1f, 0.96f, 0.85f, flashAlpha);
                }

                if (titleAccentLine != null)
                    titleAccentLine.localScale = new Vector3(ease, 1f, 1f);

                if (titleRect != null)
                    titleRect.anchoredPosition = new Vector2(Mathf.Lerp(-24f, 0f, ease), titleRect.anchoredPosition.y);

                if (narrativeCanvasGroup != null)
                    narrativeCanvasGroup.alpha = Mathf.Clamp01((p - 0.15f) / 0.65f);

                yield return null;
            }

            if (flashOverlay != null) flashOverlay.color = new Color(1f, 0.96f, 0.85f, 0f);
            if (titleAccentLine != null) titleAccentLine.localScale = Vector3.one;
            if (narrativeCanvasGroup != null) narrativeCanvasGroup.alpha = 1f;
        }

        private void StartTypewriter()
        {
            StopTypewriter();
            if (narrativeText == null || string.IsNullOrEmpty(fullNarrative)) return;
            activeTypeRoutine = StartCoroutine(TypewriterRoutine());
        }

        private void StopTypewriter()
        {
            if (activeTypeRoutine != null)
            {
                StopCoroutine(activeTypeRoutine);
                activeTypeRoutine = null;
            }
            isTyping = false;
        }

        private IEnumerator TypewriterRoutine()
        {
            isTyping = true;
            narrativeText.text = "";
            float charCount = 0f;
            int lastSfxLen = 0;

            while (charCount < fullNarrative.Length)
            {
                charCount += Time.unscaledDeltaTime * typewriterCharsPerSec;
                int len = Mathf.Clamp(Mathf.FloorToInt(charCount), 0, fullNarrative.Length);
                if (len > lastSfxLen && (len - lastSfxLen >= 3 || len == 1))
                {
                    if (len <= fullNarrative.Length && !char.IsWhiteSpace(fullNarrative[len - 1]))
                        AudioManager.Play(SFXType.UITypewriter, 0.35f, 0.08f);
                    lastSfxLen = len;
                }
                narrativeText.text = fullNarrative.Substring(0, len);
                yield return null;
            }

            narrativeText.text = fullNarrative;
            isTyping = false;
            activeTypeRoutine = null;
        }

        private void ApplySlideContent(CutsceneSlide slide, int index)
        {
            if (titleText != null)
                titleText.text = slide.title;

            fullNarrative = slide.narrative ?? "";
            if (narrativeText != null)
                narrativeText.text = fullNarrative;

            if (slideCounterText != null)
                slideCounterText.text = $"{index + 1} / {slides.Count}";

            if (chapterBadgeText != null)
                chapterBadgeText.text = $"EPILOGUE {index + 1:00}  •  WILLOWBROOK";

            if (slideImage != null)
            {
                if (slide.slideGraphic != null)
                {
                    slideImage.sprite = slide.slideGraphic;
                    slideImage.enabled = true;
                    if (dioramaRoot != null) dioramaRoot.SetActive(false);
                }
                else
                {
                    slideImage.enabled = false;
                    if (dioramaRoot != null) dioramaRoot.SetActive(true);
                }
            }

            if (nextButtonText != null)
            {
                nextButtonText.text = (index >= slides.Count - 1) ? "— ✦   CELEBRATE   ✦ —" : "CONTINUE  →";
            }
        }

        private static SlideMotionPreset GetPreset(int index)
        {
            if (MotionPresets.Length == 0)
                return new SlideMotionPreset { startScale = 1.04f, endScale = 1.12f, flashPeak = 0.35f };
            return MotionPresets[Mathf.Clamp(index, 0, MotionPresets.Length - 1)];
        }

        public void OnNextClicked()
        {
            if (isTransitioning || isShowingSummary) return;
            AudioManager.Play(SFXType.UIClick, 0.85f);

            if (isTyping)
            {
                StopTypewriter();
                if (narrativeText != null) narrativeText.text = fullNarrative;
                return;
            }

            currentSlideIndex++;
            if (currentSlideIndex >= slides.Count)
            {
                ShowSummaryModal();
            }
            else
            {
                DisplaySlide(currentSlideIndex, immediate: false);
            }
        }

        public void OnSkipClicked()
        {
            if (isShowingSummary) return;
            AudioManager.Play(SFXType.UIClick, 0.85f);
            StopTypewriter();
            if (activeTransitionRoutine != null)
            {
                StopCoroutine(activeTransitionRoutine);
                activeTransitionRoutine = null;
            }
            isTransitioning = false;
            ShowSummaryModal();
        }

        private void ShowSummaryModal()
        {
            isShowingSummary = true;
            if (slideCardRect != null) slideCardRect.gameObject.SetActive(false);
            if (skipButton != null) skipButton.gameObject.SetActive(false);

            if (summaryQuotasText != null)
                summaryQuotasText.text = $"Quotas Completed: <b>{pendingQuotasCompleted} / {pendingQuotasCompleted}</b>";
            if (summaryGoldText != null)
                summaryGoldText.text = $"Total Gold Delivered: <color=#F5C451><b>{pendingTotalGold:N0} G</b></color>";
            if (summaryDaysText != null)
                summaryDaysText.text = $"Days to Freedom: <b>{pendingDaysTaken} Days</b>";

            if (summaryModalRoot != null)
            {
                summaryModalRoot.SetActive(true);
            }
        }

        private void OnPlayAgainClicked()
        {
            AudioManager.Play(SFXType.UIClick);
            if (QuotaManager.Instance != null)
            {
                QuotaManager.Instance.RestartRun();
            }
            else
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(
                    UnityEngine.SceneManagement.SceneManager.GetActiveScene().name
                );
            }
        }

        private void OnMainMenuClicked()
        {
            AudioManager.Play(SFXType.UIClick);
            if (QuotaManager.Instance != null)
            {
                QuotaManager.Instance.ReturnToMainMenu();
            }
            else
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
            }
        }

        public void BuildVictoryUI()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) canvas = FindObjectOfType<Canvas>();
            if (canvas == null) return;

            Transform existing = canvas.transform.Find("VictoryCutscenePanel");
            if (existing != null) Destroy(existing.gameObject);

            Font defaultFont = UITheme.GetDefaultFont();
            Sprite spPanelWood = UITheme.LoadRuntimeSprite("ui_panel_wood");
            Sprite spHeaderWood = UITheme.LoadRuntimeSprite("ui_header_wood");
            Sprite spPanelInset = UITheme.LoadRuntimeSprite("ui_panel_inset");
            Sprite spBtnChunky = UITheme.LoadRuntimeSprite("ui_button_chunky");
            Sprite spPill = UITheme.LoadRuntimeSprite("ui_pill");

            Color obsidianBg = new Color(0.07f, 0.045f, 0.03f, 0.98f);
            Color goldLight = new Color(0.98f, 0.88f, 0.55f, 1f);
            Color goldAccent = new Color(0.85f, 0.62f, 0.26f, 1f);
            Color espressoInk = new Color(0.11f, 0.07f, 0.05f, 1f);

            // Full-screen root
            cutsceneRoot = new GameObject("VictoryCutscenePanel");
            cutsceneRoot.transform.SetParent(canvas.transform, false);
            var rootRT = cutsceneRoot.AddComponent<RectTransform>();
            rootRT.anchorMin = Vector2.zero;
            rootRT.anchorMax = Vector2.one;
            rootRT.offsetMin = rootRT.offsetMax = Vector2.zero;
            var rootImg = cutsceneRoot.AddComponent<Image>();
            rootImg.color = obsidianBg;

            // ────────── 1. Motion-Comic Slide Card ──────────
            var cardGO = new GameObject("SlideCard");
            cardGO.transform.SetParent(cutsceneRoot.transform, false);
            slideCardRect = cardGO.AddComponent<RectTransform>();
            slideCardRect.anchorMin = new Vector2(0.5f, 0.5f);
            slideCardRect.anchorMax = new Vector2(0.5f, 0.5f);
            slideCardRect.pivot = new Vector2(0.5f, 0.5f);
            slideCardRect.sizeDelta = new Vector2(900f, 590f);
            slideCardCanvasGroup = cardGO.AddComponent<CanvasGroup>();

            var cardImg = cardGO.AddComponent<Image>();
            UITheme.ApplySlicedSprite(cardImg, spPanelWood, Color.white);

            // Illustration Frame (masked for Ken Burns)
            var frameGO = new GameObject("IllustrationFrame");
            frameGO.transform.SetParent(cardGO.transform, false);
            var frameRT = frameGO.AddComponent<RectTransform>();
            frameRT.anchorMin = new Vector2(0.04f, 0.34f);
            frameRT.anchorMax = new Vector2(0.96f, 0.94f);
            frameRT.offsetMin = frameRT.offsetMax = Vector2.zero;
            frameGO.AddComponent<Image>().color = new Color(0.08f, 0.06f, 0.04f, 1f);
            frameGO.AddComponent<RectMask2D>();

            var imgGO = new GameObject("SlideImage");
            imgGO.transform.SetParent(frameGO.transform, false);
            slideImageRect = imgGO.AddComponent<RectTransform>();
            slideImageRect.anchorMin = Vector2.zero;
            slideImageRect.anchorMax = Vector2.one;
            slideImageRect.offsetMin = slideImageRect.offsetMax = Vector2.zero;
            slideImage = imgGO.AddComponent<Image>();
            slideImage.preserveAspect = true;

            // Fallback animated diorama (Player & Villagers celebrating happily in Willowbrook)
            BuildHappyVillageDiorama(slideImageRect);

            // Flash overlay
            var flashGO = new GameObject("FlashOverlay");
            flashGO.transform.SetParent(frameGO.transform, false);
            var flashRT = flashGO.AddComponent<RectTransform>();
            flashRT.anchorMin = Vector2.zero;
            flashRT.anchorMax = Vector2.one;
            flashRT.offsetMin = flashRT.offsetMax = Vector2.zero;
            flashOverlay = flashGO.AddComponent<Image>();
            flashOverlay.color = new Color(1f, 0.96f, 0.85f, 0f);
            flashOverlay.raycastTarget = false;

            // Epilogue Badge
            var badgeGO = new GameObject("ChapterBadge");
            badgeGO.transform.SetParent(frameGO.transform, false);
            var badgeRT = badgeGO.AddComponent<RectTransform>();
            badgeRT.anchorMin = new Vector2(0f, 1f);
            badgeRT.anchorMax = new Vector2(0f, 1f);
            badgeRT.pivot = new Vector2(0f, 1f);
            badgeRT.anchoredPosition = new Vector2(14f, -12f);
            badgeRT.sizeDelta = new Vector2(250f, 28f);
            var badgeImg = badgeGO.AddComponent<Image>();
            UITheme.ApplySlicedSprite(badgeImg, spPill, new Color(0.42f, 0.26f, 0.12f, 0.95f));

            var badgeTxtGO = new GameObject("Text");
            badgeTxtGO.transform.SetParent(badgeGO.transform, false);
            var btRT = badgeTxtGO.AddComponent<RectTransform>();
            btRT.anchorMin = Vector2.zero; btRT.anchorMax = Vector2.one;
            btRT.offsetMin = btRT.offsetMax = Vector2.zero;
            chapterBadgeText = badgeTxtGO.AddComponent<Text>();
            chapterBadgeText.font = defaultFont;
            chapterBadgeText.fontSize = 11;
            chapterBadgeText.fontStyle = FontStyle.Bold;
            chapterBadgeText.alignment = TextAnchor.MiddleCenter;
            chapterBadgeText.color = goldLight;

            // Title & Accent Line
            var titleGO = new GameObject("TitleText");
            titleGO.transform.SetParent(cardGO.transform, false);
            titleRect = titleGO.AddComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0.05f, 0.255f);
            titleRect.anchorMax = new Vector2(0.95f, 0.33f);
            titleRect.offsetMin = titleRect.offsetMax = Vector2.zero;
            titleText = titleGO.AddComponent<Text>();
            titleText.font = defaultFont;
            titleText.fontSize = 22;
            titleText.fontStyle = FontStyle.Bold;
            titleText.alignment = TextAnchor.MiddleLeft;
            titleText.color = goldLight;
            UITheme.AddTextShadow(titleGO, 1.5f, -1.5f, 0.85f);

            var accentGO = new GameObject("TitleAccentLine");
            accentGO.transform.SetParent(cardGO.transform, false);
            titleAccentLine = accentGO.AddComponent<RectTransform>();
            titleAccentLine.anchorMin = new Vector2(0.05f, 0.245f);
            titleAccentLine.anchorMax = new Vector2(0.45f, 0.25f);
            titleAccentLine.offsetMin = titleAccentLine.offsetMax = Vector2.zero;
            var accentImg = accentGO.AddComponent<Image>();
            accentImg.color = goldAccent;

            // Narrative Box
            var narBoxGO = new GameObject("NarrativeBox");
            narBoxGO.transform.SetParent(cardGO.transform, false);
            var nbRT = narBoxGO.AddComponent<RectTransform>();
            nbRT.anchorMin = new Vector2(0.05f, 0.10f);
            nbRT.anchorMax = new Vector2(0.95f, 0.235f);
            nbRT.offsetMin = nbRT.offsetMax = Vector2.zero;
            narrativeCanvasGroup = narBoxGO.AddComponent<CanvasGroup>();
            var narBg = narBoxGO.AddComponent<Image>();
            UITheme.ApplySlicedSprite(narBg, spPanelInset, new Color(0.14f, 0.10f, 0.07f, 0.92f));

            var narTxtGO = new GameObject("NarrativeText");
            narTxtGO.transform.SetParent(narBoxGO.transform, false);
            var ntRT = narTxtGO.AddComponent<RectTransform>();
            ntRT.anchorMin = Vector2.zero; ntRT.anchorMax = Vector2.one;
            ntRT.offsetMin = new Vector2(16f, 8f); ntRT.offsetMax = new Vector2(-16f, -8f);
            narrativeText = narTxtGO.AddComponent<Text>();
            narrativeText.font = defaultFont;
            narrativeText.fontSize = 15;
            narrativeText.alignment = TextAnchor.MiddleLeft;
            narrativeText.color = UITheme.ParchmentCream;

            // Counter & Next Button
            var counterGO = new GameObject("SlideCounter");
            counterGO.transform.SetParent(cardGO.transform, false);
            var cRT = counterGO.AddComponent<RectTransform>();
            cRT.anchorMin = new Vector2(0.05f, 0.025f);
            cRT.anchorMax = new Vector2(0.25f, 0.085f);
            cRT.offsetMin = cRT.offsetMax = Vector2.zero;
            slideCounterText = counterGO.AddComponent<Text>();
            slideCounterText.font = defaultFont;
            slideCounterText.fontSize = 14;
            slideCounterText.fontStyle = FontStyle.Bold;
            slideCounterText.alignment = TextAnchor.MiddleLeft;
            slideCounterText.color = goldAccent;

            var nextGO = new GameObject("NextBtn");
            nextGO.transform.SetParent(cardGO.transform, false);
            var nRT = nextGO.AddComponent<RectTransform>();
            nRT.anchorMin = new Vector2(0.68f, 0.022f);
            nRT.anchorMax = new Vector2(0.95f, 0.088f);
            nRT.offsetMin = nRT.offsetMax = Vector2.zero;
            var nImg = nextGO.AddComponent<Image>();
            UITheme.ApplySlicedSprite(nImg, spBtnChunky, goldLight);
            nextButton = nextGO.AddComponent<Button>();
            nextButton.targetGraphic = nImg;
            UITheme.ConfigureButtonTransitions(nextButton, goldLight);
            nextButton.onClick.AddListener(OnNextClicked);

            var nextTxtGO = new GameObject("Text");
            nextTxtGO.transform.SetParent(nextGO.transform, false);
            var nttRT = nextTxtGO.AddComponent<RectTransform>();
            nttRT.anchorMin = Vector2.zero; nttRT.anchorMax = Vector2.one;
            nttRT.offsetMin = nttRT.offsetMax = Vector2.zero;
            nextButtonText = nextTxtGO.AddComponent<Text>();
            nextButtonText.font = defaultFont;
            nextButtonText.fontSize = 14;
            nextButtonText.fontStyle = FontStyle.Bold;
            nextButtonText.alignment = TextAnchor.MiddleCenter;
            nextButtonText.color = espressoInk;
            nextButtonText.text = "CONTINUE  →";

            // Skip Button
            var skipGO = new GameObject("SkipBtn");
            skipGO.transform.SetParent(cutsceneRoot.transform, false);
            var sRT = skipGO.AddComponent<RectTransform>();
            sRT.anchorMin = new Vector2(1f, 1f);
            sRT.anchorMax = new Vector2(1f, 1f);
            sRT.pivot = new Vector2(1f, 1f);
            sRT.anchoredPosition = new Vector2(-28f, -22f);
            sRT.sizeDelta = new Vector2(110f, 34f);
            var sImg = skipGO.AddComponent<Image>();
            UITheme.ApplySlicedSprite(sImg, spPill, new Color(0.28f, 0.18f, 0.12f, 0.95f));
            skipButton = skipGO.AddComponent<Button>();
            skipButton.targetGraphic = sImg;
            skipButton.onClick.AddListener(OnSkipClicked);

            var skipTxtGO = new GameObject("Text");
            skipTxtGO.transform.SetParent(skipGO.transform, false);
            var stRT = skipTxtGO.AddComponent<RectTransform>();
            stRT.anchorMin = Vector2.zero; stRT.anchorMax = Vector2.one;
            stRT.offsetMin = stRT.offsetMax = Vector2.zero;
            var skipTxt = skipTxtGO.AddComponent<Text>();
            skipTxt.font = defaultFont;
            skipTxt.fontSize = 13;
            skipTxt.fontStyle = FontStyle.Bold;
            skipTxt.alignment = TextAnchor.MiddleCenter;
            skipTxt.color = goldLight;
            skipTxt.text = "SKIP  >>";

            // ────────── 2. Victory Summary Modal ──────────
            summaryModalRoot = new GameObject("VictorySummaryModal");
            summaryModalRoot.transform.SetParent(cutsceneRoot.transform, false);
            var mRT = summaryModalRoot.AddComponent<RectTransform>();
            mRT.anchorMin = new Vector2(0.5f, 0.5f);
            mRT.anchorMax = new Vector2(0.5f, 0.5f);
            mRT.pivot = new Vector2(0.5f, 0.5f);
            mRT.sizeDelta = new Vector2(580f, 470f);
            var mImg = summaryModalRoot.AddComponent<Image>();
            UITheme.ApplySlicedSprite(mImg, spPanelWood, Color.white);

            // Header Banner
            var headerGO = new GameObject("Header");
            headerGO.transform.SetParent(summaryModalRoot.transform, false);
            var hRT = headerGO.AddComponent<RectTransform>();
            hRT.anchorMin = new Vector2(0f, 1f);
            hRT.anchorMax = new Vector2(1f, 1f);
            hRT.pivot = new Vector2(0.5f, 1f);
            hRT.anchoredPosition = new Vector2(0f, -8f);
            hRT.sizeDelta = new Vector2(-16f, 54f);
            var hImg = headerGO.AddComponent<Image>();
            UITheme.ApplySlicedSprite(hImg, spHeaderWood, UITheme.ForestGreen);

            var hTitleGO = new GameObject("TitleText");
            hTitleGO.transform.SetParent(headerGO.transform, false);
            var htRT = hTitleGO.AddComponent<RectTransform>();
            htRT.anchorMin = Vector2.zero; htRT.anchorMax = Vector2.one;
            htRT.offsetMin = htRT.offsetMax = Vector2.zero;
            var hTitle = hTitleGO.AddComponent<Text>();
            hTitle.font = defaultFont;
            hTitle.fontSize = 20;
            hTitle.fontStyle = FontStyle.Bold;
            hTitle.alignment = TextAnchor.MiddleCenter;
            hTitle.color = UITheme.ParchmentCream;
            hTitle.text = "★ VICTORY — DEBT CLEARED! ★";
            UITheme.AddTextShadow(hTitleGO, 1.5f, -1.5f, 0.85f);

            // Subtitle
            var subGO = new GameObject("SubtitleText");
            subGO.transform.SetParent(summaryModalRoot.transform, false);
            var subRT = subGO.AddComponent<RectTransform>();
            subRT.anchorMin = new Vector2(0f, 1f);
            subRT.anchorMax = new Vector2(1f, 1f);
            subRT.pivot = new Vector2(0.5f, 1f);
            subRT.anchoredPosition = new Vector2(0f, -74f);
            subRT.sizeDelta = new Vector2(-40f, 28f);
            var subTxt = subGO.AddComponent<Text>();
            subTxt.font = defaultFont;
            subTxt.fontSize = 15;
            subTxt.fontStyle = FontStyle.Bold;
            subTxt.alignment = TextAnchor.MiddleCenter;
            subTxt.color = goldLight;
            subTxt.text = "You and the villagers now live happily in Willowbrook!";

            // Narrative epilogue note
            var bodyGO = new GameObject("BodyText");
            bodyGO.transform.SetParent(summaryModalRoot.transform, false);
            var bodyRT = bodyGO.AddComponent<RectTransform>();
            bodyRT.anchorMin = new Vector2(0f, 1f);
            bodyRT.anchorMax = new Vector2(1f, 1f);
            bodyRT.pivot = new Vector2(0.5f, 1f);
            bodyRT.anchoredPosition = new Vector2(0f, -108f);
            bodyRT.sizeDelta = new Vector2(-56f, 64f);
            var bodyTxt = bodyGO.AddComponent<Text>();
            bodyTxt.font = defaultFont;
            bodyTxt.fontSize = 13;
            bodyTxt.alignment = TextAnchor.MiddleCenter;
            bodyTxt.color = UITheme.ParchmentCream;
            bodyTxt.text = "With all 5 Syndicate quotas fulfilled, your farmstead is free forever. Thank you for playing Last Harvest!";

            // Stats Inset Panel
            var statsGO = new GameObject("StatsInset");
            statsGO.transform.SetParent(summaryModalRoot.transform, false);
            var stPanelRT = statsGO.AddComponent<RectTransform>();
            stPanelRT.anchorMin = new Vector2(0.5f, 0.5f);
            stPanelRT.anchorMax = new Vector2(0.5f, 0.5f);
            stPanelRT.pivot = new Vector2(0.5f, 0.5f);
            stPanelRT.anchoredPosition = new Vector2(0f, -22f);
            stPanelRT.sizeDelta = new Vector2(460f, 145f);
            var stPanelImg = statsGO.AddComponent<Image>();
            UITheme.ApplySlicedSprite(stPanelImg, spPanelInset, new Color(0.14f, 0.10f, 0.07f, 0.95f));

            summaryQuotasText = CreateStatRow(statsGO.transform, defaultFont, "QuotasText", 38f);
            summaryGoldText = CreateStatRow(statsGO.transform, defaultFont, "TotalGoldText", 0f);
            summaryDaysText = CreateStatRow(statsGO.transform, defaultFont, "DaysTakenText", -38f);

            // Buttons Row
            playAgainButton = CreateModalButton(
                summaryModalRoot.transform, defaultFont, spBtnChunky,
                "PlayAgainButton", "PLAY AGAIN",
                new Vector2(-115f, 44f), UITheme.ForestGreen, UITheme.ParchmentCream,
                OnPlayAgainClicked
            );

            mainMenuButton = CreateModalButton(
                summaryModalRoot.transform, defaultFont, spBtnChunky,
                "MainMenuButton", "MAIN MENU",
                new Vector2(115f, 44f), goldAccent, espressoInk,
                OnMainMenuClicked
            );

            summaryModalRoot.SetActive(false);
        }

        private static Text CreateStatRow(Transform parent, Font font, string name, float yOffset)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, yOffset);
            rt.sizeDelta = new Vector2(420f, 28f);

            var txt = go.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = 15;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.supportRichText = true;
            txt.color = UITheme.ParchmentCream;
            return txt;
        }

        private static Button CreateModalButton(
            Transform parent, Font font, Sprite btnSprite,
            string name, string label, Vector2 anchoredPos,
            Color bgColor, Color textColor, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(195f, 46f);

            var img = go.AddComponent<Image>();
            UITheme.ApplySlicedSprite(img, btnSprite, bgColor);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            UITheme.ConfigureButtonTransitions(btn, bgColor);
            btn.onClick.AddListener(onClick);

            var txtGO = new GameObject("Text");
            txtGO.transform.SetParent(go.transform, false);
            var tRT = txtGO.AddComponent<RectTransform>();
            tRT.anchorMin = Vector2.zero; tRT.anchorMax = Vector2.one;
            tRT.offsetMin = tRT.offsetMax = Vector2.zero;

            var txt = txtGO.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = 15;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = textColor;
            txt.text = label;

            return btn;
        }

        private void BuildHappyVillageDiorama(Transform parent)
        {
            animatedCharacters.Clear();
            animatedBaseY.Clear();

            dioramaRoot = new GameObject("HappyVillageDiorama");
            dioramaRoot.transform.SetParent(parent, false);
            var dRT = dioramaRoot.AddComponent<RectTransform>();
            dRT.anchorMin = Vector2.zero;
            dRT.anchorMax = Vector2.one;
            dRT.offsetMin = dRT.offsetMax = Vector2.zero;

            // Warm golden-hour sky & meadow ground
            var sky = new GameObject("Sky").AddComponent<Image>();
            sky.transform.SetParent(dioramaRoot.transform, false);
            sky.color = new Color(0.95f, 0.78f, 0.50f, 1f);
            var skyRT = sky.rectTransform;
            skyRT.anchorMin = new Vector2(0f, 0.35f);
            skyRT.anchorMax = Vector2.one;
            skyRT.offsetMin = skyRT.offsetMax = Vector2.zero;

            var ground = new GameObject("Meadow").AddComponent<Image>();
            ground.transform.SetParent(dioramaRoot.transform, false);
            ground.color = new Color(0.45f, 0.65f, 0.34f, 1f);
            var gRT = ground.rectTransform;
            gRT.anchorMin = Vector2.zero;
            gRT.anchorMax = new Vector2(1f, 0.38f);
            gRT.offsetMin = gRT.offsetMax = Vector2.zero;

            // Scenery props from Resources/Village
            PlaceDioramaSprite(dioramaRoot.transform, "Village/tree_round", new Vector2(-310f, 45f), new Vector2(130f, 140f));
            PlaceDioramaSprite(dioramaRoot.transform, "Village/house_player", new Vector2(-170f, 55f), new Vector2(170f, 160f));
            PlaceDioramaSprite(dioramaRoot.transform, "Village/house_villager_gold", new Vector2(185f, 55f), new Vector2(165f, 155f));
            PlaceDioramaSprite(dioramaRoot.transform, "Village/tree_pine", new Vector2(320f, 50f), new Vector2(120f, 145f));
            PlaceDioramaSprite(dioramaRoot.transform, "Village/flower_patch", new Vector2(-240f, -85f), new Vector2(70f, 50f));
            PlaceDioramaSprite(dioramaRoot.transform, "Village/flower_patch", new Vector2(245f, -85f), new Vector2(70f, 50f));
            PlaceDioramaSprite(dioramaRoot.transform, "Village/wood_table", new Vector2(0f, -68f), new Vector2(110f, 65f));
            PlaceDioramaSprite(dioramaRoot.transform, "Village/lantern", new Vector2(-85f, -35f), new Vector2(36f, 54f));
            PlaceDioramaSprite(dioramaRoot.transform, "Village/lantern", new Vector2(85f, -35f), new Vector2(36f, 54f));

            // Player + Villagers gathered happily
            AddAnimatedCharacter(dioramaRoot.transform, "Village/npc_old_farmer", new Vector2(-190f, -55f), new Vector2(74f, 88f));
            AddAnimatedCharacter(dioramaRoot.transform, "Village/npc_baker", new Vector2(-115f, -50f), new Vector2(74f, 88f));
            if (playerSprite != null)
            {
                AddAnimatedSprite(dioramaRoot.transform, "Char_Player", playerSprite, new Vector2(0f, -30f), new Vector2(88f, 102f));
            }
            AddAnimatedCharacter(dioramaRoot.transform, "Village/npc_shopkeeper", new Vector2(-55f, -38f), new Vector2(74f, 88f));
            AddAnimatedCharacter(dioramaRoot.transform, "Village/npc_herbalist", new Vector2(75f, -48f), new Vector2(74f, 88f));
            AddAnimatedCharacter(dioramaRoot.transform, "Village/npc_carpenter", new Vector2(155f, -55f), new Vector2(74f, 88f));
            AddAnimatedCharacter(dioramaRoot.transform, "Village/npc_wanderer", new Vector2(225f, -52f), new Vector2(74f, 88f));
        }

        private static void PlaceDioramaSprite(Transform parent, string resourcePath, Vector2 pos, Vector2 size)
        {
            Sprite sp = Resources.Load<Sprite>(resourcePath);
            if (sp == null) return;
            var go = new GameObject(resourcePath);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.sprite = sp;
            img.preserveAspect = true;
        }

        private void AddAnimatedCharacter(Transform parent, string resourcePath, Vector2 pos, Vector2 size)
        {
            Sprite sp = Resources.Load<Sprite>(resourcePath);
            if (sp == null) return;
            AddAnimatedSprite(parent, "Char_" + resourcePath, sp, pos, size);
        }

        private void AddAnimatedSprite(Transform parent, string name, Sprite sp, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.sprite = sp;
            img.preserveAspect = true;

            animatedCharacters.Add(rt);
            animatedBaseY.Add(pos.y);
        }
    }
}
