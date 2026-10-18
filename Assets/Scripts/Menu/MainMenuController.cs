using UnityEngine;
using UnityEngine.UI;

namespace FarmingSystem
{
    /// <summary>
    /// Master controller for the Main Menu screen.
    /// Handles menu options: Start Game, Settings, and Quit Game.
    /// (Continue option is omitted as per project requirements because no persistent save system exists).
    /// Provides audio, display, and controls configuration in Settings.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Menu Panels")]
        [SerializeField] private GameObject menuRootPanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private OpeningCutsceneController cutsceneController;

        [Header("Menu Buttons")]
        [SerializeField] private Button startButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;

        [Header("Settings UI Controls")]
        [SerializeField] private Slider masterVolumeSlider;
        [SerializeField] private Text masterVolumeText;
        [SerializeField] private Toggle fullscreenToggle;
        [SerializeField] private Button settingsCloseButton;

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

            if (masterVolumeSlider != null)
            {
                masterVolumeSlider.onValueChanged.AddListener(OnVolumeChanged);
                masterVolumeSlider.value = AudioListener.volume;
            }

            if (fullscreenToggle != null)
            {
                fullscreenToggle.onValueChanged.AddListener(OnFullscreenToggled);
                fullscreenToggle.isOn = Screen.fullScreen;
            }

            if (settingsPanel != null)
                settingsPanel.SetActive(false);
        }

        private void Start()
        {
            // Ensure cursor is visible and unlocked on menu
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;

            if (menuRootPanel != null)
                menuRootPanel.SetActive(true);
        }

        public void OnStartGameClicked()
        {
            if (menuRootPanel != null)
                menuRootPanel.SetActive(false);

            if (cutsceneController != null)
            {
                cutsceneController.PlayCutscene();
            }
            else
            {
                // Fallback direct load if cutscene not assigned
                UnityEngine.SceneManagement.SceneManager.LoadScene("SampleScene");
            }
        }

        public void OpenSettings()
        {
            if (settingsPanel != null)
                settingsPanel.SetActive(true);
        }

        public void CloseSettings()
        {
            if (settingsPanel != null)
                settingsPanel.SetActive(false);
        }

        public void OnVolumeChanged(float val)
        {
            AudioListener.volume = Mathf.Clamp01(val);
            if (masterVolumeText != null)
            {
                masterVolumeText.text = $"{Mathf.RoundToInt(val * 100f)}%";
            }
        }

        public void OnFullscreenToggled(bool isFullscreen)
        {
            Screen.fullScreen = isFullscreen;
        }

        public void OnQuitClicked()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
