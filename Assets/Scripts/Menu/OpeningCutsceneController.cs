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
    /// Establishes the player's arrival, the responsibility for maintaining the farm to survive,
    /// the mandatory crop sales to meet escalating quotas, and the threat of foreclosure and farm seizure.
    /// Features smooth fading, narrative title cards, Next and Skip buttons, and safe single-execution scene loading.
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

        [Header("Transition Settings")]
        [SerializeField] private float fadeDuration = 0.35f;

        [Header("Narrative Slides Configuration")]
        [SerializeField] private List<CutsceneSlide> slides = new List<CutsceneSlide>();

        private int currentSlideIndex = 0;
        private bool isFading = false;
        private bool hasTransitioned = false;

        private void Awake()
        {
            if (nextButton != null)
                nextButton.onClick.AddListener(OnNextClicked);

            if (skipButton != null)
                skipButton.onClick.AddListener(OnSkipClicked);

            if (cutsceneRoot != null)
                cutsceneRoot.SetActive(false);
        }

        public void PlayCutscene()
        {
            if (cutsceneRoot != null)
                cutsceneRoot.SetActive(true);

            currentSlideIndex = 0;
            hasTransitioned = false;

            if (slides == null || slides.Count == 0)
            {
                PopulateDefaultSlides();
            }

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

            if (immediate)
            {
                ApplySlideContent(slides[index], index);
                if (contentCanvasGroup != null) contentCanvasGroup.alpha = 1f;
            }
            else
            {
                if (!isFading)
                {
                    StartCoroutine(FadeToSlideRoutine(slides[index], index));
                }
            }
        }

        private IEnumerator FadeToSlideRoutine(CutsceneSlide slide, int index)
        {
            isFading = true;

            // Fade out
            if (contentCanvasGroup != null && fadeDuration > 0.01f)
            {
                float t = 0f;
                while (t < fadeDuration)
                {
                    t += Time.deltaTime;
                    contentCanvasGroup.alpha = Mathf.Lerp(1f, 0f, t / fadeDuration);
                    yield return null;
                }
                contentCanvasGroup.alpha = 0f;
            }

            // Apply new content
            ApplySlideContent(slide, index);

            // Fade in
            if (contentCanvasGroup != null && fadeDuration > 0.01f)
            {
                float t = 0f;
                while (t < fadeDuration)
                {
                    t += Time.deltaTime;
                    contentCanvasGroup.alpha = Mathf.Lerp(0f, 1f, t / fadeDuration);
                    yield return null;
                }
                contentCanvasGroup.alpha = 1f;
            }

            isFading = false;
        }

        private void ApplySlideContent(CutsceneSlide slide, int index)
        {
            if (titleText != null)
                titleText.text = slide.title;

            if (narrativeText != null)
                narrativeText.text = slide.narrative;

            if (slideCounterText != null)
                slideCounterText.text = $"{index + 1} / {slides.Count}";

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
                nextButtonText.text = (index >= slides.Count - 1) ? "BEGIN HARVEST →" : "CONTINUE →";
            }
        }

        public void OnNextClicked()
        {
            if (isFading || hasTransitioned) return;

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
            FinishCutscene();
        }

        private void FinishCutscene()
        {
            if (hasTransitioned) return;
            hasTransitioned = true;

            // Transition directly into gameplay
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
