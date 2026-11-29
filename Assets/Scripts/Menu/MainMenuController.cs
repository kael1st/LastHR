using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FarmingSystem
{
    /// <summary>
    /// Master controller for the Main Menu screen.
    /// Handles menu options: Start Game, Settings, and Quit Game,
    /// plus mouse-cursor hover & keyboard arrow navigation.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Menu Panels")]
        [SerializeField] private GameObject menuRootPanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private OpeningCutsceneController cutsceneController;
        [SerializeField] private Image transitionFlashOverlay;

        [Header("Menu Buttons")]
        [SerializeField] private Button startButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;

        [Header("Settings UI Controls")]
        [SerializeField] private Slider masterVolumeSlider;
        [SerializeField] private Text masterVolumeText;
        [SerializeField] private Slider bgmVolumeSlider;
        [SerializeField] private Text bgmVolumeText;
        [SerializeField] private Toggle bgmMuteToggle;
        [SerializeField] private Slider sfxVolumeSlider;
        [SerializeField] private Text sfxVolumeText;
        [SerializeField] private Toggle sfxMuteToggle;
        [SerializeField] private Toggle fullscreenToggle;
        [SerializeField] private Button settingsCloseButton;

        private Button[] menuButtons;
        private MenuButtonHoverEffect[] hoverEffects;
        private int selectedIndex = -1;
        private Vector3 lastMousePos;
        private bool isStartingGame = false;
        private bool isSyncingAudioUI = false;

        private void Awake()
        {
            if (startButton != null)
                startButton.onClick.AddListener(OnStartGameClicked);

            if (settingsButton != null)
                settingsButton.onClick.AddListener(OpenSettings);

            if (quitButton != null)
                quitButton.onClick.AddListener(OnQuitClicked);

            if (settingsCloseButton != null)
                settingsCloseButton.onClick.AddListener(CloseSettings);

            var audioMgr = AudioManager.EnsureInstance();

            if (bgmVolumeSlider == null || sfxVolumeSlider == null)
            {
                EnsureAudioSettingsControls();
            }

            if (masterVolumeSlider != null)
            {
                masterVolumeSlider.onValueChanged.AddListener(OnVolumeChanged);
            }

            if (bgmVolumeSlider != null)
            {
                bgmVolumeSlider.onValueChanged.AddListener(OnBgmVolumeChanged);
            }

            if (bgmMuteToggle != null)
            {
                bgmMuteToggle.onValueChanged.AddListener(OnBgmMuteToggled);
            }

            if (sfxVolumeSlider != null)
            {
                sfxVolumeSlider.onValueChanged.AddListener(OnSfxVolumeChanged);
            }

            if (sfxMuteToggle != null)
            {
                sfxMuteToggle.onValueChanged.AddListener(OnSfxMuteToggled);
            }

            SyncAudioUI();

            if (fullscreenToggle != null)
            {
                fullscreenToggle.onValueChanged.AddListener(OnFullscreenToggled);
                fullscreenToggle.isOn = Screen.fullScreen;
            }

            if (settingsPanel != null)
                settingsPanel.SetActive(false);

            menuButtons = new[] { startButton, settingsButton, quitButton };
            hoverEffects = new MenuButtonHoverEffect[menuButtons.Length];
            for (int i = 0; i < menuButtons.Length; i++)
            {
                if (menuButtons[i] == null) continue;
                var fx = menuButtons[i].GetComponent<MenuButtonHoverEffect>();
                hoverEffects[i] = fx;
                if (fx != null)
                {
                    int idx = i;
                    fx.OnHovered += _ =>
                    {
                        // Mouse hover takes over from keyboard selection
                        ClearKeyboardSelection();
                        selectedIndex = idx;
                    };
                }
            }
        }

        private void Start()
        {
            // Ensure cursor is visible and unlocked on menu
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            lastMousePos = Input.mousePosition;

            if (menuRootPanel != null)
                menuRootPanel.SetActive(true);
        }

        private void Update()
        {
            if (settingsPanel != null && settingsPanel.activeSelf)
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                    CloseSettings();
                return;
            }

            if (menuRootPanel == null || !menuRootPanel.activeSelf || isStartingGame) return;

            // If mouse moved, clear keyboard-only highlight so hover follows cursor cleanly
            if ((Input.mousePosition - lastMousePos).sqrMagnitude > 4f)
            {
                lastMousePos = Input.mousePosition;
                ClearKeyboardSelection();
            }

            bool up = Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W);
            bool down = Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S);

            if (up || down)
            {
                int count = menuButtons.Length;
                if (selectedIndex < 0)
                    selectedIndex = down ? 0 : count - 1;
                else
                    selectedIndex = (selectedIndex + (down ? 1 : count - 1)) % count;

                ApplyKeyboardSelection(selectedIndex);
            }

            if ((Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)) && selectedIndex >= 0 && selectedIndex < menuButtons.Length)
            {
                if (menuButtons[selectedIndex] != null)
                    menuButtons[selectedIndex].onClick.Invoke();
            }
        }

        private void ClearKeyboardSelection()
        {
            if (hoverEffects == null) return;
            for (int i = 0; i < hoverEffects.Length; i++)
            {
                if (hoverEffects[i] != null)
                    hoverEffects[i].SetKeyboardSelected(false);
            }
        }

        private void ApplyKeyboardSelection(int idx)
        {
            for (int i = 0; i < hoverEffects.Length; i++)
            {
                if (hoverEffects[i] != null)
                    hoverEffects[i].SetKeyboardSelected(i == idx);
            }
            if (EventSystem.current != null && menuButtons[idx] != null)
                EventSystem.current.SetSelectedGameObject(menuButtons[idx].gameObject);
            AudioManager.Play(SFXType.UIHover, 0.75f, 0.04f);
        }

        public void OnStartGameClicked()
        {
            if (isStartingGame) return;
            isStartingGame = true;
            AudioManager.Play(SFXType.UIClick);
            StartCoroutine(StartGameTransitionRoutine());
        }

        private IEnumerator StartGameTransitionRoutine()
        {
            if (transitionFlashOverlay != null)
            {
                transitionFlashOverlay.gameObject.SetActive(true);
                transitionFlashOverlay.raycastTarget = true;

                // Phase 1: Warm golden-white flash swells in
                float inDur = 0.28f;
                float t = 0f;
                while (t < inDur)
                {
                    t += Time.unscaledDeltaTime;
                    float p = Mathf.Clamp01(t / inDur);
                    float ease = p * p;
                    transitionFlashOverlay.color = new Color(1f, 0.94f, 0.78f, Mathf.Lerp(0f, 0.94f, ease));
                    yield return null;
                }
                transitionFlashOverlay.color = new Color(1f, 0.94f, 0.78f, 0.94f);
            }

            // Swap to cutscene at peak of flash
            if (menuRootPanel != null)
                menuRootPanel.SetActive(false);

            if (cutsceneController != null)
            {
                cutsceneController.PlayCutscene();
            }
            else
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene("SampleScene");
                yield break;
            }

            if (transitionFlashOverlay != null)
            {
                // Phase 2: Dissolve flash into the animated opening comic panel
                float outDur = 0.45f;
                float t = 0f;
                while (t < outDur)
                {
                    t += Time.unscaledDeltaTime;
                    float p = Mathf.Clamp01(t / outDur);
                    float ease = 1f - Mathf.Pow(1f - p, 3f);
                    transitionFlashOverlay.color = new Color(1f, 0.94f, 0.78f, Mathf.Lerp(0.94f, 0f, ease));
                    yield return null;
                }
                transitionFlashOverlay.color = new Color(1f, 0.94f, 0.78f, 0f);
                transitionFlashOverlay.raycastTarget = false;
                transitionFlashOverlay.gameObject.SetActive(false);
            }
        }

        public void OpenSettings()
        {
            AudioManager.Play(SFXType.UIOpen);
            SyncAudioUI();
            if (settingsPanel != null)
                settingsPanel.SetActive(true);
        }

        public void CloseSettings()
        {
            AudioManager.Play(SFXType.UIClose);
            if (settingsPanel != null)
                settingsPanel.SetActive(false);
        }

        public void OnVolumeChanged(float val)
        {
            if (isSyncingAudioUI) return;
            AudioManager.EnsureInstance().SetMasterVolume(val);
            if (masterVolumeText != null)
                masterVolumeText.text = $"{Mathf.RoundToInt(val * 100f)}%";
        }

        public void OnBgmVolumeChanged(float val)
        {
            if (isSyncingAudioUI) return;
            AudioManager.EnsureInstance().SetBgmVolume(val);
            SyncAudioUI();
        }

        public void OnSfxVolumeChanged(float val)
        {
            if (isSyncingAudioUI) return;
            AudioManager.EnsureInstance().SetSfxVolume(val);
            SyncAudioUI();
        }

        public void OnBgmMuteToggled(bool muted)
        {
            if (isSyncingAudioUI) return;
            AudioManager.EnsureInstance().SetBgmMuted(muted);
            AudioManager.Play(SFXType.UIClick, 0.8f);
            SyncAudioUI();
        }

        public void OnSfxMuteToggled(bool muted)
        {
            if (isSyncingAudioUI) return;
            AudioManager.EnsureInstance().SetSfxMuted(muted);
            if (!muted) AudioManager.Play(SFXType.UIClick, 0.8f);
            SyncAudioUI();
        }

        private void SyncAudioUI()
        {
            var audioMgr = AudioManager.EnsureInstance();
            isSyncingAudioUI = true;

            if (masterVolumeSlider != null) masterVolumeSlider.value = audioMgr.MasterVolume;
            if (masterVolumeText != null) masterVolumeText.text = $"{Mathf.RoundToInt(audioMgr.MasterVolume * 100f)}%";

            if (bgmVolumeSlider != null) bgmVolumeSlider.value = audioMgr.BgmVolume;
            if (bgmVolumeText != null)
                bgmVolumeText.text = audioMgr.IsBgmMuted ? "MUTED" : $"{Mathf.RoundToInt(audioMgr.BgmVolume * 100f)}%";
            if (bgmMuteToggle != null) bgmMuteToggle.isOn = audioMgr.IsBgmMuted;

            if (sfxVolumeSlider != null) sfxVolumeSlider.value = audioMgr.SfxVolume;
            if (sfxVolumeText != null)
                sfxVolumeText.text = audioMgr.IsSfxMuted ? "MUTED" : $"{Mathf.RoundToInt(audioMgr.SfxVolume * 100f)}%";
            if (sfxMuteToggle != null) sfxMuteToggle.isOn = audioMgr.IsSfxMuted;

            isSyncingAudioUI = false;
        }

        private void EnsureAudioSettingsControls()
        {
            if (settingsPanel == null || masterVolumeSlider == null) return;
            Transform settingsBox = settingsPanel.transform.Find("SettingsBox");
            if (settingsBox == null) return;

            var boxRT = settingsBox.GetComponent<RectTransform>();
            if (boxRT != null && boxRT.sizeDelta.y < 600f)
                boxRT.sizeDelta = new Vector2(boxRT.sizeDelta.x, 620f);

            // Shift Fullscreen row and ControlsCard down to make room for BGM & SFX rows
            Transform ctrlCard = settingsBox.Find("ControlsCard");
            if (ctrlCard != null)
            {
                var ccRT = ctrlCard.GetComponent<RectTransform>();
                if (ccRT != null) ccRT.anchoredPosition = new Vector2(0f, -88f);
            }

            if (fullscreenToggle != null)
            {
                var fsRT = fullscreenToggle.GetComponent<RectTransform>();
                if (fsRT != null) fsRT.anchoredPosition = new Vector2(fsRT.anchoredPosition.x, -206f);
            }

            foreach (var txt in settingsBox.GetComponentsInChildren<Text>(true))
            {
                if (txt.transform.parent == settingsBox && txt.text == "Fullscreen Mode")
                {
                    var rt = txt.GetComponent<RectTransform>();
                    if (rt != null) rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, -208f);
                    break;
                }
            }

            Font font = masterVolumeText != null ? masterVolumeText.font : UITheme.GetDefaultFont();

            if (bgmVolumeSlider == null)
            {
                CreateAudioRow(settingsBox, "BGM Volume", -126f, font,
                    out bgmVolumeSlider, out bgmVolumeText, out bgmMuteToggle);
            }

            if (sfxVolumeSlider == null)
            {
                CreateAudioRow(settingsBox, "SFX Volume", -166f, font,
                    out sfxVolumeSlider, out sfxVolumeText, out sfxMuteToggle);
            }
        }

        private void CreateAudioRow(
            Transform parent,
            string labelTitle,
            float yPos,
            Font font,
            out Slider slider,
            out Text valueText,
            out Toggle muteToggle)
        {
            // Label
            var lblGO = new GameObject(labelTitle + "Label");
            lblGO.transform.SetParent(parent, false);
            var lRT = lblGO.AddComponent<RectTransform>();
            lRT.anchorMin = new Vector2(0f, 1f); lRT.anchorMax = new Vector2(0f, 1f);
            lRT.pivot = new Vector2(0f, 1f);
            lRT.anchoredPosition = new Vector2(44f, yPos);
            lRT.sizeDelta = new Vector2(165f, 26f);
            var lbl = lblGO.AddComponent<Text>();
            lbl.font = font; lbl.fontSize = 14; lbl.fontStyle = FontStyle.Bold;
            lbl.alignment = TextAnchor.MiddleLeft;
            lbl.color = new Color(0.92f, 0.90f, 0.86f, 1f);
            lbl.text = labelTitle;
            UITheme.AddTextShadow(lblGO);

            // Clone masterVolumeSlider for exact visual match
            var sliderGO = Instantiate(masterVolumeSlider.gameObject, parent);
            sliderGO.name = labelTitle + "Slider";
            var sRT = sliderGO.GetComponent<RectTransform>();
            sRT.anchoredPosition = new Vector2(220f, yPos);
            slider = sliderGO.GetComponent<Slider>();
            slider.onValueChanged.RemoveAllListeners();

            // Value % Text
            var valGO = new GameObject(labelTitle + "Value");
            valGO.transform.SetParent(parent, false);
            var vRT = valGO.AddComponent<RectTransform>();
            vRT.anchorMin = new Vector2(0f, 1f); vRT.anchorMax = new Vector2(0f, 1f);
            vRT.pivot = new Vector2(0f, 1f);
            vRT.anchoredPosition = new Vector2(482f, yPos);
            vRT.sizeDelta = new Vector2(64f, 26f);
            valueText = valGO.AddComponent<Text>();
            valueText.font = font; valueText.fontSize = 13; valueText.fontStyle = FontStyle.Bold;
            valueText.alignment = TextAnchor.MiddleLeft;
            valueText.color = new Color(0.95f, 0.78f, 0.36f, 1f);
            UITheme.AddTextShadow(valGO);

            // Mute Toggle (cloned from fullscreenToggle if available)
            muteToggle = null;
            if (fullscreenToggle != null)
            {
                var muteGO = Instantiate(fullscreenToggle.gameObject, parent);
                muteGO.name = labelTitle + "MuteToggle";
                var mRT = muteGO.GetComponent<RectTransform>();
                mRT.anchoredPosition = new Vector2(548f, yPos + 1f);
                mRT.sizeDelta = new Vector2(24f, 24f);
                muteToggle = muteGO.GetComponent<Toggle>();
                muteToggle.onValueChanged.RemoveAllListeners();

                var mLblGO = new GameObject("MuteText");
                mLblGO.transform.SetParent(parent, false);
                var mlRT = mLblGO.AddComponent<RectTransform>();
                mlRT.anchorMin = new Vector2(0f, 1f); mlRT.anchorMax = new Vector2(0f, 1f);
                mlRT.pivot = new Vector2(0f, 1f);
                mlRT.anchoredPosition = new Vector2(578f, yPos);
                mlRT.sizeDelta = new Vector2(52f, 26f);
                var mLbl = mLblGO.AddComponent<Text>();
                mLbl.font = font; mLbl.fontSize = 11; mLbl.fontStyle = FontStyle.Bold;
                mLbl.alignment = TextAnchor.MiddleLeft;
                mLbl.color = new Color(0.80f, 0.76f, 0.70f, 1f);
                mLbl.text = "Mute";
            }
        }

        public void OnFullscreenToggled(bool isFullscreen)
        {
            AudioManager.Play(SFXType.UIClick, 0.8f);
            Screen.fullScreen = isFullscreen;
        }

        public void OnQuitClicked()
        {
            AudioManager.Play(SFXType.UIClick);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
