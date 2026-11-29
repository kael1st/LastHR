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
        [SerializeField] private Toggle fullscreenToggle;
        [SerializeField] private Button settingsCloseButton;

        private Button[] menuButtons;
        private MenuButtonHoverEffect[] hoverEffects;
        private int selectedIndex = -1;
        private Vector3 lastMousePos;
        private bool isStartingGame = false;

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
        }

        public void OnStartGameClicked()
        {
            if (isStartingGame) return;
            isStartingGame = true;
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
