using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace FarmingSystem
{
    [System.Serializable]
    public class CutsceneSlide
    {
        public Sprite slideGraphic;
        public string title;
        [TextArea(3, 6)]
        public string narrative;

        public CutsceneSlide(string t, string text, Sprite graphic = null)
        {
            title = t;
            narrative = text;
            slideGraphic = graphic;
        }
    }

    /// <summary>
    /// Master controller for the Opening Cutscene sequence.
    /// Presents a motion-comic sequence styled to match the Main Menu HUD,
    /// featuring panel-sweep transitions, Ken Burns camera pan/zoom, comic impact flashes,
    /// staggered title/accent reveals, and typewriter narrative text.
    /// </summary>
    public class OpeningCutsceneController : MonoBehaviour
    {
        [Header("Scene Transition")]
        [SerializeField] private string targetGameplayScene = "SampleScene";

        [Header("UI Display References")]
        [SerializeField] private GameObject cutsceneRoot;
        [SerializeField] private CanvasGroup contentCanvasGroup;
        [SerializeField] private Image slideImage;
        [SerializeField] private Text titleText;
        [SerializeField] private Text narrativeText;
        [SerializeField] private Text slideCounterText;
        [SerializeField] private Button nextButton;
        [SerializeField] private Text nextButtonText;
        [SerializeField] private Button skipButton;

        [Header("Motion-Comic Animation References")]
        [SerializeField] private RectTransform slideCardRect;
        [SerializeField] private CanvasGroup slideCardCanvasGroup;
        [SerializeField] private RectTransform slideImageRect;
        [SerializeField] private Image flashOverlay;
        [SerializeField] private RectTransform titleRect;
        [SerializeField] private RectTransform titleAccentLine;
        [SerializeField] private CanvasGroup narrativeCanvasGroup;
        [SerializeField] private Text chapterBadgeText;

        [Header("Transition & Animation Settings")]
        [SerializeField] private float fadeDuration = 0.25f;
        [SerializeField] private float kenBurnsDuration = 10f;
        [SerializeField] private float typewriterCharsPerSec = 70f;

        [Header("Narrative Slides Configuration")]
        [SerializeField] private List<CutsceneSlide> slides = new List<CutsceneSlide>();

        private struct SlideMotionPreset
        {
            public float startScale;
            public float endScale;
            public Vector2 startOffset;
            public Vector2 endOffset;
            public float flashPeak;
            public float shakeIntensity;
        }

        private static readonly SlideMotionPreset[] MotionPresets =
        {
            // Slide 1: Arrival - sweeping pan across the valley toward the cottage
            new SlideMotionPreset { startScale = 1.05f, endScale = 1.14f, startOffset = new Vector2(18f, -6f), endOffset = new Vector2(-16f, 6f), flashPeak = 0.30f, shakeIntensity = 0f },
            // Slide 2: Farming - energetic upward tilt from soil sprouts to morning sunbeams
            new SlideMotionPreset { startScale = 1.06f, endScale = 1.15f, startOffset = new Vector2(-12f, -14f), endOffset = new Vector2(14f, 10f), flashPeak = 0.30f, shakeIntensity = 0f },
            // Slide 3: Market - warm zoom-in toward the lantern-lit exchange
            new SlideMotionPreset { startScale = 1.05f, endScale = 1.14f, startOffset = new Vector2(16f, 4f), endOffset = new Vector2(-12f, -6f), flashPeak = 0.35f, shakeIntensity = 0f },
            // Slide 4: Syndicate Quota - dramatic impact flash, subtle shake, intense zoom
            new SlideMotionPreset { startScale = 1.02f, endScale = 1.18f, startOffset = new Vector2(0f, -8f), endOffset = new Vector2(0f, 6f), flashPeak = 0.65f, shakeIntensity = 7f },
        };

        private int currentSlideIndex = 0;
        private bool isTransitioning = false;
        private bool hasTransitioned = false;
        private bool isTyping = false;
        private string fullNarrative = "";
        private float slideElapsed = 0f;
        private Coroutine activeTransitionRoutine;
        private Coroutine activeTypeRoutine;

        private void Awake()
        {
            ApplyLogoThemeStyling();

            if (nextButton != null)
                nextButton.onClick.AddListener(OnNextClicked);

            if (skipButton != null)
                skipButton.onClick.AddListener(OnSkipClicked);

            if (cutsceneRoot != null)
                cutsceneRoot.SetActive(false);
        }

        private void ApplyLogoThemeStyling()
        {
            Sprite spWood = Resources.Load<Sprite>("UI/ui_panel_wood");
            Sprite spBtn  = Resources.Load<Sprite>("UI/ui_button_chunky");
            Sprite spPill = Resources.Load<Sprite>("UI/ui_pill");

            Color obsidianBg   = new Color(0.07f, 0.045f, 0.03f, 0.98f);
            Color goldLight    = new Color(0.98f, 0.88f, 0.55f, 1f);
            Color goldAccent   = new Color(0.85f, 0.62f, 0.26f, 1f);
            Color parchmentTxt = new Color(0.96f, 0.92f, 0.83f, 1f);
            Color espressoInk  = new Color(0.11f, 0.07f, 0.05f, 1f);

            if (cutsceneRoot != null)
            {
                var rootImg = cutsceneRoot.GetComponent<Image>();
                if (rootImg != null) rootImg.color = obsidianBg;
            }

            if (slideCardRect != null && spWood != null)
            {
                var cardImg = slideCardRect.GetComponent<Image>();
                if (cardImg != null)
                {
                    cardImg.sprite = spWood;
                    cardImg.type = Image.Type.Sliced;
                    cardImg.color = Color.white;
                }
            }

            if (titleText != null) titleText.color = goldLight;
            if (titleAccentLine != null)
            {
                var accentImg = titleAccentLine.GetComponent<Image>();
                if (accentImg != null) accentImg.color = goldAccent;
            }

            if (chapterBadgeText != null)
            {
                chapterBadgeText.color = goldLight;
                if (chapterBadgeText.transform.parent != null && spPill != null)
                {
                    var badgeImg = chapterBadgeText.transform.parent.GetComponent<Image>();
                    if (badgeImg != null)
                    {
                        badgeImg.sprite = spPill;
                        badgeImg.type = Image.Type.Sliced;
                        badgeImg.color = new Color(0.42f, 0.26f, 0.12f, 1f);
                    }
                }
            }

            if (narrativeText != null)
            {
                narrativeText.color = parchmentTxt;
                if (narrativeText.transform.parent != null && spWood != null)
                {
                    var narBg = narrativeText.transform.parent.GetComponent<Image>();
                    if (narBg != null && narBg.gameObject != cutsceneRoot)
                    {
                        narBg.sprite = spWood;
                        narBg.type = Image.Type.Sliced;
                        narBg.color = new Color(0.95f, 0.95f, 0.95f, 0.96f);
                    }
                }
            }

            if (slideCounterText != null) slideCounterText.color = goldAccent;

            if (nextButton != null && spBtn != null)
            {
                var nbImg = nextButton.GetComponent<Image>();
                if (nbImg != null) { nbImg.sprite = spBtn; nbImg.type = Image.Type.Sliced; nbImg.color = goldLight; }
                if (nextButtonText != null) nextButtonText.color = espressoInk;
            }

            if (skipButton != null && spPill != null)
            {
                var sbImg = skipButton.GetComponent<Image>();
                if (sbImg != null) { sbImg.sprite = spPill; sbImg.type = Image.Type.Sliced; sbImg.color = new Color(0.28f, 0.18f, 0.12f, 0.95f); }
                var sbTxt = skipButton.GetComponentInChildren<Text>();
                if (sbTxt != null) sbTxt.color = goldLight;
            }
        }

        private void Update()
        {
            if (cutsceneRoot == null || !cutsceneRoot.activeInHierarchy || hasTransitioned)
                return;

            // Keyboard shortcuts during cutscene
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

            // Continuous Ken Burns pan/zoom on the active comic panel
            if (slideImageRect != null)
            {
                slideElapsed += Time.unscaledDeltaTime;
                var preset = GetPreset(currentSlideIndex);
                float t = Mathf.Clamp01(slideElapsed / Mathf.Max(1f, kenBurnsDuration));
                float smoothT = Mathf.SmoothStep(0f, 1f, t);

                float scale = Mathf.Lerp(preset.startScale, preset.endScale, smoothT);
                Vector2 offset = Vector2.Lerp(preset.startOffset, preset.endOffset, smoothT);

                // Dramatic impact shake during the first 0.32s of dramatic slides
                if (preset.shakeIntensity > 0f && slideElapsed < 0.32f)
                {
                    float decay = 1f - (slideElapsed / 0.32f);
                    offset += new Vector2(
                        Mathf.Sin(slideElapsed * 75f) * preset.shakeIntensity * decay,
                        Mathf.Cos(slideElapsed * 63f) * preset.shakeIntensity * 0.7f * decay
                    );
                }

                slideImageRect.localScale = new Vector3(scale, scale, 1f);
                slideImageRect.anchoredPosition = offset;
            }
        }

        public void PlayCutscene()
        {
            if (cutsceneRoot != null)
                cutsceneRoot.SetActive(true);

            currentSlideIndex = 0;
            hasTransitioned = false;
            isTransitioning = false;

            if (slides == null || slides.Count == 0)
            {
                PopulateDefaultSlides();
            }

            if (contentCanvasGroup != null)
                contentCanvasGroup.alpha = 1f;

            DisplaySlide(currentSlideIndex, immediate: true);
        }

        private void PopulateDefaultSlides()
        {
            slides = new List<CutsceneSlide>
            {
                new CutsceneSlide(
                    "AN ISOLATED HORIZON",
                    "You arrive at a desolate, abandoned farmstead on the rim of the borderlands. The cold wind howls across parched soil. This land is now your sole responsibility, and keeping it productive is essential to your survival."
                ),
                new CutsceneSlide(
                    "THE CYCLE OF CULTIVATION",
                    "The soil must be worked with your own hands. Till the dry ground, sow the seeds, and water them every day. Watch them sprout, mature, and bear fruit before the relentless seasons claim them."
                ),
                new CutsceneSlide(
                    "THE COMMERCE OF SURVIVAL",
                    "A solitary Merchant operates in the square, eager to buy freshly harvested produce. Sell your crops for gold to reinvest into rare seed stock, expanding your farm's output."
                ),
                new CutsceneSlide(
                    "THE SYNDICATE'S QUOTA",
                    "You are not free. The Agricultural Syndicate demands increasingly steep tribute quotas on strict deadlines. With each passing day, the debt clock ticks down."
                ),
                new CutsceneSlide(
                    "FORECLOSURE IS FINAL",
                    "Fail to meet the required quota before the deadline expires, and the Syndicate will seize your farm forever. Your harvest is your only lifeline. Make every day count."
                )
            };
        }

        public void DisplaySlide(int index, bool immediate = false)
        {
            if (slides == null || index < 0 || index >= slides.Count)
            {
                FinishCutscene();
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
                if (contentCanvasGroup != null) contentCanvasGroup.alpha = 1f;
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

            // 1. Panel Exit: sweep slightly left & scale down
            float t = 0f;
            while (t < outDur)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / outDur);
                float ease = p * p;

                if (slideCardCanvasGroup != null)
                    slideCardCanvasGroup.alpha = Mathf.Lerp(1f, 0f, ease);
                else if (contentCanvasGroup != null)
                    contentCanvasGroup.alpha = Mathf.Lerp(1f, 0f, ease);

                if (slideCardRect != null)
                {
                    slideCardRect.anchoredPosition = new Vector2(Mathf.Lerp(0f, -45f, ease), 0f);
                    float s = Mathf.Lerp(1f, 0.96f, ease);
                    slideCardRect.localScale = new Vector3(s, s, 1f);
                }

                yield return null;
            }

            // 2. Swap Slide Content
            ApplySlideContent(slide, index);

            // 3. Comic Panel Entrance: sweep in from right + punchy scale pop + flash
            StartComicRevealEffects(index);

            t = 0f;
            while (t < inDur)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / inDur);
                // Ease-out cubic
                float ease = 1f - Mathf.Pow(1f - p, 3f);

                if (slideCardCanvasGroup != null)
                    slideCardCanvasGroup.alpha = Mathf.Lerp(0f, 1f, ease);
                else if (contentCanvasGroup != null)
                    contentCanvasGroup.alpha = Mathf.Lerp(0f, 1f, ease);

                if (slideCardRect != null)
                {
                    slideCardRect.anchoredPosition = new Vector2(Mathf.Lerp(55f, 0f, ease), 0f);
                    float s = Mathf.Lerp(0.94f, 1f, ease);
                    slideCardRect.localScale = new Vector3(s, s, 1f);
                }

                yield return null;
            }

            if (slideCardCanvasGroup != null) slideCardCanvasGroup.alpha = 1f;
            if (contentCanvasGroup != null) contentCanvasGroup.alpha = 1f;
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

            var preset = GetPreset(index);

            // Vary cutscene BGM: hopeful/calm for arrival & farming, serious/tense for Syndicate Quota & Foreclosure
            BGMTrack targetBgm = index >= 3 ? BGMTrack.CutsceneSerious : BGMTrack.CutsceneCalm;
            AudioManager.EnsureInstance().PlayBGM(targetBgm, index >= 3 ? 0.85f : 1.0f);

            if (preset.shakeIntensity > 0f || index >= 3)
                AudioManager.Play(SFXType.CutsceneDramatic, 0.9f);
            else
                AudioManager.Play(SFXType.CutsceneFlash, 0.75f);

            // Reset Ken Burns start pose immediately
            if (slideImageRect != null)
            {
                slideImageRect.localScale = new Vector3(preset.startScale, preset.startScale, 1f);
                slideImageRect.anchoredPosition = preset.startOffset;
            }

            StartCoroutine(AnimateComicAccentsRoutine(preset.flashPeak));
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
                chapterBadgeText.text = $"SCENE {index + 1:00}  •  WILLOWBROOK";

            if (slideImage != null)
            {
                if (slide.slideGraphic != null)
                {
                    slideImage.sprite = slide.slideGraphic;
                    slideImage.enabled = true;
                }
                else
                {
                    slideImage.enabled = false;
                }
            }

            if (nextButtonText != null)
            {
                nextButtonText.text = (index >= slides.Count - 1) ? "— ✦   BEGIN HARVEST   ✦ —" : "CONTINUE  →";
            }
        }

        private static SlideMotionPreset GetPreset(int index)
        {
            if (MotionPresets.Length == 0)
                return new SlideMotionPreset { startScale = 1.05f, endScale = 1.12f };
            return MotionPresets[Mathf.Clamp(index, 0, MotionPresets.Length - 1)];
        }

        public void OnNextClicked()
        {
            if (isTransitioning || hasTransitioned) return;
            AudioManager.Play(SFXType.UIClick, 0.85f);

            // If typewriter is still revealing text, finish it immediately on first click
            if (isTyping)
            {
                StopTypewriter();
                if (narrativeText != null) narrativeText.text = fullNarrative;
                return;
            }

            currentSlideIndex++;
            if (currentSlideIndex >= slides.Count)
            {
                FinishCutscene();
            }
            else
            {
                DisplaySlide(currentSlideIndex, immediate: false);
            }
        }

        public void OnSkipClicked()
        {
            if (hasTransitioned) return;
            AudioManager.Play(SFXType.UIClick, 0.85f);
            FinishCutscene();
        }

        private void FinishCutscene()
        {
            if (hasTransitioned) return;
            hasTransitioned = true;
            StopTypewriter();

            if (!string.IsNullOrEmpty(targetGameplayScene))
            {
                SceneManager.LoadScene(targetGameplayScene);
            }
            else
            {
                SceneManager.LoadScene("SampleScene");
            }
        }

        public void SetSlideGraphics(Sprite[] graphics)
        {
            if (graphics == null || slides == null) return;
            for (int i = 0; i < graphics.Length && i < slides.Count; i++)
            {
                slides[i].slideGraphic = graphics[i];
            }
        }
    }
}
