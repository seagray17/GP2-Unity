using UnityEngine;

public class ItemSpawner : MonoBehaviour
{
    [Header("생성할 프리팹 연결")]
    [SerializeField] private GameObject coinPrefab;
    [SerializeField] private GameObject fastItemPrefab;
    [SerializeField] private GameObject slowItemPrefab;

    [Header("생성 설정")]
    [SerializeField] private Vector2 spawnAreaMin = new Vector2(-8f, -4f);
    [SerializeField] private Vector2 spawnAreaMax = new Vector2(8f, 4f);
    [SerializeField] private int initialCoins = 10;
    [SerializeField] private float specialItemInterval = 4f;

    private float timer;

    private void Start()
    {
        for (int i = 0; i < initialCoins; i++)
        {
            SpawnObject(coinPrefab);
        }
    }

    private void Update()
    {
        timer += Time.deltaTime;
        if (timer >= specialItemInterval)
        {
            timer = 0f;
            GameObject targetPrefab = Random.value > 0.5f ? fastItemPrefab : slowItemPrefab;
            SpawnObject(targetPrefab);
        }
    }

    private void SpawnObject(GameObject prefab)
    {
        if (prefab == null) return;

        float randomX = Random.Range(spawnAreaMin.x, spawnAreaMax.x);
        float randomY = Random.Range(spawnAreaMin.y, spawnAreaMax.y);
        Vector3 spawnPos = new Vector3(randomX, randomY, 0f);

        Instantiate(prefab, spawnPos, Quaternion.identity);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Vector3 center = new Vector3((spawnAreaMin.x + spawnAreaMax.x) * 0.5f, (spawnAreaMin.y + spawnAreaMax.y) * 0.5f, 0f);
        Vector3 size = new Vector3(spawnAreaMax.x - spawnAreaMin.x, spawnAreaMax.y - spawnAreaMin.y, 0f);
        Gizmos.DrawWireCube(center, size);
    }
}
