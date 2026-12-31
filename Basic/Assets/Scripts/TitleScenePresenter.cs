using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MiningClicker
{
    public class TitleScenePresenter : MonoBehaviour
    {
        [Header("Scene Names")]
        [SerializeField] private string gameSceneName = "GameScene";

        [Header("Core References")]
        [SerializeField] private GameSettings settings;

        [Header("Title UI")]
        [SerializeField] private Button startButton;
        [SerializeField] private Button openSettingsButton;

        [Header("Settings UI")]
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private TMP_Text volumeValueText;
        [SerializeField] private Toggle hitFlashToggle;
        [SerializeField] private Button closeSettingsButton;

        private void Awake()
        {
            if (settings == null)
            {
                settings = FindFirstObjectByType<GameSettings>();
            }

            if (startButton != null)
            {
                startButton.onClick.AddListener(StartGame);
            }

            if (openSettingsButton != null)
            {
                openSettingsButton.onClick.AddListener(() => SetSettingsOpen(true));
            }

            if (closeSettingsButton != null)
            {
                closeSettingsButton.onClick.AddListener(() => SetSettingsOpen(false));
            }

            if (volumeSlider != null)
            {
                volumeSlider.onValueChanged.AddListener(HandleVolumeChanged);
            }

            if (hitFlashToggle != null)
            {
                hitFlashToggle.onValueChanged.AddListener(HandleHitFlashChanged);
            }
        }

        private void OnEnable()
        {
            if (settings != null)
            {
                settings.OnSettingsChanged += RefreshSettingsUI;
            }

            SetSettingsOpen(false);
            RefreshSettingsUI();
        }

        private void OnDisable()
        {
            if (settings != null)
            {
                settings.OnSettingsChanged -= RefreshSettingsUI;
            }
        }

        public void StartGame()
        {
            SceneManager.LoadScene(gameSceneName);
        }

        private void SetSettingsOpen(bool isOpen)
        {
            if (settingsPanel != null)
            {
                settingsPanel.SetActive(isOpen);
            }
        }

        private void HandleVolumeChanged(float value)
        {
            if (settings != null)
            {
                settings.SetMasterVolume(value);
            }
        }

        private void HandleHitFlashChanged(bool enabled)
        {
            if (settings != null)
            {
                settings.SetHitFlash(enabled);
            }
        }

        private void RefreshSettingsUI()
        {
            if (settings == null)
            {
                return;
            }

            if (volumeSlider != null)
            {
                volumeSlider.SetValueWithoutNotify(settings.MasterVolume);
            }

            if (volumeValueText != null)
            {
                volumeValueText.text = $"{Mathf.RoundToInt(settings.MasterVolume * 100f)}%";
            }

            if (hitFlashToggle != null)
            {
                hitFlashToggle.SetIsOnWithoutNotify(settings.EnableHitFlash);
            }
        }
    }
}
