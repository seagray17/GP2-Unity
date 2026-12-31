using System;
using UnityEngine;

namespace MiningClicker
{
    public class PlayerEconomy : MonoBehaviour
    {
        public static PlayerEconomy Instance { get; private set; }

        [Header("Base Stats")]
        [SerializeField] private float baseMiningDuration = 20f;
        [SerializeField] private float basePickaxeDamage = 10f;
        [SerializeField] private float basePickaxeRadius = 1.2f;

        [Header("Upgrade Increments Per Level")]
        [SerializeField] private float durationPerLevel = 5f;
        [SerializeField] private float damagePerLevel = 6f;
        [SerializeField] private float radiusPerLevel = 0.45f;

        [Header("Upgrade Cost Scaling")]
        [SerializeField] private int baseDurationCost = 15;
        [SerializeField] private int baseDamageCost = 12;
        [SerializeField] private int baseRadiusCost = 18;
        [SerializeField] private float costMultiplier = 1.55f;

        [Header("Runtime State")]
        [SerializeField] private int totalOre;
        [SerializeField] private int roundOre;
        [SerializeField] private int durationLevel;
        [SerializeField] private int damageLevel;
        [SerializeField] private int radiusLevel;

        public int TotalOre => totalOre;
        public int RoundOre => roundOre;
        public int DurationLevel => durationLevel;
        public int DamageLevel => damageLevel;
        public int RadiusLevel => radiusLevel;

        public float MiningDuration => baseMiningDuration + durationLevel * durationPerLevel;
        public float PickaxeDamage => basePickaxeDamage + damageLevel * damagePerLevel;
        public float PickaxeRadius => basePickaxeRadius + radiusLevel * radiusPerLevel;

        public int DurationUpgradeCost => CalcCost(baseDurationCost, durationLevel);
        public int DamageUpgradeCost => CalcCost(baseDamageCost, damageLevel);
        public int RadiusUpgradeCost => CalcCost(baseRadiusCost, radiusLevel);

        public event Action OnEconomyChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void ResetRoundOre()
        {
            roundOre = 0;
            OnEconomyChanged?.Invoke();
        }

        public void AddOre(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            roundOre += amount;
            totalOre += amount;
            OnEconomyChanged?.Invoke();
        }

        public bool TryUpgradeDuration()
        {
            int cost = DurationUpgradeCost;
            if (totalOre < cost)
            {
                return false;
            }

            totalOre -= cost;
            durationLevel++;
            OnEconomyChanged?.Invoke();
            return true;
        }

        public bool TryUpgradeDamage()
        {
            int cost = DamageUpgradeCost;
            if (totalOre < cost)
            {
                return false;
            }

            totalOre -= cost;
            damageLevel++;
            OnEconomyChanged?.Invoke();
            return true;
        }

        public bool TryUpgradeRadius()
        {
            int cost = RadiusUpgradeCost;
            if (totalOre < cost)
            {
                return false;
            }

            totalOre -= cost;
            radiusLevel++;
            OnEconomyChanged?.Invoke();
            return true;
        }

        private int CalcCost(int baseCost, int level)
        {
            return Mathf.RoundToInt(baseCost * Mathf.Pow(costMultiplier, level));
        }
    }
}
