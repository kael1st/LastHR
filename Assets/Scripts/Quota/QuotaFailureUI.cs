using UnityEngine;
using UnityEngine.UI;

namespace FarmingSystem
{
    /// <summary>
    /// Dedicated Failure Screen displayed when the player fails to meet a quota deadline.
    /// Halts normal gameplay and presents the narrative loss (farm seizure), statistics
    /// (failed quota, required amount, achieved amount, shortfall), and clean restart/menu options.
    /// </summary>
    public class QuotaFailureUI : MonoBehaviour
    {
        public static QuotaFailureUI Instance { get; private set; }

        [Header("UI Root & Elements")]
        [SerializeField] private GameObject failurePanelRoot;
        [SerializeField] private Text failureTitleText;
        [SerializeField] private Text failureSubtitleText;
        [SerializeField] private Text narrativeBodyText;
        [SerializeField] private Text quotaIndexText;
        [SerializeField] private Text requiredAmountText;
        [SerializeField] private Text achievedAmountText;
        [SerializeField] private Text shortfallAmountText;
        [SerializeField] private Text daysSurvivedText;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button mainMenuButton;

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
            if (failurePanelRoot == null)
            {
                BuildFailureUI();
            }

            if (failurePanelRoot != null)
            {
                failurePanelRoot.SetActive(false);
            }

            if (QuotaManager.Instance != null)
            {
                QuotaManager.Instance.OnGameOver += ShowFailureScreen;
            }

            if (restartButton != null)
            {
                restartButton.onClick.AddListener(OnRestartClicked);
            }

            if (mainMenuButton != null)
            {
                mainMenuButton.onClick.AddListener(OnMainMenuClicked);
            }
        }

        private void OnDestroy()
        {
            if (QuotaManager.Instance != null)
            {
                QuotaManager.Instance.OnGameOver -= ShowFailureScreen;
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void ShowFailureScreen(int failedQuotaIndex, long requiredTarget, long achievedAmount)
        {
            if (failurePanelRoot == null)
            {
                BuildFailureUI();
            }

            if (failurePanelRoot == null) return;

            long shortfall = System.Math.Max(0, requiredTarget - achievedAmount);
            int currentDay = GardenManager.Instance != null ? GardenManager.Instance.CurrentDay : 1;

            if (quotaIndexText != null) quotaIndexText.text = $"Failed at: <b>Quota #{failedQuotaIndex}</b>";
            if (requiredAmountText != null) requiredAmountText.text = $"Required Tribute: <b>{requiredTarget:N0} G</b>";
            if (achievedAmountText != null) achievedAmountText.text = $"Amount Delivered: <b>{achievedAmount:N0} G</b>";
            if (shortfallAmountText != null) shortfallAmountText.text = $"Unpaid Shortfall: <color=#FF5555><b>-{shortfall:N0} G</b></color>";
            if (daysSurvivedText != null) daysSurvivedText.text = $"Days Survived: <b>{currentDay} Days</b>";

            failurePanelRoot.SetActive(true);
        }

        public void HideFailureScreen()
        {
            if (failurePanelRoot != null)
            {
                failurePanelRoot.SetActive(false);
            }
        }

        private void OnRestartClicked()
        {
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
            if (QuotaManager.Instance != null)
            {
                QuotaManager.Instance.ReturnToMainMenu();
            }
            else
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
            }
        }

        public void BuildFailureUI()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) canvas = FindObjectOfType<Canvas>();
            if (canvas == null) return;

            Transform existing = canvas.transform.Find("QuotaFailurePanel");
            if (existing != null) Destroy(existing.gameObject);

            Font defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (defaultFont == null) defaultFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

            // Full-screen backdrop
            failurePanelRoot = new GameObject("QuotaFailurePanel");
            failurePanelRoot.transform.SetParent(canvas.transform, false);
            var rootRT = failurePanelRoot.AddComponent<RectTransform>();
            rootRT.anchorMin = Vector2.zero;
            rootRT.anchorMax = Vector2.one;
            rootRT.offsetMin = rootRT.offsetMax = Vector2.zero;

            var bgImg = failurePanelRoot.AddComponent<Image>();
            bgImg.color = new Color(0.04f, 0.04f, 0.06f, 0.94f);

            // Centered Modal Window
            var modalGO = new GameObject("FailureModal");
            modalGO.transform.SetParent(failurePanelRoot.transform, false);
            var mRT = modalGO.AddComponent<RectTransform>();
            mRT.anchorMin = new Vector2(0.5f, 0.5f);
            mRT.anchorMax = new Vector2(0.5f, 0.5f);
            mRT.pivot = new Vector2(0.5f, 0.5f);
            mRT.sizeDelta = new Vector2(560f, 480f);

