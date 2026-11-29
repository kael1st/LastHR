using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FarmingSystem.UI
{
    /// <summary>
    /// In-game Audio & Settings modal for gameplay scenes.
    /// Provides Master, BGM, and SFX volume sliders, mute toggles, fullscreen toggle,
    /// and a quick return-to-menu option. Accessible via HUD button or F10 / Escape.
    /// </summary>
    public class InGameSettingsUI : MonoBehaviour
    {
        public static InGameSettingsUI Instance { get; private set; }
        private static bool hookRegistered;

        private GameObject settingsModalRoot;
        private Button hudOpenButton;

        private Slider masterSlider;
        private Text masterValueText;
        private Slider bgmSlider;
        private Text bgmValueText;
        private Toggle bgmMuteToggle;
        private Slider sfxSlider;
        private Text sfxValueText;
        private Toggle sfxMuteToggle;
        private Toggle fullscreenToggle;

        private bool isOpen;
        private bool isSyncingUI;
        private bool pausedBySelf;

        public bool IsOpen => isOpen;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void RegisterSceneHook()
        {
            if (hookRegistered) return;
            hookRegistered = true;
            SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "MainMenu") return;
            if (Instance != null) return;

            Canvas canvas = FindObjectOfType<Canvas>();
            if (canvas == null) return;

            var host = new GameObject("InGameSettingsUI");
            host.transform.SetParent(canvas.transform, false);
            host.AddComponent<InGameSettingsUI>();
        }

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
            if (AudioManager.Instance != null)
                AudioManager.Instance.OnAudioSettingsChanged += SyncUI;
        }

        private void OnDestroy()
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.OnAudioSettingsChanged -= SyncUI;
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F10))
            {
                if (isOpen) Close();
                else Open();
                return;
            }

            if (isOpen && Input.GetKeyDown(KeyCode.Escape))
            {
                Close();
            }
        }

        public void Open()
        {
            if (isOpen || settingsModalRoot == null) return;
            isOpen = true;
            SyncUI();
            settingsModalRoot.SetActive(true);
            settingsModalRoot.transform.SetAsLastSibling();

            if (TimeManager.Instance != null && !TimeManager.Instance.IsTimePaused)
            {
                TimeManager.Instance.SetTimePaused(true);
                pausedBySelf = true;
            }
            else
            {
                pausedBySelf = false;
            }

            AudioManager.Play(SFXType.UIOpen);
        }

        public void Close()
        {
            if (!isOpen || settingsModalRoot == null) return;
            isOpen = false;
            settingsModalRoot.SetActive(false);

            if (pausedBySelf && TimeManager.Instance != null)
            {
                TimeManager.Instance.SetTimePaused(false);
                pausedBySelf = false;
            }

            AudioManager.Play(SFXType.UIClose);
        }

        private void SyncUI()
        {
            var audioMgr = AudioManager.EnsureInstance();
            isSyncingUI = true;

            if (masterSlider != null) masterSlider.value = audioMgr.MasterVolume;
            if (masterValueText != null) masterValueText.text = $"{Mathf.RoundToInt(audioMgr.MasterVolume * 100f)}%";

            if (bgmSlider != null) bgmSlider.value = audioMgr.BgmVolume;
            if (bgmValueText != null)
                bgmValueText.text = audioMgr.IsBgmMuted ? "MUTED" : $"{Mathf.RoundToInt(audioMgr.BgmVolume * 100f)}%";
            if (bgmMuteToggle != null) bgmMuteToggle.isOn = audioMgr.IsBgmMuted;

            if (sfxSlider != null) sfxSlider.value = audioMgr.SfxVolume;
            if (sfxValueText != null)
                sfxValueText.text = audioMgr.IsSfxMuted ? "MUTED" : $"{Mathf.RoundToInt(audioMgr.SfxVolume * 100f)}%";
            if (sfxMuteToggle != null) sfxMuteToggle.isOn = audioMgr.IsSfxMuted;

            if (fullscreenToggle != null) fullscreenToggle.isOn = Screen.fullScreen;

            isSyncingUI = false;
        }

        private void BuildUI()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) canvas = FindObjectOfType<Canvas>();
            if (canvas == null) return;

            Font font = UITheme.GetDefaultFont();
            Sprite spWood = UITheme.LoadRuntimeSprite("ui_panel_wood");
            Sprite spBtn = UITheme.LoadRuntimeSprite("ui_button_chunky");
            Sprite spPill = UITheme.LoadRuntimeSprite("ui_pill");
            Sprite spInset = UITheme.LoadRuntimeSprite("ui_panel_inset");

            // 1. Small HUD Settings Button (Bottom-Right)
            var btnGO = new GameObject("HudSettingsButton");
            btnGO.transform.SetParent(canvas.transform, false);
            var bRT = btnGO.AddComponent<RectTransform>();
            bRT.anchorMin = new Vector2(1f, 0f);
            bRT.anchorMax = new Vector2(1f, 0f);
            bRT.pivot = new Vector2(1f, 0f);
            bRT.anchoredPosition = new Vector2(-18f, 18f);
            bRT.sizeDelta = new Vector2(126f, 36f);

            var bImg = btnGO.AddComponent<Image>();
            UITheme.ApplySlicedSprite(bImg, spPill, new Color(0.18f, 0.14f, 0.12f, 0.92f));
            hudOpenButton = btnGO.AddComponent<Button>();
            hudOpenButton.onClick.AddListener(() =>
            {
                if (isOpen) Close();
                else Open();
            });

            var bTxtGO = new GameObject("Label");
            bTxtGO.transform.SetParent(btnGO.transform, false);
            var btRT = bTxtGO.AddComponent<RectTransform>();
            btRT.anchorMin = Vector2.zero; btRT.anchorMax = Vector2.one;
            btRT.offsetMin = btRT.offsetMax = Vector2.zero;
            var bTxt = bTxtGO.AddComponent<Text>();
            bTxt.font = font; bTxt.fontSize = 13; bTxt.fontStyle = FontStyle.Bold;
            bTxt.alignment = TextAnchor.MiddleCenter;
            bTxt.color = UITheme.HarvestGoldLight;
            bTxt.text = "Audio / Settings";
            UITheme.AddTextShadow(bTxtGO);

            // 2. Fullscreen Modal Backdrop
            settingsModalRoot = new GameObject("InGameSettingsModal");
            settingsModalRoot.transform.SetParent(canvas.transform, false);
            var rRT = settingsModalRoot.AddComponent<RectTransform>();
            rRT.anchorMin = Vector2.zero; rRT.anchorMax = Vector2.one;
            rRT.offsetMin = rRT.offsetMax = Vector2.zero;
            var rImg = settingsModalRoot.AddComponent<Image>();
            rImg.color = new Color(0.04f, 0.03f, 0.03f, 0.78f);

            // 3. Centered Card
            var boxGO = new GameObject("SettingsBox");
            boxGO.transform.SetParent(settingsModalRoot.transform, false);
            var boxRT = boxGO.AddComponent<RectTransform>();
            boxRT.anchorMin = new Vector2(0.5f, 0.5f);
            boxRT.anchorMax = new Vector2(0.5f, 0.5f);
            boxRT.pivot = new Vector2(0.5f, 0.5f);
            boxRT.sizeDelta = new Vector2(560f, 390f);
            var boxImg = boxGO.AddComponent<Image>();
            UITheme.ApplySlicedSprite(boxImg, spWood, Color.white);

            // Header
            var headGO = new GameObject("Header");
            headGO.transform.SetParent(boxGO.transform, false);
            var hRT = headGO.AddComponent<RectTransform>();
            hRT.anchorMin = new Vector2(0f, 1f); hRT.anchorMax = new Vector2(1f, 1f);
            hRT.pivot = new Vector2(0.5f, 1f);
            hRT.anchoredPosition = new Vector2(0f, -10f);
            hRT.sizeDelta = new Vector2(-24f, 44f);
            var hImg = headGO.AddComponent<Image>();
            UITheme.ApplySlicedSprite(hImg, spInset, new Color(0.16f, 0.14f, 0.16f, 0.9f));

            var hTxtGO = new GameObject("Title");
            hTxtGO.transform.SetParent(headGO.transform, false);
            var htRT = hTxtGO.AddComponent<RectTransform>();
            htRT.anchorMin = Vector2.zero; htRT.anchorMax = Vector2.one;
            htRT.offsetMin = htRT.offsetMax = Vector2.zero;
            var hTxt = hTxtGO.AddComponent<Text>();
            hTxt.font = font; hTxt.fontSize = 18; hTxt.fontStyle = FontStyle.Bold;
            hTxt.alignment = TextAnchor.MiddleCenter;
            hTxt.color = UITheme.HarvestGoldLight;
            hTxt.text = "AUDIO & SETTINGS";
            UITheme.AddTextShadow(hTxtGO);

            // Audio Sliders
            CreateSliderRow(boxGO.transform, "Master Volume", -78f, font, spInset,
                out masterSlider, out masterValueText, null, false, out _);
            masterSlider.onValueChanged.AddListener(v =>
            {
                if (isSyncingUI) return;
                AudioManager.EnsureInstance().SetMasterVolume(v);
                SyncUI();
            });

            CreateSliderRow(boxGO.transform, "BGM Volume", -124f, font, spInset,
                out bgmSlider, out bgmValueText, spPill, true, out bgmMuteToggle);
            bgmSlider.onValueChanged.AddListener(v =>
            {
                if (isSyncingUI) return;
                AudioManager.EnsureInstance().SetBgmVolume(v);
                SyncUI();
            });
            bgmMuteToggle.onValueChanged.AddListener(m =>
            {
                if (isSyncingUI) return;
                AudioManager.EnsureInstance().SetBgmMuted(m);
                AudioManager.Play(SFXType.UIClick, 0.8f);
                SyncUI();
            });

            CreateSliderRow(boxGO.transform, "SFX Volume", -170f, font, spInset,
                out sfxSlider, out sfxValueText, spPill, true, out sfxMuteToggle);
            sfxSlider.onValueChanged.AddListener(v =>
            {
                if (isSyncingUI) return;
                AudioManager.EnsureInstance().SetSfxVolume(v);
                SyncUI();
            });
            sfxMuteToggle.onValueChanged.AddListener(m =>
            {
                if (isSyncingUI) return;
                AudioManager.EnsureInstance().SetSfxMuted(m);
                if (!m) AudioManager.Play(SFXType.UIClick, 0.8f);
                SyncUI();
            });

            // Fullscreen Toggle Row
            CreateToggleRow(boxGO.transform, "Fullscreen Mode", -222f, font, spPill, out fullscreenToggle);
            fullscreenToggle.onValueChanged.AddListener(fs =>
            {
                if (isSyncingUI) return;
                AudioManager.Play(SFXType.UIClick, 0.8f);
                Screen.fullScreen = fs;
            });

            // Bottom Buttons: Resume + Main Menu
            var resumeBtn = CreateModalButton(boxGO.transform, "Resume", new Vector2(-105f, 26f),
                new Vector2(180f, 44f), spBtn, UITheme.HarvestGoldLight, new Color(0.11f, 0.07f, 0.05f, 1f), font);
            resumeBtn.onClick.AddListener(Close);

            var menuBtn = CreateModalButton(boxGO.transform, "Main Menu", new Vector2(105f, 26f),
                new Vector2(180f, 44f), spBtn, new Color(0.55f, 0.25f, 0.20f, 1f), UITheme.ParchmentCream, font);
            menuBtn.onClick.AddListener(() =>
            {
                AudioManager.Play(SFXType.UIClick);
                if (TimeManager.Instance != null) TimeManager.Instance.SetTimePaused(false);
                SceneManager.LoadScene("MainMenu");
            });

            settingsModalRoot.SetActive(false);
        }

        private void CreateSliderRow(
            Transform parent,
            string label,
            float yPos,
            Font font,
            Sprite trackSprite,
            out Slider slider,
            out Text valueText,
            Sprite toggleSprite,
            bool includeMute,
            out Toggle muteToggle)
        {
            var lblGO = new GameObject(label + "Label");
            lblGO.transform.SetParent(parent, false);
            var lRT = lblGO.AddComponent<RectTransform>();
            lRT.anchorMin = new Vector2(0f, 1f); lRT.anchorMax = new Vector2(0f, 1f);
            lRT.pivot = new Vector2(0f, 1f);
            lRT.anchoredPosition = new Vector2(34f, yPos);
            lRT.sizeDelta = new Vector2(130f, 26f);
            var lbl = lblGO.AddComponent<Text>();
            lbl.font = font; lbl.fontSize = 14; lbl.fontStyle = FontStyle.Bold;
            lbl.alignment = TextAnchor.MiddleLeft;
            lbl.color = UITheme.ParchmentCream;
            lbl.text = label;
            UITheme.AddTextShadow(lblGO);

            // Slider
            var sGO = new GameObject(label + "Slider");
            sGO.transform.SetParent(parent, false);
            var sRT = sGO.AddComponent<RectTransform>();
            sRT.anchorMin = new Vector2(0f, 1f); sRT.anchorMax = new Vector2(0f, 1f);
            sRT.pivot = new Vector2(0f, 1f);
            sRT.anchoredPosition = new Vector2(174f, yPos - 4f);
            sRT.sizeDelta = new Vector2(215f, 18f);

            var bgImg = sGO.AddComponent<Image>();
            UITheme.ApplySlicedSprite(bgImg, trackSprite, new Color(0.14f, 0.12f, 0.14f, 1f));

            var fillArea = new GameObject("FillArea");
            fillArea.transform.SetParent(sGO.transform, false);
            var faRT = fillArea.AddComponent<RectTransform>();
            faRT.anchorMin = Vector2.zero; faRT.anchorMax = Vector2.one;
            faRT.offsetMin = new Vector2(4f, 3f); faRT.offsetMax = new Vector2(-4f, -3f);

            var fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            var fRT = fill.AddComponent<RectTransform>();
            fRT.anchorMin = Vector2.zero; fRT.anchorMax = Vector2.one;
            fRT.offsetMin = fRT.offsetMax = Vector2.zero;
            var fImg = fill.AddComponent<Image>();
            fImg.color = UITheme.HarvestGold;

            var handleArea = new GameObject("HandleArea");
            handleArea.transform.SetParent(sGO.transform, false);
            var haRT = handleArea.AddComponent<RectTransform>();
            haRT.anchorMin = Vector2.zero; haRT.anchorMax = Vector2.one;
            haRT.offsetMin = new Vector2(8f, 0f); haRT.offsetMax = new Vector2(-8f, 0f);

            var handle = new GameObject("Handle");
            handle.transform.SetParent(handleArea.transform, false);
            var hRT = handle.AddComponent<RectTransform>();
            hRT.sizeDelta = new Vector2(18f, 22f);
            var hImg = handle.AddComponent<Image>();
            hImg.color = UITheme.ParchmentCream;

            slider = sGO.AddComponent<Slider>();
            slider.fillRect = fRT;
            slider.handleRect = hRT;
            slider.minValue = 0f;
            slider.maxValue = 1f;

            // Value text
            var vGO = new GameObject(label + "Value");
            vGO.transform.SetParent(parent, false);
            var vRT = vGO.AddComponent<RectTransform>();
            vRT.anchorMin = new Vector2(0f, 1f); vRT.anchorMax = new Vector2(0f, 1f);
            vRT.pivot = new Vector2(0f, 1f);
            vRT.anchoredPosition = new Vector2(400f, yPos);
            vRT.sizeDelta = new Vector2(60f, 26f);
            valueText = vGO.AddComponent<Text>();
            valueText.font = font; valueText.fontSize = 13; valueText.fontStyle = FontStyle.Bold;
            valueText.alignment = TextAnchor.MiddleLeft;
            valueText.color = UITheme.HarvestGoldLight;
            UITheme.AddTextShadow(vGO);

            muteToggle = null;
            if (includeMute)
            {
                var mGO = new GameObject(label + "Mute");
                mGO.transform.SetParent(parent, false);
                var mRT = mGO.AddComponent<RectTransform>();
                mRT.anchorMin = new Vector2(0f, 1f); mRT.anchorMax = new Vector2(0f, 1f);
                mRT.pivot = new Vector2(0f, 1f);
                mRT.anchoredPosition = new Vector2(465f, yPos - 1f);
                mRT.sizeDelta = new Vector2(24f, 24f);
                var mBg = mGO.AddComponent<Image>();
                UITheme.ApplySlicedSprite(mBg, toggleSprite, new Color(0.22f, 0.18f, 0.16f, 1f));

                var chk = new GameObject("Check");
                chk.transform.SetParent(mGO.transform, false);
                var cRT = chk.AddComponent<RectTransform>();
                cRT.anchorMin = Vector2.zero; cRT.anchorMax = Vector2.one;
                cRT.offsetMin = new Vector2(5f, 5f); cRT.offsetMax = new Vector2(-5f, -5f);
                var cImg = chk.AddComponent<Image>();
                cImg.color = UITheme.DangerSoft;

                muteToggle = mGO.AddComponent<Toggle>();
                muteToggle.targetGraphic = mBg;
                muteToggle.graphic = cImg;

                var mtGO = new GameObject("MuteLbl");
                mtGO.transform.SetParent(parent, false);
                var mtRT = mtGO.AddComponent<RectTransform>();
                mtRT.anchorMin = new Vector2(0f, 1f); mtRT.anchorMax = new Vector2(0f, 1f);
                mtRT.pivot = new Vector2(0f, 1f);
                mtRT.anchoredPosition = new Vector2(495f, yPos);
                mtRT.sizeDelta = new Vector2(45f, 26f);
                var mt = mtGO.AddComponent<Text>();
                mt.font = font; mt.fontSize = 11; mt.fontStyle = FontStyle.Bold;
                mt.alignment = TextAnchor.MiddleLeft;
                mt.color = UITheme.ParchmentBeige;
                mt.text = "Mute";
            }
        }

        private void CreateToggleRow(Transform parent, string label, float yPos, Font font, Sprite toggleSprite, out Toggle toggle)
        {
            var lblGO = new GameObject(label + "Label");
            lblGO.transform.SetParent(parent, false);
            var lRT = lblGO.AddComponent<RectTransform>();
            lRT.anchorMin = new Vector2(0f, 1f); lRT.anchorMax = new Vector2(0f, 1f);
            lRT.pivot = new Vector2(0f, 1f);
            lRT.anchoredPosition = new Vector2(34f, yPos);
            lRT.sizeDelta = new Vector2(130f, 26f);
            var lbl = lblGO.AddComponent<Text>();
            lbl.font = font; lbl.fontSize = 14; lbl.fontStyle = FontStyle.Bold;
            lbl.alignment = TextAnchor.MiddleLeft;
            lbl.color = UITheme.ParchmentCream;
            lbl.text = label;
            UITheme.AddTextShadow(lblGO);

            var tGO = new GameObject(label + "Toggle");
            tGO.transform.SetParent(parent, false);
            var tRT = tGO.AddComponent<RectTransform>();
            tRT.anchorMin = new Vector2(0f, 1f); tRT.anchorMax = new Vector2(0f, 1f);
            tRT.pivot = new Vector2(0f, 1f);
            tRT.anchoredPosition = new Vector2(174f, yPos - 1f);
            tRT.sizeDelta = new Vector2(24f, 24f);
            var tBg = tGO.AddComponent<Image>();
            UITheme.ApplySlicedSprite(tBg, toggleSprite, new Color(0.22f, 0.18f, 0.16f, 1f));

            var chk = new GameObject("Check");
            chk.transform.SetParent(tGO.transform, false);
            var cRT = chk.AddComponent<RectTransform>();
            cRT.anchorMin = Vector2.zero; cRT.anchorMax = Vector2.one;
            cRT.offsetMin = new Vector2(5f, 5f); cRT.offsetMax = new Vector2(-5f, -5f);
            var cImg = chk.AddComponent<Image>();
            cImg.color = UITheme.HarvestGold;

            toggle = tGO.AddComponent<Toggle>();
            toggle.targetGraphic = tBg;
            toggle.graphic = cImg;
        }

        private Button CreateModalButton(Transform parent, string label, Vector2 anchoredPos, Vector2 size, Sprite bgSprite, Color bgColor, Color txtColor, Font font)
        {
            var go = new GameObject(label + "Button");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f); rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            UITheme.ApplySlicedSprite(img, bgSprite, bgColor);
            var btn = go.AddComponent<Button>();

            var txtGO = new GameObject("Text");
            txtGO.transform.SetParent(go.transform, false);
            var tRT = txtGO.AddComponent<RectTransform>();
            tRT.anchorMin = Vector2.zero; tRT.anchorMax = Vector2.one;
            tRT.offsetMin = tRT.offsetMax = Vector2.zero;
            var txt = txtGO.AddComponent<Text>();
            txt.font = font; txt.fontSize = 15; txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = txtColor;
            txt.text = label;
            return btn;
        }
    }
}
