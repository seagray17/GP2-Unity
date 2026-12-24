using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class SkyGameManager : MonoBehaviour
{
    private enum SpawnKind
    {
        Star,
        StormCloud
    }

    private class ActiveEntity
    {
        public GameObject gameObject;
        public SpawnKind kind;
        public float speedOffset;
        public float hitRadius;
        public float bobPhase;
        public float baseY;
    }

    [Header("필수 참조")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private InfiniteSkyLoop skyLoop;
    [SerializeField] private Sprite starSprite;
    [SerializeField] private Sprite cloudSprite;

    [Header("스폰 설정")]
    [SerializeField] private float spawnX = 10.6f;
    [SerializeField] private float despawnX = -11.2f;
    [SerializeField] private float minSpawnY = -3.4f;
    [SerializeField] private float maxSpawnY = 3.4f;
    [SerializeField] private float starSpawnInterval = 1.15f;
    [SerializeField] private float hazardSpawnInterval = 1.65f;
    [SerializeField] private float playerHitRadius = 0.62f;
    [SerializeField] private int startingLives = 3;

    public int Score { get; private set; }
    public int BestScore { get; private set; }
    public int Lives { get; private set; }
    public float DistanceMeters { get; private set; }
    public bool IsGameOver { get; private set; }

    private readonly List<ActiveEntity> activeEntities = new List<ActiveEntity>();
    private Transform entityRoot;
    private Vector3 initialPlayerPos;
    private float starTimer;
    private float hazardTimer;
    private float invulnerableTimer;
    private GUIStyle hudStyle;
    private GUIStyle bannerStyle;
    private GUIStyle subBannerStyle;

    public void Configure(Transform player, InfiniteSkyLoop loop, Sprite star, Sprite cloud)
    {
        playerTransform = player;
        skyLoop = loop;
        starSprite = star;
        cloudSprite = cloud;
    }

    private void Start()
    {
        if (playerTransform == null)
        {
            GameObject airplane = GameObject.Find("Airplane");
            if (airplane != null)
            {
                playerTransform = airplane.transform;
            }
        }

        if (skyLoop == null)
        {
            skyLoop = FindFirstObjectByType<InfiniteSkyLoop>();
        }

        if (playerTransform != null)
        {
            initialPlayerPos = playerTransform.position;
        }

        entityRoot = new GameObject("RuntimeGameEntities").transform;
        entityRoot.SetParent(transform, false);

        BestScore = PlayerPrefs.GetInt("SkyFlight_BestScore", 0);
        ResetGame();
    }

    private void Update()
    {
        if (IsGameOver)
        {
            if (ReadRestartPressed())
            {
                ResetGame();
            }
            return;
        }

        float scrollSpeed = skyLoop != null ? skyLoop.CurrentScrollSpeed : 2.2f;
        DistanceMeters += scrollSpeed * Time.deltaTime * 4.5f;

        if (invulnerableTimer > 0f)
        {
            invulnerableTimer -= Time.deltaTime;
            UpdatePlayerBlink(true);
        }
        else
        {
            UpdatePlayerBlink(false);
        }

        float speedRatio = skyLoop != null ? skyLoop.CurrentSpeedRatio : 1f;
        starTimer -= Time.deltaTime * Mathf.Clamp(speedRatio, 0.7f, 2.2f);
        hazardTimer -= Time.deltaTime * Mathf.Clamp(speedRatio, 0.7f, 2.3f);

        if (starTimer <= 0f)
        {
            SpawnStar();
            starTimer = starSpawnInterval;
        }

        if (hazardTimer <= 0f)
        {
            SpawnStormCloud();
            hazardTimer = Mathf.Max(0.75f, hazardSpawnInterval - DistanceMeters * 0.0005f);
        }

        UpdateEntities(scrollSpeed);
    }

    public void ResetGame()
    {
        for (int i = activeEntities.Count - 1; i >= 0; i--)
        {
            if (activeEntities[i].gameObject != null)
            {
                Destroy(activeEntities[i].gameObject);
            }
        }
        activeEntities.Clear();

        Score = 0;
        Lives = startingLives;
        DistanceMeters = 0f;
        IsGameOver = false;
        starTimer = 0.6f;
        hazardTimer = 1.25f;
        invulnerableTimer = 0f;

        if (playerTransform != null)
        {
            playerTransform.position = initialPlayerPos;
            UpdatePlayerBlink(false);
        }

        Time.timeScale = 1f;
    }

    private void SpawnStar()
    {
        float y = Random.Range(minSpawnY, maxSpawnY);
        GameObject go = new GameObject("Collectible_Star");
        go.transform.SetParent(entityRoot, false);
        go.transform.position = new Vector3(spawnX, y, 0f);
        go.transform.localScale = new Vector3(0.58f, 0.58f, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = starSprite;
        sr.color = new Color(1f, 0.87f, 0.22f, 1f);
        sr.sortingLayerName = "Playfield";
        sr.sortingOrder = 12;

        activeEntities.Add(new ActiveEntity
        {
            gameObject = go,
            kind = SpawnKind.Star,
            speedOffset = 1.35f,
            hitRadius = 0.48f,
            bobPhase = Random.Range(0f, Mathf.PI * 2f),
            baseY = y
        });
    }

    private void SpawnStormCloud()
    {
        float y = Random.Range(minSpawnY, maxSpawnY);
        GameObject go = new GameObject("Hazard_StormCloud");
        go.transform.SetParent(entityRoot, false);
        go.transform.position = new Vector3(spawnX, y, 0f);

        CreateCloudPart("Body", go.transform, Vector3.zero, new Vector3(1.25f, 0.9f, 1f), new Color(0.24f, 0.29f, 0.39f, 1f), 11);
        CreateCloudPart("Left", go.transform, new Vector3(-0.55f, -0.1f, 0f), new Vector3(0.85f, 0.72f, 1f), new Color(0.29f, 0.35f, 0.46f, 1f), 11);
        CreateCloudPart("Right", go.transform, new Vector3(0.55f, -0.1f, 0f), new Vector3(0.85f, 0.72f, 1f), new Color(0.29f, 0.35f, 0.46f, 1f), 11);
        CreateCloudPart("Spark", go.transform, new Vector3(0f, -0.35f, 0f), new Vector3(0.26f, 0.42f, 1f), new Color(1f, 0.85f, 0.25f, 1f), 12, starSprite);

        activeEntities.Add(new ActiveEntity
        {
            gameObject = go,
            kind = SpawnKind.StormCloud,
            speedOffset = Random.Range(1.75f, 2.55f),
            hitRadius = 0.68f,
            bobPhase = Random.Range(0f, Mathf.PI * 2f),
            baseY = y
        });
    }

    private void CreateCloudPart(string name, Transform parent, Vector3 pos, Vector3 scale, Color color, int order, Sprite overrideSprite = null)
    {
        GameObject part = new GameObject(name);
        part.transform.SetParent(parent, false);
        part.transform.localPosition = pos;
        part.transform.localScale = scale;

        SpriteRenderer sr = part.AddComponent<SpriteRenderer>();
        sr.sprite = overrideSprite != null ? overrideSprite : cloudSprite;
        sr.color = color;
        sr.sortingLayerName = "Playfield";
        sr.sortingOrder = order;
    }

    private void UpdateEntities(float scrollSpeed)
    {
        for (int i = activeEntities.Count - 1; i >= 0; i--)
        {
            ActiveEntity item = activeEntities[i];
            if (item.gameObject == null)
            {
                activeEntities.RemoveAt(i);
                continue;
            }

            Vector3 pos = item.gameObject.transform.position;
            pos.x -= (scrollSpeed + item.speedOffset) * Time.deltaTime;
            pos.y = item.baseY + Mathf.Sin(Time.time * 3.1f + item.bobPhase) * 0.22f;
            item.gameObject.transform.position = pos;

            if (item.kind == SpawnKind.Star)
            {
                item.gameObject.transform.Rotate(0f, 0f, 110f * Time.deltaTime);
            }

            if (playerTransform != null)
            {
                float dist = Vector2.Distance(playerTransform.position, pos);
                if (dist <= playerHitRadius + item.hitRadius)
                {
                    if (item.kind == SpawnKind.Star)
                    {
                        Score += 100;
                        if (Score > BestScore)
                        {
                            BestScore = Score;
                            PlayerPrefs.SetInt("SkyFlight_BestScore", BestScore);
                        }
                        Destroy(item.gameObject);
                        activeEntities.RemoveAt(i);
                        continue;
                    }

                    if (invulnerableTimer <= 0f)
                    {
                        Lives -= 1;
                        invulnerableTimer = 1.35f;
                        Destroy(item.gameObject);
                        activeEntities.RemoveAt(i);

                        if (Lives <= 0)
                        {
                            IsGameOver = true;
                            UpdatePlayerBlink(false);
                        }
                        continue;
                    }
                }
            }

            if (pos.x < despawnX)
            {
                Destroy(item.gameObject);
                activeEntities.RemoveAt(i);
            }
        }
    }

    private void UpdatePlayerBlink(bool blinking)
    {
        if (playerTransform == null)
            return;

        float alpha = blinking ? (Mathf.PingPong(Time.time * 16f, 1f) > 0.45f ? 1f : 0.35f) : 1f;
        SpriteRenderer[] renderers = playerTransform.GetComponentsInChildren<SpriteRenderer>();
        for (int i = 0; i < renderers.Length; i++)
        {
            Color c = renderers[i].color;
            c.a = alpha;
            renderers[i].color = c;
        }
    }

    private static bool ReadRestartPressed()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        return kb != null && (kb.rKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);
#else
        return false;
#endif
    }

    private void EnsureStyles()
    {
        if (hudStyle != null)
            return;

        hudStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 18,
            fontStyle = FontStyle.Bold,
            normal = { textColor = Color.white }
        };

        bannerStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 36,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = Color.white }
        };

        subBannerStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 19,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(1f, 0.94f, 0.65f, 1f) }
        };
    }

    private void OnGUI()
    {
        EnsureStyles();

        float speedVal = skyLoop != null ? skyLoop.CurrentScrollSpeed : 0f;
        GUI.Box(new Rect(14f, 14f, 340f, 108f), GUIContent.none);
        GUI.Label(new Rect(28f, 22f, 310f, 26f), $"SCORE: {Score}   BEST: {BestScore}", hudStyle);
        GUI.Label(new Rect(28f, 50f, 310f, 26f), $"LIVES: {Lives}   DIST: {Mathf.FloorToInt(DistanceMeters)}m", hudStyle);
        GUI.Label(new Rect(28f, 78f, 310f, 26f), $"SKY SPEED: {speedVal:0.0}  (Shift: BOOST)", hudStyle);

        if (IsGameOver)
        {
            float w = 420f;
            float h = 150f;
            Rect box = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
            GUI.Box(box, GUIContent.none);
            GUI.Label(new Rect(box.x, box.y + 18f, w, 52f), "GAME OVER", bannerStyle);
            GUI.Label(new Rect(box.x, box.y + 72f, w, 30f), $"FINAL SCORE: {Score}", subBannerStyle);
            GUI.Label(new Rect(box.x, box.y + 106f, w, 28f), "Press R / Space to Restart", subBannerStyle);
        }
    }
}