            var mImg = modalGO.AddComponent<Image>();
            mImg.color = new Color(0.10f, 0.10f, 0.13f, 0.98f);

            var outline = modalGO.AddComponent<Outline>();
            outline.effectColor = new Color(0.6f, 0.15f, 0.15f, 1f);
            outline.effectDistance = new Vector2(2f, -2f);

            // Header Banner
            var headerGO = new GameObject("Header");
            headerGO.transform.SetParent(modalGO.transform, false);
            var hRT = headerGO.AddComponent<RectTransform>();
            hRT.anchorMin = new Vector2(0f, 1f);
            hRT.anchorMax = new Vector2(1f, 1f);
            hRT.pivot = new Vector2(0.5f, 1f);
            hRT.anchoredPosition = new Vector2(0f, 0f);
            hRT.sizeDelta = new Vector2(0f, 54f);
            var hImg = headerGO.AddComponent<Image>();
            hImg.color = new Color(0.35f, 0.10f, 0.10f, 1f);

            // Title
            var titleGO = new GameObject("TitleText");
            titleGO.transform.SetParent(headerGO.transform, false);
            var tRT = titleGO.AddComponent<RectTransform>();
            tRT.anchorMin = Vector2.zero; tRT.anchorMax = Vector2.one;
            tRT.offsetMin = tRT.offsetMax = Vector2.zero;
            failureTitleText = titleGO.AddComponent<Text>();
            failureTitleText.font = defaultFont;
            failureTitleText.fontSize = 22;
            failureTitleText.fontStyle = FontStyle.Bold;
            failureTitleText.alignment = TextAnchor.MiddleCenter;
            failureTitleText.color = new Color(1.0f, 0.9f, 0.85f);
            failureTitleText.text = "FARM SEIZED — RUN FAILED";

            // Subtitle
            var subGO = new GameObject("SubtitleText");
            subGO.transform.SetParent(modalGO.transform, false);
            var subRT = subGO.AddComponent<RectTransform>();
            subRT.anchorMin = new Vector2(0f, 1f);
            subRT.anchorMax = new Vector2(1f, 1f);
            subRT.pivot = new Vector2(0.5f, 1f);
            subRT.anchoredPosition = new Vector2(0f, -62f);
            subRT.sizeDelta = new Vector2(0f, 26f);
            failureSubtitleText = subGO.AddComponent<Text>();
            failureSubtitleText.font = defaultFont;
            failureSubtitleText.fontSize = 14;
            failureSubtitleText.fontStyle = FontStyle.Bold;
            failureSubtitleText.alignment = TextAnchor.MiddleCenter;
            failureSubtitleText.color = new Color(1.0f, 0.45f, 0.45f);
            failureSubtitleText.text = "The Quota Deadline Expired Without Settlement.";

            // Narrative Body
            var bodyGO = new GameObject("NarrativeText");
            bodyGO.transform.SetParent(modalGO.transform, false);
            var bRT = bodyGO.AddComponent<RectTransform>();
            bRT.anchorMin = new Vector2(0f, 1f);
            bRT.anchorMax = new Vector2(1f, 1f);
            bRT.pivot = new Vector2(0.5f, 1f);
            bRT.anchoredPosition = new Vector2(0f, -92f);
            bRT.sizeDelta = new Vector2(-40f, 90f);
            narrativeBodyText = bodyGO.AddComponent<Text>();
            narrativeBodyText.font = defaultFont;
            narrativeBodyText.fontSize = 12;
            narrativeBodyText.lineSpacing = 1.25f;
            narrativeBodyText.alignment = TextAnchor.MiddleCenter;
            narrativeBodyText.color = new Color(0.85f, 0.85f, 0.88f);
            narrativeBodyText.text = "You failed to deliver sufficient coins to satisfy the mandatory quota before the deadline expired. At dawn, armed Syndicate foreclosers seized the perimeter, confiscated your tools, and revoked your lease. The land is forfeit.";

