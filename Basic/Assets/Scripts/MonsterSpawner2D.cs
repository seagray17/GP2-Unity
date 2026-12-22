using System.Collections.Generic;
using UnityEngine;

public class MonsterSpawner2D : MonoBehaviour
{
    [Header("Prefabs (Equal Chance)")]
    [SerializeField] private GameObject[] monsterPrefabs;

    [Header("Target")]
    [SerializeField] private Transform target;
    [SerializeField] private string playerTag = "Player";

    [Header("Spawn Settings")]
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private float spawnInterval = 2f;
    [SerializeField] private int initialSpawnCount = 3;
    [SerializeField] private int maxAliveCount = 10;

    [Header("Fallback Random Ring (when Spawn Points is empty)")]
    [SerializeField] private float minSpawnRadius = 5f;
    [SerializeField] private float maxSpawnRadius = 7.5f;

    private readonly List<GameObject> validPrefabs = new List<GameObject>();
    private float spawnTimer;
    private int aliveCount;

    private void Start()
    {
        TryFindPlayer();

        for (int i = 0; i < initialSpawnCount; i++)
        {
            if (aliveCount >= maxAliveCount)
            {
                break;
            }

            SpawnOne();
        }
    }

    private void Update()
    {
        if (!HasValidPrefab())
        {
            return;
        }

        if (target == null)
        {
            TryFindPlayer();
        }

        if (aliveCount >= maxAliveCount)
        {
            return;
        }

        spawnTimer += Time.deltaTime;
        if (spawnTimer >= spawnInterval)
        {
            spawnTimer = 0f;
            SpawnOne();
        }
    }

    private void SpawnOne()
    {
        GameObject selectedPrefab = PickRandomPrefab();
        if (selectedPrefab == null)
        {
            return;
        }

        Vector3 spawnPosition = GetSpawnPosition();
        GameObject spawned = Instantiate(selectedPrefab, spawnPosition, Quaternion.identity);
        aliveCount++;

        SpawnedMonsterTracker tracker = spawned.AddComponent<SpawnedMonsterTracker>();
        tracker.Init(() => aliveCount = Mathf.Max(0, aliveCount - 1));
    }

    private bool HasValidPrefab()
    {
        if (monsterPrefabs == null || monsterPrefabs.Length == 0)
        {
            return false;
        }

        for (int i = 0; i < monsterPrefabs.Length; i++)
        {
            if (monsterPrefabs[i] != null)
            {
                return true;
            }
        }

        return false;
    }

    private GameObject PickRandomPrefab()
    {
        validPrefabs.Clear();
        if (monsterPrefabs == null)
        {
            return null;
        }

        for (int i = 0; i < monsterPrefabs.Length; i++)
        {
            if (monsterPrefabs[i] != null)
            {
                validPrefabs.Add(monsterPrefabs[i]);
            }
        }

        if (validPrefabs.Count == 0)
        {
            return null;
        }

        int randomIndex = Random.Range(0, validPrefabs.Count);
        return validPrefabs[randomIndex];
    }

    private Vector3 GetSpawnPosition()
    {
        if (spawnPoints != null && spawnPoints.Length > 0)
        {
            int index = Random.Range(0, spawnPoints.Length);
            if (spawnPoints[index] != null)
            {
                return spawnPoints[index].position;
            }
        }

        Vector3 center = target != null ? target.position : transform.position;
        Vector2 direction = Random.insideUnitCircle.normalized;
        if (direction.sqrMagnitude < 0.001f)
        {
            direction = Vector2.right;
        }

        float minR = Mathf.Max(0f, Mathf.Min(minSpawnRadius, maxSpawnRadius));
        float maxR = Mathf.Max(minR, maxSpawnRadius);
        float radius = Random.Range(minR, maxR);

        return center + (Vector3)(direction * radius);
    }

    private void TryFindPlayer()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag(playerTag);
        if (playerObj != null)
        {
            target = playerObj.transform;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 center = target != null ? target.position : transform.position;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(center, minSpawnRadius);
        Gizmos.DrawWireSphere(center, maxSpawnRadius);
    }

    private class SpawnedMonsterTracker : MonoBehaviour
    {
        private System.Action onDestroyed;

        public void Init(System.Action callback)
        {
            onDestroyed = callback;
        }

        private void OnDestroy()
        {
            onDestroyed?.Invoke();
        }
    }
}
