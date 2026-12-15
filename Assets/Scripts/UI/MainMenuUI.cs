using UnityEngine;
using UnityEngine.UI;

namespace MedievalSimulator.UI
{
    /// <summary>
    /// Controls the Main Menu and Settings panel (volume, graphics quality, fullscreen).
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private GameObject settingsPanel;

        [Header("Settings Controls")]
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private Dropdown qualityDropdown;
        [SerializeField] private Toggle fullscreenToggle;

        private const string VolumePrefKey = "MasterVolume";
        private const string QualityPrefKey = "GraphicsQuality";
        private const string FullscreenPrefKey = "Fullscreen";

        private void Start()
        {
            ShowMainPanel();
            LoadSettings();
        }

        public void OnStartGameClicked()
        {
            SceneFlowManager.LoadMainGame();
        }

        public void OnSettingsClicked()
        {
            if (mainPanel != null) mainPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(true);
        }

        public void OnBackFromSettingsClicked()
        {
            ShowMainPanel();
        }

        public void OnQuitClicked()
        {
            SceneFlowManager.QuitGame();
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

        private void ShowMainPanel()
        {
            if (mainPanel != null) mainPanel.SetActive(true);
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
