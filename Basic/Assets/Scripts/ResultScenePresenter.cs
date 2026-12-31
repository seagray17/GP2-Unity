using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MiningClicker
{
    public class ResultScenePresenter : MonoBehaviour
    {
        [Header("Scene Names")]
        [SerializeField] private string shopSceneName = "ShopScene";
        [SerializeField] private string gameSceneName = "GameScene";
        [SerializeField] private string titleSceneName = "TitleScene";

        [Header("Core Reference")]
        [SerializeField] private PlayerEconomy economy;

        [Header("Result TMP UI")]
        [SerializeField] private TMP_Text earnedOreText;
        [SerializeField] private TMP_Text totalOreText;
        [SerializeField] private Button toShopButton;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button titleButton;

        private void Awake()
        {
            economy = PlayerEconomy.Instance != null
                ? PlayerEconomy.Instance
                : (economy != null ? economy : FindFirstObjectByType<PlayerEconomy>());

            if (toShopButton != null)
            {
                toShopButton.onClick.AddListener(() => SceneManager.LoadScene(shopSceneName));
            }

            if (retryButton != null)
            {
                retryButton.onClick.AddListener(() => SceneManager.LoadScene(gameSceneName));
            }

            if (titleButton != null)
            {
                titleButton.onClick.AddListener(() => SceneManager.LoadScene(titleSceneName));
            }
        }

        private void Start()
        {
            if (PlayerEconomy.Instance != null)
            {
                economy = PlayerEconomy.Instance;
            }

            if (economy == null)
            {
                return;
            }

            if (earnedOreText != null)
            {
                earnedOreText.text = $"획득한 광석 자원: +{economy.RoundOre}";
            }

            if (totalOreText != null)
            {
                totalOreText.text = $"총 보유 자원: {economy.TotalOre}";
            }
        }
    }
}
