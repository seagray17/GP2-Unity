using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class SideViewGame : MonoBehaviour
{
    private const string PlayfieldLayer = "Playfield";

    [Header("Stage Bounds")]
    [SerializeField] private float groundY = -1.5f;
    [SerializeField] private bool infiniteScroll = true;
    [SerializeField] private float minX = -7.5f;
    [SerializeField] private float maxX = 7.5f;

    [Header("Player Combat")]
    [SerializeField] private float attackRange = 1.6f;
    [SerializeField] private float attackDamage = 25f;
    [SerializeField] private float attackCooldown = 0.45f;

    [Header("Enemy Settings")]
    [SerializeField] private float enemyMaxHealth = 100f;
    [SerializeField] private float enemyMoveSpeed = 2.6f;
    [SerializeField] private float enemyAttackRange = 1.35f;
    [SerializeField] private float enemyDamage = 20f;
    [SerializeField] private float enemyWindup = 0.45f;
    [SerializeField] private float enemyCooldown = 1.4f;
    [SerializeField] private float enemyRespawnDistance = 8.5f;

    [Header("Game Juice")]
    [SerializeField] private float hitstopDuration = 0.055f;
    [SerializeField] private float guardHitstopDuration = 0.075f;
    [SerializeField] private float shakeDecay = 3.2f;
    [SerializeField] private float knockbackDistance = 0.45f;
    [SerializeField] private float flashDuration = 0.09f;

    private struct FloatingText
    {
        public Vector3 worldPos;
        public string text;
        public Color color;
        public float spawnTime;
        public float duration;
    }

    private struct JuiceParticle
    {
        public GameObject go;
        public SpriteRenderer sr;
        public Vector3 velocity;
        public float spawnTime;
        public float duration;
        public float startScale;
    }

    private PlayerAnimationController player;
    private Transform enemyTransform;
    private SpriteRenderer playerRenderer;
    private SpriteRenderer[] enemyRenderers;
    private Color[] enemyBaseColors;
    private Camera mainCam;
    private Vector3 camOffset = new Vector3(0f, 1.1f, -10f);

    private InputAction attackAction;
    private InputAction restartAction;

    private float enemyHealth;
    private float nextPlayerAttackTime;
    private float nextEnemyAttackTime;
    private float enemyWindupEndTime = -1f;
    private float enemyRespawnAt = -1f;
    private bool enemyDead;
    private Sprite squareSprite;

    private float shakeIntensity;
    private float hitstopEndRealtime;
    private float enemyFlashEndTime;
    private float playerFlashEndTime;
    private Color playerFlashColor = Color.white;
    private float enemyKnockbackVel;
    private float playerKnockbackVel;

    private MeshRenderer[] playerMeshes;
    private Color[] playerBaseColors;
    private MaterialPropertyBlock propBlock;

    private readonly List<FloatingText> floatingTexts = new List<FloatingText>();
    private readonly List<JuiceParticle> activeParticles = new List<JuiceParticle>();

    private void Awake()
    {
        squareSprite = CreateSquareSprite();
        propBlock = new MaterialPropertyBlock();
        EnsureCamera();
        SetupPlayer();
        SetupEnemy();

        attackAction = new InputAction(name: "SideViewAttack", type: InputActionType.Button, binding: "<Keyboard>/f");
        attackAction.performed += OnPlayerAttack;

        restartAction = new InputAction(name: "SideViewRestart", type: InputActionType.Button, binding: "<Keyboard>/r");
        restartAction.performed += OnRestart;
    }

    private void OnEnable()
    {
        attackAction?.Enable();
        restartAction?.Enable();
    }

    private void OnDisable()
    {
        attackAction?.Disable();
        restartAction?.Disable();
        Time.timeScale = 1f;
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;

        if (attackAction != null)
        {
            attackAction.performed -= OnPlayerAttack;
            attackAction.Dispose();
        }

        if (restartAction != null)
        {
            restartAction.performed -= OnRestart;
            restartAction.Dispose();
        }
    }

    private void Update()
    {
        UpdateHitstop();
        ApplyKnockback();
        ClampPlayerToStage();
        UpdateCameraFollowAndShake();
        UpdatePlayerTint();
        UpdateEnemy();
        UpdateParticles();
        UpdateFloatingTexts();
    }

    private void UpdateHitstop()
    {
        if (hitstopEndRealtime > 0f && Time.realtimeSinceStartup >= hitstopEndRealtime)
        {
            hitstopEndRealtime = 0f;
            Time.timeScale = 1f;
        }
    }

    private void TriggerHitstop(float duration)
    {
        if (duration <= 0f)
        {
            return;
        }

        Time.timeScale = 0.04f;
        hitstopEndRealtime = Mathf.Max(hitstopEndRealtime, Time.realtimeSinceStartup + duration);
    }

    private void AddShake(float amount)
    {
        shakeIntensity = Mathf.Min(0.45f, shakeIntensity + amount);
    }

    private void UpdateCameraFollowAndShake()
    {
        if (mainCam == null)
        {
            return;
        }

        float targetX = (infiniteScroll && player != null) ? player.transform.position.x : 0f;
        Vector3 basePos = new Vector3(targetX, groundY + 1.1f + camOffset.y, camOffset.z);

        if (shakeIntensity > 0.001f)
        {
            Vector2 offset = Random.insideUnitCircle * shakeIntensity;
            mainCam.transform.position = basePos + new Vector3(offset.x, offset.y, 0f);
            shakeIntensity = Mathf.Max(0f, shakeIntensity - shakeDecay * Time.unscaledDeltaTime);
        }
        else
        {
            shakeIntensity = 0f;
            mainCam.transform.position = basePos;
        }
    }

    private void ApplyKnockback()
    {
        if (player != null && Mathf.Abs(playerKnockbackVel) > 0.01f)
        {
            Vector3 p = player.transform.position;
            float nextX = p.x + playerKnockbackVel * Time.deltaTime;
            p.x = infiniteScroll ? nextX : Mathf.Clamp(nextX, minX, maxX);
            player.transform.position = p;
            playerKnockbackVel = Mathf.Lerp(playerKnockbackVel, 0f, 12f * Time.deltaTime);
        }

        if (enemyTransform != null && !enemyDead && Mathf.Abs(enemyKnockbackVel) > 0.01f)
        {
            Vector3 e = enemyTransform.position;
            float nextX = e.x + enemyKnockbackVel * Time.deltaTime;
            e.x = infiniteScroll ? nextX : Mathf.Clamp(nextX, minX, maxX);
            enemyTransform.position = e;
            enemyKnockbackVel = Mathf.Lerp(enemyKnockbackVel, 0f, 12f * Time.deltaTime);
        }
    }

    private void ClampPlayerToStage()
    {
        if (player == null)
        {
            return;
        }

        Vector3 pos = player.transform.position;
        if (!infiniteScroll)
        {
            pos.x = Mathf.Clamp(pos.x, minX, maxX);
        }
        pos.y = groundY + 0.9f;
        pos.z = -1f;
        player.transform.position = pos;
    }

    private void UpdatePlayerTint()
    {
        if (player == null)
        {
            return;
        }

        bool flashing = Time.unscaledTime < playerFlashEndTime;

        if (playerMeshes != null && playerMeshes.Length > 0)
        {
            for (int i = 0; i < playerMeshes.Length; i++)
            {
                MeshRenderer mr = playerMeshes[i];
                if (mr == null)
                {
                    continue;
                }

                Color target = flashing ? playerFlashColor : playerBaseColors[i];
                mr.GetPropertyBlock(propBlock);
                propBlock.SetColor("_BaseColor", target);
                propBlock.SetColor("_Color", target);
                mr.SetPropertyBlock(propBlock);
            }
            return;
        }

        if (playerRenderer == null)
        {
            return;
        }

        if (flashing)
        {
            playerRenderer.color = playerFlashColor;
        }
        else if (player.IsDead)
        {
            playerRenderer.color = new Color(0.35f, 0.35f, 0.35f);
        }
        else if (player.IsGuarding)
        {
            playerRenderer.color = new Color(0.35f, 0.75f, 1f);
        }
        else
        {
            playerRenderer.color = new Color(0.2f, 0.85f, 0.55f);
        }
    }

    private void SetEnemyTint(bool overrideColor, Color color)
    {
        if (enemyRenderers == null)
        {
            return;
        }

        for (int i = 0; i < enemyRenderers.Length; i++)
        {
            SpriteRenderer sr = enemyRenderers[i];
            if (sr != null)
            {
                sr.color = overrideColor ? color : enemyBaseColors[i];
            }
        }
    }

    private void OnPlayerAttack(InputAction.CallbackContext context)
    {
        if (player == null || player.IsDead || player.IsGuarding || enemyDead || enemyTransform == null || Time.time < nextPlayerAttackTime)
        {
            return;
        }

        nextPlayerAttackTime = Time.time + attackCooldown;

        float facing = player.transform.localScale.x >= 0f ? 1f : -1f;
        float deltaX = enemyTransform.position.x - player.transform.position.x;

        if (deltaX * facing >= -0.2f && Mathf.Abs(deltaX) <= attackRange)
        {
            enemyHealth = Mathf.Max(0f, enemyHealth - attackDamage);
            enemyFlashEndTime = Time.unscaledTime + flashDuration;
            enemyKnockbackVel = facing * (knockbackDistance * 10f);

            Vector3 impactPos = enemyTransform.position + new Vector3(-facing * 0.25f, 0.2f, -0.4f);
            SpawnBurst(impactPos, new Color(1f, 0.9f, 0.35f), 10, 4.6f, 0.14f);
            SpawnFloatingText(enemyTransform.position + Vector3.up * 1.15f, $"-{attackDamage:0}", new Color(1f, 0.92f, 0.3f));

            if (enemyHealth <= 0f)
            {
                enemyDead = true;
                enemyWindupEndTime = -1f;
                enemyRespawnAt = infiniteScroll ? Time.time + 1.6f : -1f;
                SetEnemyTint(true, new Color(0.3f, 0.3f, 0.3f));
                enemyTransform.localScale = new Vector3(1.1f, 0.35f, 1f);
                enemyTransform.position = new Vector3(enemyTransform.position.x, groundY + 0.2f, -1f);
                TriggerHitstop(hitstopDuration * 1.6f);
                AddShake(0.28f);
                SpawnBurst(enemyTransform.position + Vector3.up * 0.3f, new Color(1f, 0.45f, 0.25f), 18, 6.2f, 0.2f);
            }
            else
            {
                TriggerHitstop(hitstopDuration);
                AddShake(0.14f);
            }
        }
    }

    private void UpdateEnemy()
    {
        if (player == null || player.IsDead || enemyTransform == null)
        {
            return;
        }

        if (enemyDead)
        {
            if (infiniteScroll && enemyRespawnAt > 0f && Time.time >= enemyRespawnAt)
            {
                float dir = player.transform.localScale.x >= 0f ? 1f : -1f;
                enemyHealth = enemyMaxHealth;
                enemyDead = false;
                enemyRespawnAt = -1f;
                enemyTransform.localScale = Vector3.one;
                enemyTransform.position = new Vector3(player.transform.position.x + dir * enemyRespawnDistance, groundY + 0.9f, -1f);
                SetEnemyTint(false, Color.white);
            }
            return;
        }

        float deltaX = player.transform.position.x - enemyTransform.position.x;
        float absDist = Mathf.Abs(deltaX);

        if (Time.unscaledTime < enemyFlashEndTime)
        {
            SetEnemyTint(true, Color.white);
        }
        else if (enemyWindupEndTime > 0f)
        {
            float pulse = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 42f);
            SetEnemyTint(true, new Color(1f, 0.78f * pulse, 0.18f));
            if (Time.time >= enemyWindupEndTime)
            {
                enemyWindupEndTime = -1f;
                nextEnemyAttackTime = Time.time + enemyCooldown;
                SetEnemyTint(false, Color.white);

                if (absDist <= enemyAttackRange + 0.25f)
                {
                    ResolveEnemyHitOnPlayer(Mathf.Sign(deltaX));
                }
            }
            return;
        }
        else
        {
            SetEnemyTint(false, Color.white);
        }

        if (enemyWindupEndTime > 0f)
        {
            return;
        }

        if (absDist > enemyAttackRange)
        {
            float dir = Mathf.Sign(deltaX);
            float rawX = enemyTransform.position.x + dir * enemyMoveSpeed * Time.deltaTime;
            float nextX = infiniteScroll ? rawX : Mathf.Clamp(rawX, minX, maxX);
            enemyTransform.position = new Vector3(nextX, groundY + 0.9f, -1f);

            Vector3 sc = enemyTransform.localScale;
            sc.x = Mathf.Abs(sc.x) * (dir <= 0f ? 1f : -1f);
            enemyTransform.localScale = sc;
        }
        else if (Time.time >= nextEnemyAttackTime)
        {
            enemyWindupEndTime = Time.time + enemyWindup;
        }
    }

    private void ResolveEnemyHitOnPlayer(float hitDir)
    {
        bool guarded = player.IsGuarding;
        float beforeHp = player.CurrentHealth;
        player.TakeDamage(enemyDamage);
        float dealt = Mathf.Max(0f, beforeHp - player.CurrentHealth);

        Vector3 sparkPos = player.transform.position + new Vector3(-hitDir * 0.3f, 0.2f, -1.4f);
        if (guarded && !player.IsDead)
        {
            playerFlashColor = new Color(0.45f, 0.9f, 1f);
            playerFlashEndTime = Time.unscaledTime + flashDuration;
            playerKnockbackVel = hitDir * (knockbackDistance * 4.5f);
            TriggerHitstop(guardHitstopDuration);
            AddShake(0.11f);
            SpawnBurst(sparkPos, new Color(0.35f, 0.9f, 1f), 12, 5.2f, 0.14f);
            SpawnFloatingText(player.transform.position + Vector3.up * 1.25f, $"GUARD -{dealt:0}", new Color(0.4f, 0.92f, 1f));
        }
        else
        {
            playerFlashColor = new Color(1f, 0.32f, 0.32f);
            playerFlashEndTime = Time.unscaledTime + flashDuration * 1.2f;
            playerKnockbackVel = hitDir * (knockbackDistance * 9f);
            TriggerHitstop(hitstopDuration * 1.2f);
            AddShake(0.22f);
            SpawnBurst(sparkPos, new Color(1f, 0.3f, 0.28f), 12, 4.8f, 0.16f);
            SpawnFloatingText(player.transform.position + Vector3.up * 1.25f, $"-{dealt:0}", new Color(1f, 0.38f, 0.34f));
        }
    }

    private void SpawnBurst(Vector3 origin, Color color, int count, float speed, float size)
    {
        for (int i = 0; i < count; i++)
        {
            GameObject p = new GameObject("JuiceSpark");
            p.transform.position = origin;
            p.transform.localScale = Vector3.one * size;
            p.transform.eulerAngles = new Vector3(0f, 0f, Random.Range(0f, 360f));

            SpriteRenderer sr = p.AddComponent<SpriteRenderer>();
            sr.sprite = squareSprite;
            sr.color = color;
            sr.sortingLayerName = PlayfieldLayer;
            sr.sortingOrder = 28;

            float angle = Random.Range(0f, Mathf.PI * 2f);
            float spd = speed * Random.Range(0.45f, 1.15f);
            Vector3 vel = new Vector3(Mathf.Cos(angle) * spd, Mathf.Sin(angle) * spd + 1.4f, 0f);

            activeParticles.Add(new JuiceParticle
            {
                go = p,
                sr = sr,
                velocity = vel,
                spawnTime = Time.unscaledTime,
                duration = Random.Range(0.18f, 0.34f),
                startScale = size
            });
        }
    }

    private void UpdateParticles()
    {
        float dt = Time.unscaledDeltaTime;
        for (int i = activeParticles.Count - 1; i >= 0; i--)
        {
            JuiceParticle p = activeParticles[i];
            float t = (Time.unscaledTime - p.spawnTime) / p.duration;
            if (t >= 1f || p.go == null)
            {
                if (p.go != null)
                {
                    Destroy(p.go);
                }
                activeParticles.RemoveAt(i);
                continue;
            }

            p.velocity += Vector3.down * (9.5f * dt);
            p.go.transform.position += p.velocity * dt;
            p.go.transform.localScale = Vector3.one * (p.startScale * (1f - t));
            Color c = p.sr.color;
            c.a = 1f - t;
            p.sr.color = c;
            activeParticles[i] = p;
        }
    }

    private void SpawnFloatingText(Vector3 worldPos, string text, Color color)
    {
        floatingTexts.Add(new FloatingText
        {
            worldPos = worldPos,
            text = text,
            color = color,
            spawnTime = Time.unscaledTime,
            duration = 0.65f
        });
    }

    private void UpdateFloatingTexts()
    {
        float dt = Time.unscaledDeltaTime;
        for (int i = floatingTexts.Count - 1; i >= 0; i--)
        {
            FloatingText ft = floatingTexts[i];
            if (Time.unscaledTime - ft.spawnTime >= ft.duration)
            {
                floatingTexts.RemoveAt(i);
                continue;
            }

            ft.worldPos += Vector3.up * (1.25f * dt);
            floatingTexts[i] = ft;
        }
    }

    private void OnRestart(InputAction.CallbackContext context)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void OnGUI()
    {
        GUIStyle style = new GUIStyle(GUI.skin.label) { fontSize = 18 };
        float playerHp = player != null ? player.CurrentHealth : 0f;
        GUI.Label(new Rect(20, 16, 460, 30), $"Player HP: {playerHp:0}   |   Enemy HP: {enemyHealth:0}", style);
        GUI.Label(new Rect(20, 44, 540, 28), "A / D: Move (Infinite)   F: Attack   G (Hold): Guard   R: Restart", style);

        if (mainCam != null)
        {
            GUIStyle popStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 20,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };

            for (int i = 0; i < floatingTexts.Count; i++)
            {
                FloatingText ft = floatingTexts[i];
                float alpha = 1f - Mathf.Clamp01((Time.unscaledTime - ft.spawnTime) / ft.duration);
                Vector3 screen = mainCam.WorldToScreenPoint(ft.worldPos);
                if (screen.z > 0f)
                {
                    Color c = ft.color;
                    c.a = alpha;
                    popStyle.normal.textColor = c;
                    GUI.Label(new Rect(screen.x - 80f, Screen.height - screen.y - 18f, 160f, 36f), ft.text, popStyle);
                }
            }
        }
    }

    private void EnsureCamera()
    {
        mainCam = Camera.main;
        if (mainCam == null)
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            mainCam = camObj.AddComponent<Camera>();
        }

        mainCam.orthographic = true;
        mainCam.orthographicSize = 4.5f;
        mainCam.backgroundColor = new Color(0.06f, 0.08f, 0.16f);
    }

    private void SetupPlayer()
    {
        player = FindFirstObjectByType<PlayerAnimationController>();
        if (player == null)
        {
            GameObject playerObj = new GameObject("Player");
            playerObj.AddComponent<Animator>();
            player = playerObj.AddComponent<PlayerAnimationController>();
        }

        playerMeshes = player.GetComponentsInChildren<MeshRenderer>(true);
        bool has3DMeshes = playerMeshes.Length > 0;
        player.transform.position = new Vector3(-2.5f, groundY + 0.9f, -1f);

        foreach (Renderer r in player.GetComponentsInChildren<Renderer>(true))
        {
            r.sortingLayerName = PlayfieldLayer;
            bool isSword = IsSwordObject(r.transform);
            r.sortingOrder = isSword ? 25 : 20;
        }

        if (has3DMeshes)
        {
            playerBaseColors = new Color[playerMeshes.Length];
            for (int i = 0; i < playerMeshes.Length; i++)
            {
                Material mat = playerMeshes[i].sharedMaterial;
                if (mat != null && mat.HasProperty("_BaseColor"))
                {
                    playerBaseColors[i] = mat.GetColor("_BaseColor");
                }
                else if (mat != null && mat.HasProperty("_Color"))
                {
                    playerBaseColors[i] = mat.GetColor("_Color");
                }
                else
                {
                    playerBaseColors[i] = Color.white;
                }
            }

            player.transform.localScale = Vector3.one;
            foreach (SpriteRenderer sr in player.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (!IsSwordObject(sr.transform))
                {
                    Destroy(sr);
                }
            }
            playerRenderer = null;
            return;
        }

        player.transform.localScale = new Vector3(0.9f, 1.8f, 1f);

        SpriteRenderer rootRenderer = player.GetComponent<SpriteRenderer>();
        if (rootRenderer != null)
        {
            Destroy(rootRenderer);
        }

        Transform visual = player.transform.Find("Visual");
        if (visual == null)
        {
            GameObject visualObj = new GameObject("Visual");
            visualObj.transform.SetParent(player.transform, false);
            visual = visualObj.transform;
        }

        playerRenderer = visual.GetComponent<SpriteRenderer>();
        if (playerRenderer == null)
        {
            playerRenderer = visual.gameObject.AddComponent<SpriteRenderer>();
        }
        if (playerRenderer.sprite == null)
        {
            playerRenderer.sprite = squareSprite;
        }
        playerRenderer.sortingLayerName = PlayfieldLayer;
        playerRenderer.sortingOrder = 20;
    }

    private void SetupEnemy()
    {
        enemyHealth = enemyMaxHealth;
        GameObject existing = GameObject.Find("Enemy");
        if (existing != null && existing.GetComponentsInChildren<SpriteRenderer>(true).Length > 0)
        {
            enemyTransform = existing.transform;
            enemyTransform.position = new Vector3(3f, groundY + 0.9f, -1f);
            enemyRenderers = existing.GetComponentsInChildren<SpriteRenderer>(true);
            enemyBaseColors = new Color[enemyRenderers.Length];
            for (int i = 0; i < enemyRenderers.Length; i++)
            {
                enemyRenderers[i].sortingLayerName = PlayfieldLayer;
                enemyBaseColors[i] = enemyRenderers[i].color;
            }
            return;
        }

        GameObject enemyObj = new GameObject("Enemy");
        enemyTransform = enemyObj.transform;
        enemyTransform.position = new Vector3(3f, groundY + 0.9f, -1f);

        int count = 0;
        var list = new List<SpriteRenderer>();
        Color dark = new Color(0.24f, 0.12f, 0.16f);
        Color red = new Color(0.75f, 0.18f, 0.24f);
        for (int row = 0; row < 10; row++)
        {
            for (int col = 0; col < 10; col++)
            {
                GameObject part = new GameObject($"Part_{count}");
                part.transform.SetParent(enemyTransform, false);
                part.transform.localPosition = new Vector3(-0.45f + col * 0.1f, -0.75f + row * 0.16f, 0f);
                part.transform.localScale = new Vector3(0.095f, 0.15f, 1f);
                SpriteRenderer sr = part.AddComponent<SpriteRenderer>();
                sr.sprite = squareSprite;
                sr.color = (row + col) % 2 == 0 ? red : dark;
                sr.sortingLayerName = PlayfieldLayer;
                sr.sortingOrder = 19;
                list.Add(sr);
                count++;
            }
        }

        enemyRenderers = list.ToArray();
        enemyBaseColors = new Color[enemyRenderers.Length];
        for (int i = 0; i < enemyRenderers.Length; i++)
        {
            enemyBaseColors[i] = enemyRenderers[i].color;
        }
    }

    private static bool IsSwordObject(Transform t)
    {
        while (t != null)
        {
            string n = t.name;
            if (n.IndexOf("Sword", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Weapon", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Blade", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.Contains("칼"))
            {
                return true;
            }
            t = t.parent;
        }
        return false;
    }

    private static Sprite CreateSquareSprite()
    {
        Texture2D tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
    }
}
