using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MiningClicker
{
    public class MiningUIPresenter : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private GameFlowController flowController;
        [SerializeField] private PlayerEconomy economy;
        [SerializeField] private GameSettings settings;

        [Header("Panels")]
        [SerializeField] private GameObject titlePanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject hudPanel;
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private GameObject shopPanel;

        [Header("Title Buttons")]
        [SerializeField] private Button startButton;
        [SerializeField] private Button openSettingsButton;

        [Header("Settings Controls")]
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private TMP_Text volumeValueText;
        [SerializeField] private Toggle hitFlashToggle;
        [SerializeField] private Button closeSettingsButton;

        [Header("HUD Texts")]
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private TMP_Text hudRoundOreText;
        [SerializeField] private TMP_Text hudTotalOreText;

        [Header("Result UI")]
        [SerializeField] private TMP_Text resultEarnedText;
        [SerializeField] private TMP_Text resultTotalText;
        [SerializeField] private Button resultToShopButton;
        [SerializeField] private Button resultRetryButton;
        [SerializeField] private Button resultTitleButton;

        [Header("Shop UI")]
        [SerializeField] private TMP_Text shopTotalOreText;
        [SerializeField] private TMP_Text durationInfoText;
        [SerializeField] private TMP_Text damageInfoText;
        [SerializeField] private TMP_Text radiusInfoText;
        [SerializeField] private Button buyDurationButton;
        [SerializeField] private Button buyDamageButton;
        [SerializeField] private Button buyRadiusButton;
        [SerializeField] private Button shopStartRoundButton;
        [SerializeField] private Button shopTitleButton;

        private void Awake()
        {
            if (startButton != null)
                startButton.onClick.AddListener(() => flowController.StartRound());
            if (openSettingsButton != null)
                openSettingsButton.onClick.AddListener(() => SetSettingsOpen(true));
            if (closeSettingsButton != null)
                closeSettingsButton.onClick.AddListener(() => SetSettingsOpen(false));

            if (volumeSlider != null)
                volumeSlider.onValueChanged.AddListener(HandleVolumeChanged);
            if (hitFlashToggle != null)
                hitFlashToggle.onValueChanged.AddListener(HandleHitFlashChanged);

            if (resultToShopButton != null)
                resultToShopButton.onClick.AddListener(() => flowController.OpenShop());
            if (resultRetryButton != null)
                resultRetryButton.onClick.AddListener(() => flowController.StartRound());
            if (resultTitleButton != null)
                resultTitleButton.onClick.AddListener(() => flowController.ReturnToTitle());

            if (buyDurationButton != null)
                buyDurationButton.onClick.AddListener(() => economy.TryUpgradeDuration());
            if (buyDamageButton != null)
                buyDamageButton.onClick.AddListener(() => economy.TryUpgradeDamage());
            if (buyRadiusButton != null)
                buyRadiusButton.onClick.AddListener(() => economy.TryUpgradeRadius());
            if (shopStartRoundButton != null)
                shopStartRoundButton.onClick.AddListener(() => flowController.StartRound());
            if (shopTitleButton != null)
                shopTitleButton.onClick.AddListener(() => flowController.ReturnToTitle());
        }

        private void OnEnable()
        {
            if (flowController != null)
                flowController.OnPhaseChanged += RefreshPanels;
            if (economy != null)
                economy.OnEconomyChanged += RefreshNumbers;
            if (settings != null)
                settings.OnSettingsChanged += RefreshSettingsControls;

            RefreshSettingsControls();
            RefreshPanels(flowController != null ? flowController.CurrentPhase : GamePhase.Title);
            RefreshNumbers();
        }

        private void OnDisable()
        {
            if (flowController != null)
                flowController.OnPhaseChanged -= RefreshPanels;
            if (economy != null)
                economy.OnEconomyChanged -= RefreshNumbers;
            if (settings != null)
                settings.OnSettingsChanged -= RefreshSettingsControls;
        }

        private void Update()
        {
            if (flowController != null && flowController.CurrentPhase == GamePhase.Playing && timerText != null)
            {
                timerText.text = $"남은 시간: {flowController.RemainingTime:0.0}초";
            }
        }

        private void SetSettingsOpen(bool open)
        {
            if (settingsPanel != null)
            {
                settingsPanel.SetActive(open);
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

        private void RefreshSettingsControls()
        {
            if (settings == null)
            {
                return;
            }

            if (volumeSlider != null)
                volumeSlider.SetValueWithoutNotify(settings.MasterVolume);
            if (volumeValueText != null)
                volumeValueText.text = $"{Mathf.RoundToInt(settings.MasterVolume * 100f)}%";
            if (hitFlashToggle != null)
                hitFlashToggle.SetIsOnWithoutNotify(settings.EnableHitFlash);
        }

        private void RefreshPanels(GamePhase phase)
        {
            if (titlePanel != null) titlePanel.SetActive(phase == GamePhase.Title);
            if (hudPanel != null) hudPanel.SetActive(phase == GamePhase.Playing);
            if (resultPanel != null) resultPanel.SetActive(phase == GamePhase.Result);
            if (shopPanel != null) shopPanel.SetActive(phase == GamePhase.Shop);

            if (phase != GamePhase.Title)
            {
                SetSettingsOpen(false);
            }

            RefreshNumbers();
        }

        private void RefreshNumbers()
        {
            if (economy == null)
            {
                return;
            }

            if (hudRoundOreText != null)
                hudRoundOreText.text = $"이번 획득: {economy.RoundOre}";
            if (hudTotalOreText != null)
                hudTotalOreText.text = $"보유 자원: {economy.TotalOre}";

            if (resultEarnedText != null)
                resultEarnedText.text = $"획득한 광석 자원: +{economy.RoundOre}";
            if (resultTotalText != null)
                resultTotalText.text = $"총 보유 자원: {economy.TotalOre}";

            if (shopTotalOreText != null)
                shopTotalOreText.text = $"보유 자원: {economy.TotalOre}";

            if (durationInfoText != null)
                durationInfoText.text = $"광질 시간 +5초 (현재 {economy.MiningDuration:0.#}초 / 비용 {economy.DurationUpgradeCost})";
            if (damageInfoText != null)
                damageInfoText.text = $"곡괭이 공격력 +6 (현재 {economy.PickaxeDamage:0.#} / 비용 {economy.DamageUpgradeCost})";
            if (radiusInfoText != null)
                radiusInfoText.text = $"곡괭이 범위 +0.45 (현재 {economy.PickaxeRadius:0.00} / 비용 {economy.RadiusUpgradeCost})";

            if (buyDurationButton != null)
                buyDurationButton.interactable = economy.TotalOre >= economy.DurationUpgradeCost;
            if (buyDamageButton != null)
                buyDamageButton.interactable = economy.TotalOre >= economy.DamageUpgradeCost;
            if (buyRadiusButton != null)
                buyRadiusButton.interactable = economy.TotalOre >= economy.RadiusUpgradeCost;
        }
    }
}
