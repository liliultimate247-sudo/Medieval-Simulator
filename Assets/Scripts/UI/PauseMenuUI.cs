using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MedievalSimulator.UI
{
    /// <summary>
    /// Controls the Pause Menu scene (Resume, Settings, Back to Start Game).
    /// </summary>
    public class PauseMenuUI : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject settingsPanel;

        [Header("Settings Controls")]
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private Dropdown qualityDropdown;
        [SerializeField] private Toggle fullscreenToggle;

        private const string VolumePrefKey = "MasterVolume";
        private const string QualityPrefKey = "GraphicsQuality";
        private const string FullscreenPrefKey = "Fullscreen";

        private void Awake()
        {
            // When loaded additively over MainGame, disable duplicate camera/audio listener/event system if any
            if (SceneManager.sceneCount > 1)
            {
                Scene ownScene = gameObject.scene;
                foreach (GameObject root in ownScene.GetRootGameObjects())
                {
                    Camera cam = root.GetComponent<Camera>();
                    if (cam != null) cam.enabled = false;

                    AudioListener listener = root.GetComponent<AudioListener>();
                    if (listener != null) listener.enabled = false;

                    EventSystem es = root.GetComponent<EventSystem>();
                    if (es != null && EventSystem.current != null && EventSystem.current != es)
                    {
                        es.enabled = false;
                    }
                }
            }
        }

        private void Start()
        {
            ShowPausePanel();
            LoadSettings();
        }

        public void OnResumeClicked()
        {
            SceneFlowManager.ClosePauseMenu();
        }

        public void OnSettingsClicked()
        {
            if (pausePanel != null) pausePanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(true);
        }

        public void OnBackFromSettingsClicked()
        {
            ShowPausePanel();
        }

        public void OnBackToStartGameClicked()
        {
            SceneFlowManager.LoadMainMenu();
        }

        public void OnVolumeChanged(float value)
        {
            AudioListener.volume = value;
            PlayerPrefs.SetFloat(VolumePrefKey, value);
            PlayerPrefs.Save();
        }

        public void OnQualityChanged(int index)
        {
            QualitySettings.SetQualityLevel(index, true);
            PlayerPrefs.SetInt(QualityPrefKey, index);
            PlayerPrefs.Save();
        }

        public void OnFullscreenChanged(bool isFullscreen)
        {
            Screen.fullScreen = isFullscreen;
            PlayerPrefs.SetInt(FullscreenPrefKey, isFullscreen ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void ShowPausePanel()
        {
            if (pausePanel != null) pausePanel.SetActive(true);
            if (settingsPanel != null) settingsPanel.SetActive(false);
        }

        private void LoadSettings()
        {
            float savedVolume = PlayerPrefs.GetFloat(VolumePrefKey, 1f);
            AudioListener.volume = savedVolume;
            if (volumeSlider != null)
            {
                volumeSlider.SetValueWithoutNotify(savedVolume);
                volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
            }

            int savedQuality = PlayerPrefs.GetInt(QualityPrefKey, QualitySettings.GetQualityLevel());
            QualitySettings.SetQualityLevel(savedQuality, true);
            if (qualityDropdown != null)
            {
                qualityDropdown.ClearOptions();
                qualityDropdown.AddOptions(new System.Collections.Generic.List<string>(QualitySettings.names));
                qualityDropdown.SetValueWithoutNotify(savedQuality);
                qualityDropdown.onValueChanged.AddListener(OnQualityChanged);
            }

            bool savedFullscreen = PlayerPrefs.GetInt(FullscreenPrefKey, Screen.fullScreen ? 1 : 0) == 1;
            Screen.fullScreen = savedFullscreen;
            if (fullscreenToggle != null)
            {
                fullscreenToggle.SetIsOnWithoutNotify(savedFullscreen);
                fullscreenToggle.onValueChanged.AddListener(OnFullscreenChanged);
            }
        }
    }
}
