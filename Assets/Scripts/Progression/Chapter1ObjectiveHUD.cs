using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FarmingSystem
{
    /// <summary>
    /// Contextual objective tracker and Stage 6 Daily Quota Decree modal for Chapter 1: FIRST HARVEST.
    /// Displays concise, non-intrusive guidance for Stages 1-5 and transitions into the
    /// Morning / Daytime / Before Deadline / Day End survival loop once Daily Quota is active.
    /// </summary>
    public class Chapter1ObjectiveHUD : MonoBehaviour
    {
        public static Chapter1ObjectiveHUD Instance { get; private set; }

        private GameObject panelRoot;
        private Text stageHeaderText;
        private Text objectiveTitleText;
        private Text hintBodyText;

        // Stage 6 Decree Modal
        private GameObject decreeModalRoot;
        private Text decreeBodyText;
        private Button beginQuotaButton;
        private bool wasTimePausedBeforeModal = false;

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
            BuildUI();

            if (Chapter1ProgressionManager.Instance != null)
            {
                Chapter1ProgressionManager.Instance.OnStageChanged += HandleStageChanged;
                Chapter1ProgressionManager.Instance.OnShowQuotaIntroEvent += ShowQuotaIntroModal;
            }

            if (TimeManager.Instance != null)
                TimeManager.Instance.OnTimeChanged += HandleTimeOrQuotaChanged;

            if (QuotaManager.Instance != null)
                QuotaManager.Instance.OnQuotaUpdated += HandleQuotaUpdated;

            if (WeatherManager.Instance != null)
                WeatherManager.Instance.OnWeatherChanged += HandleWeatherChanged;

            if (NPCQuestManager.Instance != null)
                NPCQuestManager.Instance.OnQuestsUpdated += HandleQuestsUpdated;

            if (Chapter2ProgressionManager.Instance != null)
            {
                Chapter2ProgressionManager.Instance.OnChapter2Started += RefreshDisplay;
                Chapter2ProgressionManager.Instance.OnChapter2Completed += RefreshDisplay;
            }

            RefreshDisplay();
            StartCoroutine(PlayChapter1FlashTransition());
        }

        private void OnDestroy()
        {
            if (Chapter1ProgressionManager.Instance != null)
            {
                Chapter1ProgressionManager.Instance.OnStageChanged -= HandleStageChanged;
                Chapter1ProgressionManager.Instance.OnShowQuotaIntroEvent -= ShowQuotaIntroModal;
            }

            if (TimeManager.Instance != null)
                TimeManager.Instance.OnTimeChanged -= HandleTimeOrQuotaChanged;

            if (QuotaManager.Instance != null)
                QuotaManager.Instance.OnQuotaUpdated -= HandleQuotaUpdated;

            if (WeatherManager.Instance != null)
                WeatherManager.Instance.OnWeatherChanged -= HandleWeatherChanged;

            if (NPCQuestManager.Instance != null)
                NPCQuestManager.Instance.OnQuestsUpdated -= HandleQuestsUpdated;

            if (Chapter2ProgressionManager.Instance != null)
            {
                Chapter2ProgressionManager.Instance.OnChapter2Started -= RefreshDisplay;
                Chapter2ProgressionManager.Instance.OnChapter2Completed -= RefreshDisplay;
            }

            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (decreeModalRoot != null && decreeModalRoot.activeSelf)
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape))
                {
                    OnBeginQuotaClicked();
                }
            }
        }

        private void HandleStageChanged(Chapter1Stage stage) => RefreshDisplay();
        private void HandleTimeOrQuotaChanged(int h, int m) => RefreshDisplay();
        private void HandleQuotaUpdated(int idx, long prog, long target, int days) => RefreshDisplay();
        private void HandleWeatherChanged(WeatherType w) => RefreshDisplay();
        private void HandleQuestsUpdated() => RefreshDisplay();

        public void RefreshDisplay()
        {
            if (panelRoot == null) return;

            var prog = Chapter1ProgressionManager.Instance;
            if (prog == null)
            {
                panelRoot.SetActive(false);
                return;
            }

            panelRoot.SetActive(true);

            switch (prog.CurrentStage)
            {
                case Chapter1Stage.Stage1_ExploreVillage:
                    stageHeaderText.text = "CHAPTER 1: FIRST HARVEST  •  STAGE 1/6";
                    objectiveTitleText.text = "Explore Willowbrook Village";
                    hintBodyText.text = "Step outside your cottage and explore the Village Square, Notice Board, and General Store. Talk to Old Farmer Bram or Shopkeeper Clara.";
                    break;

                case Chapter1Stage.Stage2_AcquireFirstSeeds:
                    stageHeaderText.text = "CHAPTER 1: FIRST HARVEST  •  STAGE 2/6";
                    objectiveTitleText.text = "Acquire Your First Seeds";
                    hintBodyText.text = "Visit Clara's General Store (east of the square) and spend your Coins to buy starter seeds like Turnips or Carrots.";
                    break;

                case Chapter1Stage.Stage3_PrepareFarmland:
                    stageHeaderText.text = "CHAPTER 1: FIRST HARVEST  •  STAGE 3/6";
                    objectiveTitleText.text = "Prepare Your Farmland";
                    if (!prog.HasTilledAnyPlot)
                        hintBodyText.text = "Head to your empty farmland west of the square. Equip your Hoe [1] and left-click soil to till it.";
                    else if (!prog.HasPlantedAnySeed)
                        hintBodyText.text = "Select your Seeds in the hotbar and left-click a tilled plot to plant them.";
                    else
                        hintBodyText.text = "Equip your Watering Can [2] and left-click the planted plot to water it.";
                    break;

                case Chapter1Stage.Stage4_GrowAndHarvest:
                    stageHeaderText.text = "CHAPTER 1: FIRST HARVEST  •  STAGE 4/6";
                    objectiveTitleText.text = "Grow & Harvest Your Crop";
                    hintBodyText.text = "Keep your crop watered as it grows through its stages (or sleep in your cottage bed after 7 PM). Click a ripe crop to harvest!";
                    break;

                case Chapter1Stage.Stage5_FirstTrading:
                    stageHeaderText.text = "CHAPTER 1: FIRST HARVEST  •  STAGE 5/6";
                    objectiveTitleText.text = "First Trading Experience";
                    hintBodyText.text = "Bring your harvested crops to Clara's Market Stall in the Village Square and sell them for Coins.";
                    break;

                case Chapter1Stage.Stage6_DailyQuotaIntro:
                    stageHeaderText.text = "CHAPTER 1: FIRST HARVEST  •  STAGE 6/6";
                    objectiveTitleText.text = "The Syndicate Arrives";
                    hintBodyText.text = "Read the Syndicate Tribute Decree to begin the Daily Quota challenge.";
                    break;

                case Chapter1Stage.Completed_DailyLoop:
                    if (Chapter2ProgressionManager.Instance != null && Chapter2ProgressionManager.Instance.IsChapter2Active)
                        UpdateChapter2Guidance();
                    else
                        UpdateDailyLoopGuidance();
                    break;
            }
        }

        private void UpdateChapter2Guidance()
        {
            var qm = QuotaManager.Instance;
            long target = qm != null ? qm.CurrentQuotaTarget : 150;
            long remaining = qm != null ? System.Math.Max(0, qm.CurrentQuotaTarget - qm.CurrentQuotaProgress) : target;
            bool isMet = qm != null && qm.IsQuotaMet;

            string weatherName = WeatherManager.Instance != null
                ? WeatherManager.GetWeatherDisplayName(WeatherManager.Instance.CurrentWeather).ToUpperInvariant()
                : "SUNNY";

            stageHeaderText.text = $"CHAPTER 2: CHANGING SKIES  •  {weatherName}";

            var nqm = NPCQuestManager.Instance;
            int done = nqm != null ? nqm.GetCompletedQuestCount() : 0;
            int total = nqm != null ? nqm.GetTotalQuestCount() : 3;

            objectiveTitleText.text = isMet
                ? $"Quota Met! Village Quests: {done}/{total}"
                : $"Quota: {remaining:N0} G Left  •  Quests: {done}/{total}";

            if (nqm != null && nqm.Quests.Count > 0)
            {
                var sb = new System.Text.StringBuilder();
                for (int i = 0; i < nqm.Quests.Count; i++)
                {
                    var q = nqm.Quests[i];
                    string mark = q.status == NPCQuestStatus.Completed ? "✓"
                        : (q.status == NPCQuestStatus.ReadyToTurnIn ? "★" : "•");
                    string suffix = q.status == NPCQuestStatus.ReadyToTurnIn ? " (Turn in!)" : "";
                    sb.Append($"{mark} {q.npcName.Split(' ')[q.npcName.Split(' ').Length - 1]}: {q.GetProgressLabel()}{suffix}");
                    if (i < nqm.Quests.Count - 1) sb.Append("\n");
                }
                hintBodyText.text = sb.ToString();
            }
            else
            {
                hintBodyText.text = WeatherManager.Instance != null
                    ? WeatherManager.GetWeatherShortEffect(WeatherManager.Instance.CurrentWeather)
                    : "Fulfill the Daily Quota and help villagers with their quests.";
            }
        }

        private void UpdateDailyLoopGuidance()
        {
            var qm = QuotaManager.Instance;
            int hour = TimeManager.Instance != null ? TimeManager.Instance.CurrentHour : 6;
            long target = qm != null ? qm.CurrentQuotaTarget : 75;
            long remaining = qm != null ? System.Math.Max(0, qm.CurrentQuotaTarget - qm.CurrentQuotaProgress) : target;
            bool isMet = qm != null && qm.IsQuotaMet;

            if (hour < 12)
            {
                stageHeaderText.text = "DAILY SURVIVAL  •  MORNING";
                objectiveTitleText.text = isMet ? "Daily Quota Met!" : $"Earn {target:N0} G Today";
                hintBodyText.text = isMet
                    ? "Today's quota is secured! Plant extra crops or save Coins for tomorrow."
                    : "Review today's quota, buy seeds at Clara's store, and prepare your farmland.";
            }
            else if (hour < 18)
            {
                stageHeaderText.text = "DAILY SURVIVAL  •  DAYTIME";
                objectiveTitleText.text = isMet ? "Daily Quota Met!" : $"{remaining:N0} G Left for Today";
                hintBodyText.text = isMet
                    ? "Keep tending crops for tomorrow's higher quota, or explore Willowbrook."
                    : "Water and tend your crops, talk to villagers, and harvest ripe produce.";
            }
            else if (hour < 19)
            {
                stageHeaderText.text = "DAILY SURVIVAL  •  BEFORE DEADLINE";
                objectiveTitleText.text = isMet ? "Ready for Day End" : $"⚠ Sell {remaining:N0} G Before Night!";
                hintBodyText.text = isMet
                    ? "Quota complete! Head back toward your cottage for 7:00 PM."
                    : "Collect your harvest and sell crops at the Village Square before sleeping!";
            }
            else
            {
                stageHeaderText.text = "DAILY SURVIVAL  •  DAY END";
                objectiveTitleText.text = isMet ? "Rest to Advance Day" : $"⚠ Unmet: Need {remaining:N0} G!";
                hintBodyText.text = isMet
                    ? "Sleep in your cottage bed (or press T) to advance to tomorrow's quota."
                    : "Do NOT sleep yet! Sell crops first—ending the day unmet triggers failure.";
            }
        }

        public void ShowQuotaIntroModal()
        {
            if (Stage6CutsceneUI.Instance == null)
            {
                var canvas = GetComponentInParent<Canvas>();
                if (canvas == null) canvas = FindObjectOfType<Canvas>();
                if (canvas != null && canvas.GetComponent<Stage6CutsceneUI>() == null)
                    canvas.gameObject.AddComponent<Stage6CutsceneUI>();
            }

            if (Stage6CutsceneUI.Instance != null)
            {
                Stage6CutsceneUI.Instance.Show();
                return;
            }

            if (decreeModalRoot == null) BuildUI();
            if (decreeModalRoot == null) return;

            long firstTarget = QuotaManager.Instance != null ? QuotaManager.Instance.CalculateQuotaTarget(1) : 75;
            if (decreeBodyText != null)
            {
                decreeBodyText.text =
                    "You have mastered the basics of planting, tending, and trading in Willowbrook.\n\n" +
                    "However, the <b>Agricultural Syndicate</b> has just posted a new mandate:\n\n" +
                    $"• Every active day now carries a <b>Daily Quota</b> (starting at <b>{firstTarget:N0} G</b> today).\n" +
                    "• Sell harvested crops before ending the day to meet your target.\n" +
                    "• Failing to meet a Daily Quota by day's end will cost you your farm.\n" +
                    "• If things go wrong, your <b>Pocket Watch</b> can rewind time by a day.";
            }

            if (TimeManager.Instance != null)
            {
                wasTimePausedBeforeModal = TimeManager.Instance.IsTimePaused;
                TimeManager.Instance.SetTimePaused(true);
            }

            decreeModalRoot.SetActive(true);
            AudioManager.Play(SFXType.UIOpen, 0.9f);
        }

        private void OnBeginQuotaClicked()
        {
            if (decreeModalRoot != null)
                decreeModalRoot.SetActive(false);

            if (TimeManager.Instance != null && !wasTimePausedBeforeModal)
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

            Font font = UITheme.GetDefaultFont();
            Sprite spPanelWood = UITheme.LoadRuntimeSprite("ui_panel_wood");
            Sprite spPanelParchment = UITheme.LoadRuntimeSprite("ui_panel_parchment");
            Sprite spBtnChunky = UITheme.LoadRuntimeSprite("ui_button_chunky");

            // 1. Compact Top-Left Objective Tracker (below DayHUD)
            Transform existing = canvas.transform.Find("Chapter1ObjectivePanel");
            if (existing != null) Destroy(existing.gameObject);

            panelRoot = new GameObject("Chapter1ObjectivePanel");
            panelRoot.transform.SetParent(canvas.transform, false);
            var rt = panelRoot.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(24f, -152f);
            rt.sizeDelta = new Vector2(330f, 108f);

            var bg = panelRoot.AddComponent<Image>();
            UITheme.ApplySlicedSprite(bg, spPanelWood, Color.white);

            // Header
            var hObj = new GameObject("StageHeader");
            hObj.transform.SetParent(panelRoot.transform, false);
            var hRT = hObj.AddComponent<RectTransform>();
            hRT.anchorMin = new Vector2(0f, 1f); hRT.anchorMax = new Vector2(1f, 1f);
            hRT.pivot = new Vector2(0.5f, 1f);
            hRT.anchoredPosition = new Vector2(0f, -8f);
            hRT.sizeDelta = new Vector2(-24f, 18f);
            stageHeaderText = hObj.AddComponent<Text>();
            stageHeaderText.font = font;
            stageHeaderText.fontSize = 11;
            stageHeaderText.fontStyle = FontStyle.Bold;
            stageHeaderText.color = UITheme.HarvestGoldLight;
            UITheme.AddTextShadow(hObj, 1f, -1f, 0.8f);

            // Title
            var tObj = new GameObject("ObjectiveTitle");
            tObj.transform.SetParent(panelRoot.transform, false);
            var tRT = tObj.AddComponent<RectTransform>();
            tRT.anchorMin = new Vector2(0f, 1f); tRT.anchorMax = new Vector2(1f, 1f);
            tRT.pivot = new Vector2(0.5f, 1f);
            tRT.anchoredPosition = new Vector2(0f, -27f);
            tRT.sizeDelta = new Vector2(-24f, 22f);
            objectiveTitleText = tObj.AddComponent<Text>();
            objectiveTitleText.font = font;
            objectiveTitleText.fontSize = 14;
            objectiveTitleText.fontStyle = FontStyle.Bold;
            objectiveTitleText.color = UITheme.ParchmentCream;
            UITheme.AddTextShadow(tObj, 1f, -1f, 0.8f);

            // Hint Body
            var bObj = new GameObject("HintBody");
            bObj.transform.SetParent(panelRoot.transform, false);
            var bRT = bObj.AddComponent<RectTransform>();
            bRT.anchorMin = new Vector2(0f, 0f); bRT.anchorMax = new Vector2(1f, 1f);
            bRT.offsetMin = new Vector2(12f, 8f);
            bRT.offsetMax = new Vector2(-12f, -50f);
            hintBodyText = bObj.AddComponent<Text>();
            hintBodyText.font = font;
            hintBodyText.fontSize = 11;
            hintBodyText.color = UITheme.ParchmentBeige;
            hintBodyText.alignment = TextAnchor.UpperLeft;

            // 2. Stage 6 Syndicate Decree Modal
            Transform existingModal = canvas.transform.Find("DailyQuotaIntroModal");
            if (existingModal != null) Destroy(existingModal.gameObject);

            decreeModalRoot = new GameObject("DailyQuotaIntroModal");
            decreeModalRoot.transform.SetParent(canvas.transform, false);
            var mRT = decreeModalRoot.AddComponent<RectTransform>();
            mRT.anchorMin = Vector2.zero; mRT.anchorMax = Vector2.one;
            mRT.offsetMin = Vector2.zero; mRT.offsetMax = Vector2.zero;
            var dim = decreeModalRoot.AddComponent<Image>();
            dim.color = new Color(0.06f, 0.04f, 0.03f, 0.72f);

            var card = new GameObject("DecreeCard");
            card.transform.SetParent(decreeModalRoot.transform, false);
            var cRT = card.AddComponent<RectTransform>();
            cRT.anchorMin = new Vector2(0.5f, 0.5f); cRT.anchorMax = new Vector2(0.5f, 0.5f);
            cRT.sizeDelta = new Vector2(560f, 360f);
            var cImg = card.AddComponent<Image>();
            UITheme.ApplySlicedSprite(cImg, spPanelParchment, Color.white);

            var titleGO = new GameObject("DecreeTitle");
            titleGO.transform.SetParent(card.transform, false);
            var dtRT = titleGO.AddComponent<RectTransform>();
            dtRT.anchorMin = new Vector2(0f, 1f); dtRT.anchorMax = new Vector2(1f, 1f);
            dtRT.pivot = new Vector2(0.5f, 1f);
            dtRT.anchoredPosition = new Vector2(0f, -20f);
            dtRT.sizeDelta = new Vector2(-40f, 34f);
            var dtText = titleGO.AddComponent<Text>();
            dtText.font = font;
            dtText.fontSize = 22;
            dtText.fontStyle = FontStyle.Bold;
            dtText.alignment = TextAnchor.MiddleCenter;
            dtText.color = UITheme.DarkEspresso;
            dtText.text = "SYNDICATE DAILY QUOTA DECREE";

            var bodyGO = new GameObject("DecreeBody");
            bodyGO.transform.SetParent(card.transform, false);
            var dbRT = bodyGO.AddComponent<RectTransform>();
            dbRT.anchorMin = Vector2.zero; dbRT.anchorMax = Vector2.one;
            dbRT.offsetMin = new Vector2(30f, 74f);
            dbRT.offsetMax = new Vector2(-30f, -64f);
            decreeBodyText = bodyGO.AddComponent<Text>();
            decreeBodyText.font = font;
            decreeBodyText.fontSize = 15;
            decreeBodyText.supportRichText = true;
            decreeBodyText.color = UITheme.DarkEspresso;
            decreeBodyText.alignment = TextAnchor.MiddleLeft;

            var btnGO = new GameObject("BeginQuotaButton");
            btnGO.transform.SetParent(card.transform, false);
            var btnRT = btnGO.AddComponent<RectTransform>();
            btnRT.anchorMin = new Vector2(0.5f, 0f); btnRT.anchorMax = new Vector2(0.5f, 0f);
            btnRT.pivot = new Vector2(0.5f, 0f);
            btnRT.anchoredPosition = new Vector2(0f, 20f);
            btnRT.sizeDelta = new Vector2(220f, 42f);
            var btnImg = btnGO.AddComponent<Image>();
            UITheme.ApplySlicedSprite(btnImg, spBtnChunky, UITheme.ForestGreen);
            beginQuotaButton = btnGO.AddComponent<Button>();
            beginQuotaButton.targetGraphic = btnImg;
            UITheme.ConfigureButtonTransitions(beginQuotaButton, UITheme.ForestGreen);
            beginQuotaButton.onClick.AddListener(OnBeginQuotaClicked);

            var btnTxtGO = new GameObject("Text");
            btnTxtGO.transform.SetParent(btnGO.transform, false);
            var btRT = btnTxtGO.AddComponent<RectTransform>();
            btRT.anchorMin = Vector2.zero; btRT.anchorMax = Vector2.one;
            btRT.offsetMin = Vector2.zero; btRT.offsetMax = Vector2.zero;
            var bt = btnTxtGO.AddComponent<Text>();
            bt.font = font;
            bt.fontSize = 15;
            bt.fontStyle = FontStyle.Bold;
            bt.alignment = TextAnchor.MiddleCenter;
            bt.color = UITheme.ParchmentCream;
            bt.text = "BEGIN DAILY QUOTA";

            decreeModalRoot.SetActive(false);
        }

        private IEnumerator PlayChapter1FlashTransition()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) canvas = FindObjectOfType<Canvas>();
            if (canvas == null) yield break;

            Font font = UITheme.GetDefaultFont();

            var root = new GameObject("Chapter1FlashTransition");
            root.transform.SetParent(canvas.transform, false);
            var rootRT = root.AddComponent<RectTransform>();
            rootRT.anchorMin = Vector2.zero; rootRT.anchorMax = Vector2.one;
            rootRT.offsetMin = Vector2.zero; rootRT.offsetMax = Vector2.zero;

            var overrideCanvas = root.AddComponent<Canvas>();
            overrideCanvas.overrideSorting = true;
            overrideCanvas.sortingOrder = 300;

            var cg = root.AddComponent<CanvasGroup>();
            cg.alpha = 1f;
            cg.blocksRaycasts = false;
            cg.interactable = false;

            // Dark atmospheric backdrop
            var bg = root.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.04f, 0.03f, 0.88f);
            bg.raycastTarget = false;

            // Warm flash overlay
            var flashGO = new GameObject("FlashOverlay");
            flashGO.transform.SetParent(root.transform, false);
            var fRT = flashGO.AddComponent<RectTransform>();
            fRT.anchorMin = Vector2.zero; fRT.anchorMax = Vector2.one;
            fRT.offsetMin = Vector2.zero; fRT.offsetMax = Vector2.zero;
            var flashImg = flashGO.AddComponent<Image>();
            flashImg.color = new Color(1f, 0.95f, 0.82f, 0.85f);
            flashImg.raycastTarget = false;

            // Center title stack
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
            title.text = "CHAPTER 1: FIRST HARVEST";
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
            sub.text = "Explore Willowbrook, plant your first seeds, and build your homestead.";
            sub.raycastTarget = false;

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
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape))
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
            FarmingSystem.UI.ControlsPopupController.ShowPendingPopup();
        }
    }
}
