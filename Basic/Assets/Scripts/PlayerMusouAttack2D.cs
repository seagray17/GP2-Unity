using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerController2D))]
public class PlayerMusouAttack2D : MonoBehaviour
{
    [Header("Input Actions (New Input System)")]
    [SerializeField] private InputAction slashAction;
    [SerializeField] private InputAction musouAction;

    [Header("Normal Wide Slash")]
    [SerializeField] private float slashRange = 2.6f;
    [SerializeField] private int slashDamage = 25;
    [SerializeField] private float slashCooldown = 0.28f;
    [SerializeField] private float knockbackForce = 6.5f;

    [Header("Musou Special (360 Shockwave)")]
    [SerializeField] private float musouRadius = 5.5f;
    [SerializeField] private int musouDamage = 120;
    [SerializeField] private float musouKnockbackForce = 12f;
    [SerializeField] private float maxMusouGauge = 100f;
    [SerializeField] private float gaugePerHit = 4f;
    [SerializeField] private float gaugePerKill = 12f;

    [Header("Impact Feedback (Camera Shake & Hitstop)")]
    [SerializeField] private float slashShakeIntensity = 0.1f;
    [SerializeField] private float slashShakeDuration = 0.08f;
    [SerializeField] private float slashHitstopDuration = 0.028f;
    [SerializeField] private float musouShakeIntensity = 0.34f;
    [SerializeField] private float musouShakeDuration = 0.28f;
    [SerializeField] private float musouHitstopDuration = 0.085f;

    [Header("Target Filter")]
    [SerializeField] private LayerMask enemyLayer = ~0;

    [Header("Debug Visual Flash")]
    [SerializeField] private float flashDuration = 0.14f;

    private float nextSlashTime;
    private float currentMusouGauge;
    private int killCount;
    private float slashFlashTimer;
    private float musouFlashTimer;

    public float CurrentMusouGauge => currentMusouGauge;
    public float MaxMusouGauge => maxMusouGauge;
    public int KillCount => killCount;

    private void Awake()
    {
        if (slashAction == null || slashAction.bindings.Count == 0)
        {
            slashAction = new InputAction(
                name: "Slash",
                type: InputActionType.Button,
                binding: "<Keyboard>/j"
            );
            slashAction.AddBinding("<Mouse>/leftButton");
            slashAction.AddBinding("<Keyboard>/space");
        }

        if (musouAction == null || musouAction.bindings.Count == 0)
        {
            musouAction = new InputAction(
                name: "Musou",
                type: InputActionType.Button,
                binding: "<Keyboard>/k"
            );
            musouAction.AddBinding("<Mouse>/rightButton");
            musouAction.AddBinding("<Keyboard>/e");
        }
    }

    private void OnEnable()
    {
        slashAction.performed += OnSlashPerformed;
        musouAction.performed += OnMusouPerformed;
        slashAction.Enable();
        musouAction.Enable();
    }

    private void OnDisable()
    {
        slashAction.performed -= OnSlashPerformed;
        musouAction.performed -= OnMusouPerformed;
        slashAction.Disable();
        musouAction.Disable();
    }

    private void OnDestroy()
    {
        slashAction?.Dispose();
        musouAction?.Dispose();
    }

    private void Update()
    {
        if (slashFlashTimer > 0f)
        {
            slashFlashTimer -= Time.deltaTime;
        }

        if (musouFlashTimer > 0f)
        {
            musouFlashTimer -= Time.deltaTime;
        }
    }

    private void OnSlashPerformed(InputAction.CallbackContext context)
    {
        if (Time.time < nextSlashTime)
        {
            return;
        }

        nextSlashTime = Time.time + slashCooldown;
        slashFlashTimer = flashDuration;
        MusouVfx2D.SpawnSlashRing(transform.position, slashRange, new Color(1f, 0.85f, 0.2f, 0.95f), flashDuration);
        int hitCount = ExecuteAreaAttack(slashRange, slashDamage, knockbackForce);
        if (hitCount > 0)
        {
            MusouVfx2D.TriggerCameraShake(slashShakeIntensity, slashShakeDuration);
            MusouVfx2D.TriggerHitstop(slashHitstopDuration);
        }
    }

    private void OnMusouPerformed(InputAction.CallbackContext context)
    {
        if (currentMusouGauge < maxMusouGauge)
        {
            return;
        }

        currentMusouGauge = 0f;
        musouFlashTimer = flashDuration * 2f;
        MusouVfx2D.SpawnMusouShockwave(transform.position, musouRadius, new Color(0.2f, 0.92f, 1f, 1f), flashDuration * 2.4f);
        MusouVfx2D.TriggerCameraShake(musouShakeIntensity, musouShakeDuration);
        MusouVfx2D.TriggerHitstop(musouHitstopDuration);
        ExecuteAreaAttack(musouRadius, musouDamage, musouKnockbackForce);
    }

    private int ExecuteAreaAttack(float radius, int damage, float pushForce)
    {
        int hitCount = 0;
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, radius, enemyLayer);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D hit = hits[i];
            if (hit == null || hit.gameObject == gameObject)
            {
                continue;
            }

            MonsterHealth2D health = hit.GetComponentInParent<MonsterHealth2D>();
            if (health == null)
            {
                continue;
            }

            Vector2 direction = ((Vector2)health.transform.position - (Vector2)transform.position).normalized;
            if (direction.sqrMagnitude < 0.001f)
            {
                direction = Vector2.right;
            }

            bool killed = health.TakeDamage(damage, direction * pushForce);
            hitCount++;
            AddGauge(killed ? gaugePerKill : gaugePerHit);
            if (killed)
            {
                killCount++;
            }
        }

        return hitCount;
    }

    private void AddGauge(float amount)
    {
        currentMusouGauge = Mathf.Clamp(currentMusouGauge + amount, 0f, maxMusouGauge);
    }

    private void OnGUI()
    {
        GUI.Box(new Rect(14f, 14f, 230f, 64f), "Musou Status");
        GUI.Label(new Rect(24f, 34f, 210f, 20f), $"KO: {killCount}");
        GUI.Label(
            new Rect(24f, 52f, 210f, 20f),
            $"Musou: {Mathf.FloorToInt(currentMusouGauge)} / {Mathf.FloorToInt(maxMusouGauge)} (K / RightClick)"
        );
    }

    private void OnDrawGizmos()
    {
        if (slashFlashTimer > 0f)
        {
            Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.7f);
            Gizmos.DrawWireSphere(transform.position, slashRange);
        }

        if (musouFlashTimer > 0f)
        {
            Gizmos.color = new Color(0.2f, 0.9f, 1f, 0.9f);
            Gizmos.DrawWireSphere(transform.position, musouRadius);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, slashRange);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, musouRadius);
    }
}
