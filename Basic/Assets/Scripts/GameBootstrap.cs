using UnityEngine;
using UnityEngine.SceneManagement;

namespace TowerDefense
{
    public enum GameSceneId
    {
        Title = 0,
        Play = 1,
        Result = 2,
        Upgrade = 3
    }

    public sealed class GameBootstrap : MonoBehaviour
    {
        public static GameBootstrap Instance { get; private set; }

        [Header("Bootstrap Flow")]
        [SerializeField] private bool loadTitleOnStart = true;

        [Header("Scene Names")]
        [SerializeField] private string titleSceneName = "TitleScene";
        [SerializeField] private string playSceneName = "PlayScene";
        [SerializeField] private string resultSceneName = "ResultScene";
        [SerializeField] private string upgradeSceneName = "UpgradeScene";

        [Header("Meta Economy & Base Stats")]
        [SerializeField] private int startingMetaShards = 50;
        [SerializeField] private int baseTowerDamage = 20;
        [SerializeField] private int damagePerLevel = 6;
        [SerializeField] private float baseTowerFireInterval = 0.75f;
        [SerializeField] private float fireIntervalStep = 0.06f;
        [SerializeField] private float minTowerFireInterval = 0.22f;
        [SerializeField] private int baseUpgradeCost = 30;
        [SerializeField] private int upgradeCostStep = 25;

        public int MetaShards { get; private set; }
        public int DamageLevel { get; private set; } = 1;
        public int FireRateLevel { get; private set; } = 1;

        public bool LastCleared { get; private set; }
        public int LastWave { get; private set; }
        public int LastKills { get; private set; }
        public int LastEarnedShards { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            MetaShards = startingMetaShards;
        }

        private void Start()
        {
            if (loadTitleOnStart && SceneManager.GetActiveScene().buildIndex == 0)
            {
                LoadScene(GameSceneId.Title);
            }
        }

        public void LoadScene(GameSceneId target)
        {
            string sceneName = GetSceneName(target);
            if (!string.IsNullOrEmpty(sceneName))
            {
                SceneManager.LoadScene(sceneName);
            }
        }

        public string GetSceneName(GameSceneId target)
        {
            switch (target)
            {
                case GameSceneId.Title:
                    return titleSceneName;
                case GameSceneId.Play:
                    return playSceneName;
                case GameSceneId.Result:
                    return resultSceneName;
                case GameSceneId.Upgrade:
                    return upgradeSceneName;
                default:
                    return titleSceneName;
            }
        }

        public int GetCurrentTowerDamage()
        {
            return baseTowerDamage + (DamageLevel - 1) * damagePerLevel;
        }

        public float GetCurrentTowerFireInterval()
        {
            return Mathf.Max(minTowerFireInterval, baseTowerFireInterval - (FireRateLevel - 1) * fireIntervalStep);
        }

        public int GetDamageUpgradeCost()
        {
            return baseUpgradeCost + (DamageLevel - 1) * upgradeCostStep;
        }

        public int GetFireRateUpgradeCost()
        {
            return baseUpgradeCost + (FireRateLevel - 1) * upgradeCostStep;
        }

        public bool TryUpgradeDamage()
        {
            int cost = GetDamageUpgradeCost();
            if (MetaShards < cost)
            {
                return false;
            }

            MetaShards -= cost;
            DamageLevel++;
            return true;
        }

        public bool TryUpgradeFireRate()
        {
            int cost = GetFireRateUpgradeCost();
            if (MetaShards < cost)
            {
                return false;
            }

            MetaShards -= cost;
            FireRateLevel++;
            return true;
        }

        public void RecordMatchResult(bool cleared, int reachedWave, int kills, int earnedShards)
        {
            LastCleared = cleared;
            LastWave = reachedWave;
            LastKills = kills;
            LastEarnedShards = Mathf.Max(0, earnedShards);
            MetaShards += LastEarnedShards;
        }
    }
}