            // Stats Card Box
            var statsBoxGO = new GameObject("StatsBox");
            statsBoxGO.transform.SetParent(modalGO.transform, false);
            var sbRT = statsBoxGO.AddComponent<RectTransform>();
            sbRT.anchorMin = new Vector2(0f, 1f);
            sbRT.anchorMax = new Vector2(1f, 1f);
            sbRT.pivot = new Vector2(0.5f, 1f);
            sbRT.anchoredPosition = new Vector2(0f, -192f);
            sbRT.sizeDelta = new Vector2(-48f, 175f);
            var sbImg = statsBoxGO.AddComponent<Image>();
            sbImg.color = new Color(0.06f, 0.06f, 0.08f, 0.9f);

            // Stat text entries
            quotaIndexText = CreateStatLine(statsBoxGO.transform, "QuotaIndex", -12f, defaultFont);
            requiredAmountText = CreateStatLine(statsBoxGO.transform, "Required", -42f, defaultFont);
            achievedAmountText = CreateStatLine(statsBoxGO.transform, "Achieved", -72f, defaultFont);
            shortfallAmountText = CreateStatLine(statsBoxGO.transform, "Shortfall", -102f, defaultFont);
            daysSurvivedText = CreateStatLine(statsBoxGO.transform, "DaysSurvived", -132f, defaultFont);

            // Action Buttons Row
            // 1. Restart Run Button
            var rstGO = new GameObject("RestartButton");
            rstGO.transform.SetParent(modalGO.transform, false);
            var rstRT = rstGO.AddComponent<RectTransform>();
            rstRT.anchorMin = new Vector2(0.5f, 0f);
            rstRT.anchorMax = new Vector2(0.5f, 0f);
            rstRT.pivot = new Vector2(1f, 0f);
            rstRT.anchoredPosition = new Vector2(-15f, 24f);
            rstRT.sizeDelta = new Vector2(190f, 44f);
            var rstImg = rstGO.AddComponent<Image>();
            rstImg.color = new Color(0.22f, 0.55f, 0.28f);
            restartButton = rstGO.AddComponent<Button>();

            var rstTxtGO = new GameObject("Text");
            rstTxtGO.transform.SetParent(rstGO.transform, false);
            var rsttRT = rstTxtGO.AddComponent<RectTransform>();
            rsttRT.anchorMin = Vector2.zero; rsttRT.anchorMax = Vector2.one;
            rsttRT.offsetMin = rsttRT.offsetMax = Vector2.zero;
            var rstTxt = rstTxtGO.AddComponent<Text>();
            rstTxt.font = defaultFont;
            rstTxt.fontSize = 14;
            rstTxt.fontStyle = FontStyle.Bold;
            rstTxt.alignment = TextAnchor.MiddleCenter;
            rstTxt.color = Color.white;
            rstTxt.text = "RESTART RUN";

            // 2. Main Menu Button
            var menuGO = new GameObject("MainMenuButton");
            menuGO.transform.SetParent(modalGO.transform, false);
            var mnuRT = menuGO.AddComponent<RectTransform>();
            mnuRT.anchorMin = new Vector2(0.5f, 0f);
            mnuRT.anchorMax = new Vector2(0.5f, 0f);
            mnuRT.pivot = new Vector2(0f, 0f);
            mnuRT.anchoredPosition = new Vector2(15f, 24f);
            mnuRT.sizeDelta = new Vector2(190f, 44f);
            var mnuImg = menuGO.AddComponent<Image>();
            mnuImg.color = new Color(0.25f, 0.28f, 0.35f);
            mainMenuButton = menuGO.AddComponent<Button>();

            var mnuTxtGO = new GameObject("Text");
            mnuTxtGO.transform.SetParent(menuGO.transform, false);
            var mnutRT = mnuTxtGO.AddComponent<RectTransform>();
            mnutRT.anchorMin = Vector2.zero; mnutRT.anchorMax = Vector2.one;
            mnutRT.offsetMin = mnutRT.offsetMax = Vector2.zero;
            var mnuTxt = mnuTxtGO.AddComponent<Text>();
            mnuTxt.font = defaultFont;
            mnuTxt.fontSize = 14;
            mnuTxt.fontStyle = FontStyle.Bold;
            mnuTxt.alignment = TextAnchor.MiddleCenter;
            mnuTxt.color = Color.white;
            mnuTxt.text = "MAIN MENU";

            failurePanelRoot.SetActive(false);
        }

        private Text CreateStatLine(Transform parent, string name, float posY, Font font)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, posY);
            rt.sizeDelta = new Vector2(-30f, 24f);
            var txt = go.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = 13;
            txt.alignment = TextAnchor.MiddleLeft;
            txt.supportRichText = true;
            txt.color = new Color(0.9f, 0.9f, 0.92f);
            return txt;
        }
    }
}
