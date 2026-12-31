using System.Collections.Generic;
using UnityEngine;

namespace MiningClicker
{
    public class OreSpawner : MonoBehaviour
    {
        [Header("Spawn Field")]
        [SerializeField] private int activeOreCount = 12;
        [SerializeField] private Vector2 fieldHalfExtents = new Vector2(5.5f, 3.2f);
        [SerializeField] private float minSpacing = 1.45f;
        [SerializeField] private float respawnDelay = 0.65f;

        [Header("Ore Stats")]
        [SerializeField] private float baseOreHealth = 24f;
        [SerializeField] private int baseOreReward = 6;
        [SerializeField] private float rareOreChance = 0.22f;

        [Header("Hardness Scaling")]
        [SerializeField] private float timeIntervalSeconds = 10f;
        [SerializeField] private float healthMultiplierPerTimeStep = 0.15f;
        [SerializeField] private int oresPerHardnessStep = 5;
        [SerializeField] private float healthMultiplierPerOreStep = 0.2f;
        [SerializeField] private float rewardMultiplierPerHardnessBonus = 0.5f;

        private readonly List<OreNode> nodes = new List<OreNode>();
        private readonly List<float> respawnTimers = new List<float>();

        private float elapsedSeconds;
        private int brokenOreCount;

        public IReadOnlyList<OreNode> Nodes => nodes;
        public int BrokenOreCount => brokenOreCount;
        public float CurrentHealthMultiplier
        {
            get
            {
                int timeSteps = timeIntervalSeconds > 0f
                    ? Mathf.FloorToInt(elapsedSeconds / timeIntervalSeconds)
                    : 0;
                int oreSteps = oresPerHardnessStep > 0
                    ? brokenOreCount / oresPerHardnessStep
                    : 0;

                return 1f
                    + timeSteps * healthMultiplierPerTimeStep
                    + oreSteps * healthMultiplierPerOreStep;
            }
        }

        public void PrepareField()
        {
            elapsedSeconds = 0f;
            brokenOreCount = 0;

            EnsurePool();
            for (int i = 0; i < nodes.Count; i++)
            {
                respawnTimers[i] = 0f;
                SpawnNodeAt(nodes[i], i);
            }
        }

        public void SetFieldVisible(bool visible)
        {
            for (int i = 0; i < nodes.Count; i++)
            {
                nodes[i].gameObject.SetActive(visible && !nodes[i].IsBroken);
            }
        }

        public void NotifyNodeBroken(OreNode node)
        {
            brokenOreCount++;

            int idx = nodes.IndexOf(node);
            if (idx >= 0)
            {
                respawnTimers[idx] = respawnDelay;
            }
        }

        private void Update()
        {
            elapsedSeconds += Time.deltaTime;

            for (int i = 0; i < respawnTimers.Count; i++)
            {
                if (respawnTimers[i] <= 0f)
                {
                    continue;
                }

                respawnTimers[i] -= Time.deltaTime;
                if (respawnTimers[i] <= 0f)
                {
                    SpawnNodeAt(nodes[i], i);
                }
            }
        }

        private void EnsurePool()
        {
            while (nodes.Count < activeOreCount)
            {
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = $"OreNode_{nodes.Count + 1:00}";
                go.transform.SetParent(transform, false);
                OreNode node = go.AddComponent<OreNode>();
                nodes.Add(node);
                respawnTimers.Add(0f);
            }
        }

        private void SpawnNodeAt(OreNode node, int ignoreIndex)
        {
            Vector3 chosen = Vector3.zero;
            for (int attempt = 0; attempt < 25; attempt++)
            {
                float x = UnityEngine.Random.Range(-fieldHalfExtents.x, fieldHalfExtents.x);
                float y = UnityEngine.Random.Range(-fieldHalfExtents.y, fieldHalfExtents.y);
                Vector3 candidate = new Vector3(x, y, 0f);

                bool overlaps = false;
                for (int i = 0; i < nodes.Count; i++)
                {
                    if (i == ignoreIndex || !nodes[i].gameObject.activeSelf)
                    {
                        continue;
                    }

                    if (Vector3.Distance(candidate, nodes[i].transform.localPosition) < minSpacing)
                    {
                        overlaps = true;
                        break;
                    }
                }

                chosen = candidate;
                if (!overlaps)
                {
                    break;
                }
            }

            node.transform.localPosition = chosen;
            node.transform.localRotation = Quaternion.Euler(
                UnityEngine.Random.Range(0f, 35f),
                UnityEngine.Random.Range(0f, 45f),
                UnityEngine.Random.Range(0f, 35f));

            float healthScale = CurrentHealthMultiplier;
            float rewardScale = 1f + (healthScale - 1f) * rewardMultiplierPerHardnessBonus;

            bool isRare = UnityEngine.Random.value < rareOreChance;
            float baseHp = isRare ? baseOreHealth * 1.8f : baseOreHealth;
            int baseReward = isRare ? baseOreReward * 3 : baseOreReward;

            float health = baseHp * healthScale;
            int reward = Mathf.Max(1, Mathf.RoundToInt(baseReward * rewardScale));

            Color baseColor = isRare
                ? new Color(0.98f, 0.76f, 0.2f, 1f)
                : new Color(0.35f, 0.72f, 0.92f, 1f);
            float darkenFactor = Mathf.Clamp01((healthScale - 1f) * 0.25f);
            Color color = Color.Lerp(baseColor, new Color(0.28f, 0.25f, 0.34f, 1f), darkenFactor);

            node.Initialize(health, reward, color);
        }
    }
}
