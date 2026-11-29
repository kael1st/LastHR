using UnityEngine;
using UnityEngine.UI;

namespace FarmingSystem
{
    /// <summary>
    /// Master HUD controller for displaying active quota targets, progress bar,
    /// deadline countdown, and early advancement button.
    /// Can automatically build or attach to the scene canvas if not manually assigned in inspector.
    /// </summary>
    public class QuotaHUD : MonoBehaviour
    {
        public static QuotaHUD Instance { get; private set; }

        [Header("UI References")]
        [SerializeField] private GameObject hudRoot;
        [SerializeField] private Text quotaTitleText;
        [SerializeField] private Text progressText;
        [SerializeField] private Image progressBarFill;
        [SerializeField] private Text deadlineText;
        [SerializeField] private Text statusBadgeText;
        [SerializeField] private Button advanceEarlyButton;
        [SerializeField] private Text advanceEarlyButtonText;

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
            if (hudRoot == null)
            {
                BuildHUD();
            }

            if (QuotaManager.Instance != null)
            {
                QuotaManager.Instance.OnQuotaUpdated  += UpdateDisplay;
                QuotaManager.Instance.OnQuotaMet      += OnQuotaMet;
                QuotaManager.Instance.OnQuotaAdvanced += OnQuotaAdvanced;

                UpdateDisplay(
                    QuotaManager.Instance.CurrentQuotaIndex,
                    QuotaManager.Instance.CurrentQuotaProgress,
                    QuotaManager.Instance.CurrentQuotaTarget,
                    QuotaManager.Instance.DaysRemaining
                );
            }

            if (advanceEarlyButton != null)
            {
                advanceEarlyButton.onClick.AddListener(OnAdvanceEarlyClicked);
            }
        }

