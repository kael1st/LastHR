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
            AudioManager.EnsureInstance().PlayBGM(BGMTrack.CutsceneSerious, 0.9f);
            AudioManager.Play(SFXType.QuotaFail, 0.95f);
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

        public void BuildFailureUI()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) canvas = FindObjectOfType<Canvas>();
            if (canvas == null) return;

            Transform existing = canvas.transform.Find("QuotaFailurePanel");
            if (existing != null) Destroy(existing.gameObject);

            Font defaultFont = UITheme.GetDefaultFont();
            Sprite spPanelWood = UITheme.LoadRuntimeSprite("ui_panel_wood");
            Sprite spHeaderDanger = UITheme.LoadRuntimeSprite("ui_header_danger");
            Sprite spPanelInset = UITheme.LoadRuntimeSprite("ui_panel_inset");
            Sprite spBtnChunky = UITheme.LoadRuntimeSprite("ui_button_chunky");

            // Full-screen backdrop
            failurePanelRoot = new GameObject("QuotaFailurePanel");
            failurePanelRoot.transform.SetParent(canvas.transform, false);
            var rootRT = failurePanelRoot.AddComponent<RectTransform>();
            rootRT.anchorMin = Vector2.zero;
            rootRT.anchorMax = Vector2.one;
            rootRT.offsetMin = rootRT.offsetMax = Vector2.zero;

            var bgImg = failurePanelRoot.AddComponent<Image>();
            bgImg.color = new Color(0.08f, 0.04f, 0.03f, 0.90f);

            // Centered Modal Window
            var modalGO = new GameObject("FailureModal");
            modalGO.transform.SetParent(failurePanelRoot.transform, false);
            var mRT = modalGO.AddComponent<RectTransform>();
            mRT.anchorMin = new Vector2(0.5f, 0.5f);
            mRT.anchorMax = new Vector2(0.5f, 0.5f);
            mRT.pivot = new Vector2(0.5f, 0.5f);
            mRT.sizeDelta = new Vector2(580f, 495f);

            var mImg = modalGO.AddComponent<Image>();
            UITheme.ApplySlicedSprite(mImg, spPanelWood, Color.white);

            // Header Banner
            var headerGO = new GameObject("Header");
            headerGO.transform.SetParent(modalGO.transform, false);
            var hRT = headerGO.AddComponent<RectTransform>();
            hRT.anchorMin = new Vector2(0f, 1f);
            hRT.anchorMax = new Vector2(1f, 1f);
            hRT.pivot = new Vector2(0.5f, 1f);
            hRT.anchoredPosition = new Vector2(0f, -8f);
            hRT.sizeDelta = new Vector2(-16f, 54f);
            var hImg = headerGO.AddComponent<Image>();
            UITheme.ApplySlicedSprite(hImg, spHeaderDanger, Color.white);

            // Title
            var titleGO = new GameObject("TitleText");
            titleGO.transform.SetParent(headerGO.transform, false);
            var tRT = titleGO.AddComponent<RectTransform>();
            tRT.anchorMin = Vector2.zero; tRT.anchorMax = Vector2.one;
            tRT.offsetMin = tRT.offsetMax = Vector2.zero;
            failureTitleText = titleGO.AddComponent<Text>();
            failureTitleText.font = defaultFont;
            failureTitleText.fontSize = 21;
            failureTitleText.fontStyle = FontStyle.Bold;
            failureTitleText.alignment = TextAnchor.MiddleCenter;
            failureTitleText.color = UITheme.ParchmentCream;
            failureTitleText.text = "FARM SEIZED — RUN FAILED";
            UITheme.AddTextShadow(titleGO, 1.5f, -1.5f, 0.85f);

            // Subtitle
            var subGO = new GameObject("SubtitleText");
            subGO.transform.SetParent(modalGO.transform, false);
            var subRT = subGO.AddComponent<RectTransform>();
            subRT.anchorMin = new Vector2(0f, 1f);
            subRT.anchorMax = new Vector2(1f, 1f);
            subRT.pivot = new Vector2(0.5f, 1f);
            subRT.anchoredPosition = new Vector2(0f, -70f);
            subRT.sizeDelta = new Vector2(0f, 26f);
            failureSubtitleText = subGO.AddComponent<Text>();
            failureSubtitleText.font = defaultFont;
            failureSubtitleText.fontSize = 14;
            failureSubtitleText.fontStyle = FontStyle.Bold;
            failureSubtitleText.alignment = TextAnchor.MiddleCenter;
            failureSubtitleText.color = UITheme.DangerSoft;
            failureSubtitleText.text = "The Quota Deadline Expired Without Settlement.";

            // Narrative Body
            var bodyGO = new GameObject("NarrativeText");
            bodyGO.transform.SetParent(modalGO.transform, false);
            var bRT = bodyGO.AddComponent<RectTransform>();
            bRT.anchorMin = new Vector2(0f, 1f);
            bRT.anchorMax = new Vector2(1f, 1f);
            bRT.pivot = new Vector2(0.5f, 1f);
            bRT.anchoredPosition = new Vector2(0f, -100f);
            bRT.sizeDelta = new Vector2(-44f, 88f);
            narrativeBodyText = bodyGO.AddComponent<Text>();
            narrativeBodyText.font = defaultFont;
            narrativeBodyText.fontSize = 12;
            narrativeBodyText.lineSpacing = 1.25f;
            narrativeBodyText.alignment = TextAnchor.MiddleCenter;
            narrativeBodyText.color = UITheme.ParchmentBeige;
            narrativeBodyText.text = "You failed to deliver sufficient coins to satisfy the mandatory quota before the deadline expired. At dawn, armed Syndicate foreclosers seized the perimeter, confiscated your tools, and revoked your lease. The land is forfeit.";

            // Stats Card Box
            var statsBoxGO = new GameObject("StatsBox");
            statsBoxGO.transform.SetParent(modalGO.transform, false);
            var sbRT = statsBoxGO.AddComponent<RectTransform>();
            sbRT.anchorMin = new Vector2(0f, 1f);
            sbRT.anchorMax = new Vector2(1f, 1f);
            sbRT.pivot = new Vector2(0.5f, 1f);
            sbRT.anchoredPosition = new Vector2(0f, -198f);
            sbRT.sizeDelta = new Vector2(-48f, 175f);
            var sbImg = statsBoxGO.AddComponent<Image>();
            UITheme.ApplySlicedSprite(sbImg, spPanelInset, Color.white);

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
            rstRT.sizeDelta = new Vector2(195f, 46f);
            var rstImg = rstGO.AddComponent<Image>();
            UITheme.ApplySlicedSprite(rstImg, spBtnChunky, UITheme.ForestGreen);
            restartButton = rstGO.AddComponent<Button>();
            restartButton.targetGraphic = rstImg;
            UITheme.ConfigureButtonTransitions(restartButton, UITheme.ForestGreen);

            var rstTxtGO = new GameObject("Text");
            rstTxtGO.transform.SetParent(rstGO.transform, false);
            var rsttRT = rstTxtGO.AddComponent<RectTransform>();
            rsttRT.anchorMin = Vector2.zero; rsttRT.anchorMax = Vector2.one;
            rsttRT.offsetMin = new Vector2(4f, 2f); rsttRT.offsetMax = new Vector2(-4f, 0f);
            var rstTxt = rstTxtGO.AddComponent<Text>();
            rstTxt.font = defaultFont;
            rstTxt.fontSize = 14;
            rstTxt.fontStyle = FontStyle.Bold;
            rstTxt.alignment = TextAnchor.MiddleCenter;
            rstTxt.color = UITheme.ParchmentCream;
            rstTxt.text = "RESTART RUN";
            UITheme.AddTextShadow(rstTxtGO, 1f, -1f, 0.85f);

            // 2. Main Menu Button
            var menuGO = new GameObject("MainMenuButton");
            menuGO.transform.SetParent(modalGO.transform, false);
            var mnuRT = menuGO.AddComponent<RectTransform>();
            mnuRT.anchorMin = new Vector2(0.5f, 0f);
            mnuRT.anchorMax = new Vector2(0.5f, 0f);
            mnuRT.pivot = new Vector2(0f, 0f);
            mnuRT.anchoredPosition = new Vector2(15f, 24f);
            mnuRT.sizeDelta = new Vector2(195f, 46f);
            var mnuImg = menuGO.AddComponent<Image>();
            UITheme.ApplySlicedSprite(mnuImg, spBtnChunky, UITheme.WoodMedium);
            mainMenuButton = menuGO.AddComponent<Button>();
            mainMenuButton.targetGraphic = mnuImg;
            UITheme.ConfigureButtonTransitions(mainMenuButton, UITheme.WoodMedium);

            var mnuTxtGO = new GameObject("Text");
            mnuTxtGO.transform.SetParent(menuGO.transform, false);
            var mnutRT = mnuTxtGO.AddComponent<RectTransform>();
            mnutRT.anchorMin = Vector2.zero; mnutRT.anchorMax = Vector2.one;
            mnutRT.offsetMin = new Vector2(4f, 2f); mnutRT.offsetMax = new Vector2(-4f, 0f);
            var mnuTxt = mnuTxtGO.AddComponent<Text>();
            mnuTxt.font = defaultFont;
            mnuTxt.fontSize = 14;
            mnuTxt.fontStyle = FontStyle.Bold;
            mnuTxt.alignment = TextAnchor.MiddleCenter;
            mnuTxt.color = UITheme.ParchmentCream;
            mnuTxt.text = "MAIN MENU";
            UITheme.AddTextShadow(mnuTxtGO, 1f, -1f, 0.85f);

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
