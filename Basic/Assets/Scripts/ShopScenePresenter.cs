using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MiningClicker
{
    public class ShopScenePresenter : MonoBehaviour
    {
        [Header("Scene Names")]
        [SerializeField] private string gameSceneName = "GameScene";
        [SerializeField] private string titleSceneName = "TitleScene";

        [Header("Core Reference")]
        [SerializeField] private PlayerEconomy economy;

        [Header("Shop TMP UI")]
        [SerializeField] private TMP_Text totalOreText;
        [SerializeField] private TMP_Text durationInfoText;
        [SerializeField] private TMP_Text damageInfoText;
        [SerializeField] private TMP_Text radiusInfoText;
        [SerializeField] private Button buyDurationButton;
        [SerializeField] private Button buyDamageButton;
        [SerializeField] private Button buyRadiusButton;
        [SerializeField] private Button startRoundButton;
        [SerializeField] private Button titleButton;

        private void Awake()
        {
            economy = PlayerEconomy.Instance != null
                ? PlayerEconomy.Instance
                : (economy != null ? economy : FindFirstObjectByType<PlayerEconomy>());

            if (buyDurationButton != null)
            {
                buyDurationButton.onClick.AddListener(() => economy?.TryUpgradeDuration());
            }

            if (buyDamageButton != null)
            {
                buyDamageButton.onClick.AddListener(() => economy?.TryUpgradeDamage());
            }

            if (buyRadiusButton != null)
            {
                buyRadiusButton.onClick.AddListener(() => economy?.TryUpgradeRadius());
            }

            if (startRoundButton != null)
            {
                startRoundButton.onClick.AddListener(() => SceneManager.LoadScene(gameSceneName));
            }

            if (titleButton != null)
            {
                titleButton.onClick.AddListener(() => SceneManager.LoadScene(titleSceneName));
            }
        }

        private void OnEnable()
        {
            if (PlayerEconomy.Instance != null)
            {
                economy = PlayerEconomy.Instance;
            }

            if (economy != null)
            {
                economy.OnEconomyChanged += RefreshShop;
            }

            RefreshShop();
        }

        private void OnDisable()
        {
            if (economy != null)
            {
                economy.OnEconomyChanged -= RefreshShop;
            }
        }

        private void RefreshShop()
        {
            if (economy == null)
            {
                return;
            }

            if (totalOreText != null)
            {
                totalOreText.text = $"보유 자원: {economy.TotalOre}";
            }

            if (durationInfoText != null)
            {
                durationInfoText.text = $"광질 시간 +5초 (현재 {economy.MiningDuration:0.#}초 / 비용 {economy.DurationUpgradeCost})";
            }

            if (damageInfoText != null)
            {
                damageInfoText.text = $"곡괭이 공격력 +6 (현재 {economy.PickaxeDamage:0.#} / 비용 {economy.DamageUpgradeCost})";
            }

            if (radiusInfoText != null)
            {
                radiusInfoText.text = $"곡괭이 범위 +0.45 (현재 {economy.PickaxeRadius:0.00} / 비용 {economy.RadiusUpgradeCost})";
            }

            if (buyDurationButton != null)
            {
                buyDurationButton.interactable = economy.TotalOre >= economy.DurationUpgradeCost;
            }

            if (buyDamageButton != null)
            {
                buyDamageButton.interactable = economy.TotalOre >= economy.DamageUpgradeCost;
            }

            if (buyRadiusButton != null)
            {
                buyRadiusButton.interactable = economy.TotalOre >= economy.RadiusUpgradeCost;
            }
        }
    }
}
