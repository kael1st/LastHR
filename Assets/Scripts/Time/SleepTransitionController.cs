using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FarmingSystem
{
    /// <summary>
    /// Cinematic eyelid-closing / waking-up transition when the player goes to sleep.
    /// Hides the HUD during sleep, advances the day while eyes are closed, displays a brief
    /// morning day banner, and smoothly opens the eyelids into the new morning.
    /// </summary>
    public class SleepTransitionController : MonoBehaviour
    {
        public static SleepTransitionController Instance { get; private set; }

        private Canvas transitionCanvas;
        private RectTransform topEyelid;
        private RectTransform bottomEyelid;
        private Image dimOverlay;
        private CanvasGroup morningTextGroup;
        private Text morningTitleText;
        private Text morningSubText;

        private bool isSleeping = false;
        public bool IsSleeping => isSleeping;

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

        public void PlaySleepTransition()
        {
            if (isSleeping) return;
            EnsureUI();
            StartCoroutine(SleepRoutine());
        }

        private IEnumerator SleepRoutine()
        {
            isSleeping = true;
            transitionCanvas.gameObject.SetActive(true);

            // Locate main HUD canvas & CanvasGroup to fade HUD out/in cleanly
            CanvasGroup hudGroup = GetOrAddMainHudGroup();
            bool wasTimePaused = TimeManager.Instance != null && TimeManager.Instance.IsTimePaused;
            if (TimeManager.Instance != null)
                TimeManager.Instance.SetTimePaused(true);

            AudioManager.Play(SFXType.SleepNight, 0.85f);

            // Reset eyelids open
            SetEyelidCoverage(0f);
            dimOverlay.color = new Color(0.02f, 0.02f, 0.05f, 0f);
            morningTextGroup.alpha = 0f;

            // 1. Eyes Closing (0.85s) + HUD fading out
            float closeDur = 0.85f;
            float t = 0f;
            while (t < closeDur)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / closeDur);
                float ease = p * p * (3f - 2f * p); // SmoothStep
                SetEyelidCoverage(ease);
                dimOverlay.color = new Color(0.02f, 0.02f, 0.05f, ease * 0.65f);
                if (hudGroup != null) hudGroup.alpha = 1f - ease;
                yield return null;
            }
            SetEyelidCoverage(1f);
            dimOverlay.color = new Color(0.02f, 0.02f, 0.05f, 0.85f);
            if (hudGroup != null)
            {
                hudGroup.alpha = 0f;
                hudGroup.blocksRaycasts = false;
            }

            // 2. Advance the day in the dark
            if (GardenManager.Instance != null)
                GardenManager.Instance.AdvanceDay();

            // If Game Over or Victory triggered on day end, restore HUD immediately and exit sleep
            if (QuotaManager.Instance != null && (QuotaManager.Instance.IsGameOver || QuotaManager.Instance.IsGameWon))
            {
                if (hudGroup != null)
                {
                    hudGroup.alpha = 1f;
                    hudGroup.blocksRaycasts = true;
                }
                SetEyelidCoverage(0f);
                transitionCanvas.gameObject.SetActive(false);
                isSleeping = false;
                yield break;
            }

            // 3. Brief Morning Day Banner while eyes are closed (0.95s)
            int day = GardenManager.Instance != null ? GardenManager.Instance.CurrentDay : 1;
            string season = GardenManager.Instance != null ? GardenManager.Instance.Season : "Spring";
            morningTitleText.text = $"DAY {day}";
            morningSubText.text = $"{season.ToUpperInvariant()}  •  MORNING";

            float fadeInTxt = 0f;
            while (fadeInTxt < 0.25f)
            {
                fadeInTxt += Time.unscaledDeltaTime;
                morningTextGroup.alpha = Mathf.Clamp01(fadeInTxt / 0.25f);
                yield return null;
            }
            morningTextGroup.alpha = 1f;

            yield return new WaitForSecondsRealtime(0.55f);

            float fadeOutTxt = 0f;
            while (fadeOutTxt < 0.25f)
            {
                fadeOutTxt += Time.unscaledDeltaTime;
                morningTextGroup.alpha = 1f - Mathf.Clamp01(fadeOutTxt / 0.25f);
                yield return null;
            }
            morningTextGroup.alpha = 0f;

            // 4. Waking Up: Half-open -> subtle sleepy blink -> fully open (1.05s)
            // First partial open (0 -> 0.42 open)
            float p1 = 0f;
            while (p1 < 0.35f)
            {
                p1 += Time.unscaledDeltaTime;
                float s = Mathf.SmoothStep(1f, 0.58f, p1 / 0.35f);
                SetEyelidCoverage(s);
                dimOverlay.color = new Color(0.02f, 0.02f, 0.05f, s * 0.65f);
                yield return null;
            }
            // Subtle blink (0.58 -> 0.78)
            float p2 = 0f;
            while (p2 < 0.16f)
            {
                p2 += Time.unscaledDeltaTime;
                float s = Mathf.SmoothStep(0.58f, 0.78f, p2 / 0.16f);
                SetEyelidCoverage(s);
                yield return null;
            }
            // Full wake open (0.78 -> 0) + fade HUD back in
            float p3 = 0f;
            while (p3 < 0.55f)
            {
                p3 += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(p3 / 0.55f);
                float ease = k * k * (3f - 2f * k);
                SetEyelidCoverage(Mathf.Lerp(0.78f, 0f, ease));
                dimOverlay.color = new Color(0.02f, 0.02f, 0.05f, Mathf.Lerp(0.45f, 0f, ease));
                if (hudGroup != null) hudGroup.alpha = ease;
                yield return null;
            }

            SetEyelidCoverage(0f);
            dimOverlay.color = new Color(0.02f, 0.02f, 0.05f, 0f);
            if (hudGroup != null)
            {
                hudGroup.alpha = 1f;
                hudGroup.blocksRaycasts = true;
            }

            if (TimeManager.Instance != null && !wasTimePaused)
                TimeManager.Instance.SetTimePaused(false);

            transitionCanvas.gameObject.SetActive(false);
            isSleeping = false;

            if (Chapter2ProgressionManager.Instance != null)
            {
                Chapter2ProgressionManager.Instance.ShowPendingIntroCutsceneIfAny();
            }
            if (Chapter3ProgressionManager.Instance != null)
            {
                Chapter3ProgressionManager.Instance.ShowPendingIntroCutsceneIfAny();
            }
        }

        private void SetEyelidCoverage(float coverage01)
        {
            // coverage01 = 0 -> open (0% height); coverage01 = 1 -> closed (52% each = 104% overlap)
            float half = Mathf.Clamp01(coverage01) * 0.52f;
            if (topEyelid != null)
            {
                topEyelid.anchorMin = new Vector2(0f, 1f - half);
                topEyelid.anchorMax = new Vector2(1f, 1f);
                topEyelid.offsetMin = Vector2.zero;
                topEyelid.offsetMax = Vector2.zero;
            }
            if (bottomEyelid != null)
            {
                bottomEyelid.anchorMin = new Vector2(0f, 0f);
                bottomEyelid.anchorMax = new Vector2(1f, half);
                bottomEyelid.offsetMin = Vector2.zero;
                bottomEyelid.offsetMax = Vector2.zero;
            }
        }

        private static CanvasGroup GetOrAddMainHudGroup()
        {
            GameObject fc = GameObject.Find("FarmingCanvas");
            if (fc == null) return null;
            var cg = fc.GetComponent<CanvasGroup>();
            if (cg == null) cg = fc.AddComponent<CanvasGroup>();
            return cg;
        }

        private void EnsureUI()
        {
            if (transitionCanvas != null) return;

            GameObject existing = GameObject.Find("SleepTransitionCanvas");
            if (existing != null) Destroy(existing);

            var canvasGO = new GameObject("SleepTransitionCanvas");
            transitionCanvas = canvasGO.AddComponent<Canvas>();
            transitionCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            transitionCanvas.sortingOrder = 300;
            canvasGO.AddComponent<GraphicRaycaster>();

            // Subtle dim overlay behind eyelids
            var dimGO = new GameObject("DimOverlay");
            dimGO.transform.SetParent(canvasGO.transform, false);
            var dRT = dimGO.AddComponent<RectTransform>();
            dRT.anchorMin = Vector2.zero; dRT.anchorMax = Vector2.one;
            dRT.offsetMin = Vector2.zero; dRT.offsetMax = Vector2.zero;
            dimOverlay = dimGO.AddComponent<Image>();
            dimOverlay.color = new Color(0.02f, 0.02f, 0.05f, 0f);

            // Top Eyelid
            var topGO = new GameObject("TopEyelid");
            topGO.transform.SetParent(canvasGO.transform, false);
            topEyelid = topGO.AddComponent<RectTransform>();
            var topImg = topGO.AddComponent<Image>();
            topImg.color = new Color(0.03f, 0.03f, 0.06f, 1f);

            // Bottom Eyelid
            var botGO = new GameObject("BottomEyelid");
            botGO.transform.SetParent(canvasGO.transform, false);
            bottomEyelid = botGO.AddComponent<RectTransform>();
            var botImg = botGO.AddComponent<Image>();
            botImg.color = new Color(0.03f, 0.03f, 0.06f, 1f);

            // Morning Day Text (shown briefly in the dark)
            Font font = UITheme.GetDefaultFont();
            var txtContainer = new GameObject("MorningTextContainer");
            txtContainer.transform.SetParent(canvasGO.transform, false);
            var tcRT = txtContainer.AddComponent<RectTransform>();
            tcRT.anchorMin = new Vector2(0.5f, 0.5f); tcRT.anchorMax = new Vector2(0.5f, 0.5f);
            tcRT.sizeDelta = new Vector2(500f, 110f);
            morningTextGroup = txtContainer.AddComponent<CanvasGroup>();
            morningTextGroup.alpha = 0f;

            var titleGO = new GameObject("DayTitle");
            titleGO.transform.SetParent(txtContainer.transform, false);
            var ttRT = titleGO.AddComponent<RectTransform>();
            ttRT.anchorMin = new Vector2(0f, 0.45f); ttRT.anchorMax = new Vector2(1f, 1f);
            ttRT.offsetMin = Vector2.zero; ttRT.offsetMax = Vector2.zero;
            morningTitleText = titleGO.AddComponent<Text>();
            morningTitleText.font = font;
            morningTitleText.fontSize = 38;
            morningTitleText.fontStyle = FontStyle.Bold;
            morningTitleText.alignment = TextAnchor.MiddleCenter;
            morningTitleText.color = UITheme.ParchmentCream;

            var subGO = new GameObject("DaySub");
            subGO.transform.SetParent(txtContainer.transform, false);
            var stRT = subGO.AddComponent<RectTransform>();
            stRT.anchorMin = new Vector2(0f, 0f); stRT.anchorMax = new Vector2(1f, 0.45f);
            stRT.offsetMin = Vector2.zero; stRT.offsetMax = Vector2.zero;
            morningSubText = subGO.AddComponent<Text>();
            morningSubText.font = font;
            morningSubText.fontSize = 14;
            morningSubText.fontStyle = FontStyle.Bold;
            morningSubText.alignment = TextAnchor.MiddleCenter;
            morningSubText.color = UITheme.HarvestGoldLight;

            canvasGO.SetActive(false);
        }
    }
}