        private void OnDestroy()
        {
            if (QuotaManager.Instance != null)
            {
                QuotaManager.Instance.OnQuotaUpdated  -= UpdateDisplay;
                QuotaManager.Instance.OnQuotaMet      -= OnQuotaMet;
                QuotaManager.Instance.OnQuotaAdvanced -= OnQuotaAdvanced;
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void UpdateDisplay(int quotaIndex, long currentProgress, long targetAmount, int daysRemaining)
        {
            int totalQuotas = QuotaManager.Instance != null ? QuotaManager.Instance.TotalQuotasToWin : 5;
            if (quotaTitleText != null)
            {
                quotaTitleText.text = $"QUOTA #{quotaIndex} / {totalQuotas}";
            }

            float ratio = targetAmount > 0 ? Mathf.Clamp01((float)currentProgress / targetAmount) : 0f;
            if (progressBarFill != null)
            {
                progressBarFill.fillAmount = ratio;
                progressBarFill.color = ratio >= 1f
                    ? UITheme.ForestGreenBright   // Muted forest green when met
                    : UITheme.HarvestGold;        // Harvest gold while progressing
            }

            if (progressText != null)
            {
                progressText.text = $"{currentProgress:N0} / {targetAmount:N0} G ({Mathf.FloorToInt(ratio * 100f)}%)";
            }

            bool isMet = currentProgress >= targetAmount;

            if (statusBadgeText != null)
            {
                statusBadgeText.text = isMet
                    ? "<color=#7AD684><b>[MET]</b></color>"
                    : "<color=#F5C451><b>[PENDING]</b></color>";
            }

            if (deadlineText != null)
            {
                if (daysRemaining <= 1)
                {
                    deadlineText.text = "<color=#F27A66><b>⚠ FINAL DAY!</b></color>";
                }
                else
                {
                    deadlineText.text = $"⏱ <b>{daysRemaining} Days Left</b>";
                }
            }

            if (advanceEarlyButton != null)
            {
                advanceEarlyButton.gameObject.SetActive(isMet);
                if (advanceEarlyButtonText != null)
                {
                    advanceEarlyButtonText.text = quotaIndex >= totalQuotas ? "FINISH ★" : "DELIVER ★";
                }
            }
        }

        private void OnQuotaMet(int quotaIndex)
        {
            AudioManager.Play(SFXType.QuotaMet, 0.85f);
            if (advanceEarlyButton != null)
            {
                advanceEarlyButton.gameObject.SetActive(true);
            }
        }

        private void OnQuotaAdvanced(int newQuotaIndex, long newTarget, int newDeadlineDays)
        {
            if (advanceEarlyButton != null)
            {
                advanceEarlyButton.gameObject.SetActive(false);
            }
        }

        private void OnAdvanceEarlyClicked()
        {
            AudioManager.Play(SFXType.UIClick, 0.85f);
            if (QuotaManager.Instance != null && QuotaManager.Instance.IsQuotaMet)
            {
                QuotaManager.Instance.AdvanceToNextQuota();
            }
        }

        public void BuildHUD()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) canvas = FindObjectOfType<Canvas>();
            if (canvas == null) return;

            Transform existing = canvas.transform.Find("QuotaHUDPanel");
            if (existing != null) Destroy(existing.gameObject);

            Font defaultFont = UITheme.GetDefaultFont();
            Sprite spPanelWood = UITheme.LoadRuntimeSprite("ui_panel_wood");
            Sprite spPill = UITheme.LoadRuntimeSprite("ui_pill");
            Sprite spBarFill = UITheme.LoadRuntimeSprite("ui_bar_fill");
            Sprite spBtnChunky = UITheme.LoadRuntimeSprite("ui_button_chunky");

            // Root panel (anchored directly below CoinHUD, top right)
            hudRoot = new GameObject("QuotaHUDPanel");
            hudRoot.transform.SetParent(canvas.transform, false);
            var rRT = hudRoot.AddComponent<RectTransform>();
            rRT.anchorMin = new Vector2(1f, 1f);
            rRT.anchorMax = new Vector2(1f, 1f);
            rRT.pivot = new Vector2(1f, 1f);
            rRT.anchoredPosition = new Vector2(-24f, -164f);
            rRT.sizeDelta = new Vector2(230f, 102f);

            var bgImg = hudRoot.AddComponent<Image>();
            UITheme.ApplySlicedSprite(bgImg, spPanelWood, Color.white);
            var hudShadow = hudRoot.AddComponent<Shadow>();
            hudShadow.effectColor = new Color(UITheme.DarkEspresso.r, UITheme.DarkEspresso.g, UITheme.DarkEspresso.b, 0.55f);
            hudShadow.effectDistance = new Vector2(0f, -2f);

            // Title & Status Row
            var titleGO = new GameObject("TitleText");
            titleGO.transform.SetParent(hudRoot.transform, false);
            var tRT = titleGO.AddComponent<RectTransform>();
            tRT.anchorMin = new Vector2(0f, 1f);
            tRT.anchorMax = new Vector2(0.6f, 1f);
            tRT.pivot = new Vector2(0f, 1f);
            tRT.anchoredPosition = new Vector2(12f, -9f);
            tRT.sizeDelta = new Vector2(0f, 20f);
            quotaTitleText = titleGO.AddComponent<Text>();
            quotaTitleText.font = defaultFont;
            quotaTitleText.fontSize = 13;
            quotaTitleText.fontStyle = FontStyle.Bold;
            quotaTitleText.color = UITheme.HarvestGoldLight;
            quotaTitleText.text = "QUOTA #1";
            UITheme.AddTextShadow(titleGO, 1f, -1f, 0.85f);

            var badgeGO = new GameObject("StatusBadge");
            badgeGO.transform.SetParent(hudRoot.transform, false);
            var bRT = badgeGO.AddComponent<RectTransform>();
            bRT.anchorMin = new Vector2(0.6f, 1f);
            bRT.anchorMax = new Vector2(1f, 1f);
            bRT.pivot = new Vector2(1f, 1f);
            bRT.anchoredPosition = new Vector2(-12f, -9f);
            bRT.sizeDelta = new Vector2(0f, 20f);
            statusBadgeText = badgeGO.AddComponent<Text>();
            statusBadgeText.font = defaultFont;
            statusBadgeText.fontSize = 11;
            statusBadgeText.alignment = TextAnchor.MiddleRight;
            statusBadgeText.supportRichText = true;
            statusBadgeText.text = "<color=#F5C451><b>[PENDING]</b></color>";

            // Progress Bar Background
            var barBgGO = new GameObject("ProgressBarBg");
            barBgGO.transform.SetParent(hudRoot.transform, false);
            var bbgRT = barBgGO.AddComponent<RectTransform>();
            bbgRT.anchorMin = new Vector2(0f, 1f);
            bbgRT.anchorMax = new Vector2(1f, 1f);
            bbgRT.pivot = new Vector2(0.5f, 1f);
            bbgRT.anchoredPosition = new Vector2(0f, -33f);
            bbgRT.sizeDelta = new Vector2(-24f, 15f);
            var bbgImg = barBgGO.AddComponent<Image>();
            UITheme.ApplySlicedSprite(bbgImg, spPill, UITheme.WoodInset);

            // Progress Bar Fill
            var fillGO = new GameObject("ProgressBarFill");
            fillGO.transform.SetParent(barBgGO.transform, false);
            var fillRT = fillGO.AddComponent<RectTransform>();
            fillRT.anchorMin = Vector2.zero;
            fillRT.anchorMax = Vector2.one;
            fillRT.offsetMin = new Vector2(3f, 3f);
            fillRT.offsetMax = new Vector2(-3f, -3f);
            progressBarFill = fillGO.AddComponent<Image>();
            if (spBarFill != null) progressBarFill.sprite = spBarFill;
            progressBarFill.type = Image.Type.Filled;
            progressBarFill.fillMethod = Image.FillMethod.Horizontal;
            progressBarFill.fillOrigin = 0;
            progressBarFill.fillAmount = 0.5f;
            progressBarFill.color = UITheme.HarvestGold;

            // Progress Text (numbers)
            var pTxtGO = new GameObject("ProgressText");
            pTxtGO.transform.SetParent(hudRoot.transform, false);
            var ptRT = pTxtGO.AddComponent<RectTransform>();
            ptRT.anchorMin = new Vector2(0f, 1f);
            ptRT.anchorMax = new Vector2(1f, 1f);
            ptRT.pivot = new Vector2(0.5f, 1f);
            ptRT.anchoredPosition = new Vector2(0f, -51f);
            ptRT.sizeDelta = new Vector2(-24f, 18f);
            progressText = pTxtGO.AddComponent<Text>();
            progressText.font = defaultFont;
            progressText.fontSize = 11;
            progressText.alignment = TextAnchor.MiddleCenter;
            progressText.color = UITheme.ParchmentCream;
            progressText.text = "0 / 200 G (0%)";

            // Deadline Countdown Text
            var dTxtGO = new GameObject("DeadlineText");
            dTxtGO.transform.SetParent(hudRoot.transform, false);
            var dtRT = dTxtGO.AddComponent<RectTransform>();
            dtRT.anchorMin = new Vector2(0f, 0f);
            dtRT.anchorMax = new Vector2(0.6f, 0f);
            dtRT.pivot = new Vector2(0f, 0f);
            dtRT.anchoredPosition = new Vector2(12f, 10f);
            dtRT.sizeDelta = new Vector2(0f, 22f);
            deadlineText = dTxtGO.AddComponent<Text>();
            deadlineText.font = defaultFont;
            deadlineText.fontSize = 11;
            deadlineText.alignment = TextAnchor.MiddleLeft;
            deadlineText.supportRichText = true;
            deadlineText.color = UITheme.ParchmentBeige;
            deadlineText.text = "⏱ <b>3 Days Left</b>";

            // Early Advance Button (shown when quota is met)
            var advBtnGO = new GameObject("AdvanceEarlyButton");
            advBtnGO.transform.SetParent(hudRoot.transform, false);
            var aRT = advBtnGO.AddComponent<RectTransform>();
            aRT.anchorMin = new Vector2(0.58f, 0f);
            aRT.anchorMax = new Vector2(1f, 0f);
            aRT.pivot = new Vector2(1f, 0f);
            aRT.anchoredPosition = new Vector2(-12f, 8f);
            aRT.sizeDelta = new Vector2(0f, 26f);
            var aImg = advBtnGO.AddComponent<Image>();
            UITheme.ApplySlicedSprite(aImg, spBtnChunky, UITheme.ForestGreen);
            advanceEarlyButton = advBtnGO.AddComponent<Button>();
            advanceEarlyButton.targetGraphic = aImg;
            UITheme.ConfigureButtonTransitions(advanceEarlyButton, UITheme.ForestGreen);

            var abTxtGO = new GameObject("Text");
            abTxtGO.transform.SetParent(advBtnGO.transform, false);
            var abtRT = abTxtGO.AddComponent<RectTransform>();
            abtRT.anchorMin = Vector2.zero; abtRT.anchorMax = Vector2.one;
            abtRT.offsetMin = new Vector2(2f, 2f); abtRT.offsetMax = new Vector2(-2f, 0f);
            advanceEarlyButtonText = abTxtGO.AddComponent<Text>();
            advanceEarlyButtonText.font = defaultFont;
            advanceEarlyButtonText.fontSize = 10;
            advanceEarlyButtonText.fontStyle = FontStyle.Bold;
            advanceEarlyButtonText.alignment = TextAnchor.MiddleCenter;
            advanceEarlyButtonText.color = UITheme.ParchmentCream;
            advanceEarlyButtonText.text = "DELIVER ★";

            advBtnGO.SetActive(false);
        }
    }
}
