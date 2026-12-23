using UnityEngine;

[RequireComponent(typeof(MonsterChase2D))]
public class MonsterHealth2D : MonoBehaviour
{
    [Header("Health Settings")]
    [SerializeField] private int maxHp = 40;
    [SerializeField] private float hitFlashDuration = 0.08f;
    [SerializeField] private float knockbackDamping = 10f;

    private int currentHp;
    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Color originalColor = Color.white;
    private float flashTimer;
    private bool isDead;

    private void Awake()
    {
        currentHp = maxHp;
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
        }
    }

    private void Update()
    {
        if (flashTimer > 0f)
        {
            flashTimer -= Time.deltaTime;
            if (flashTimer <= 0f && spriteRenderer != null)
            {
                spriteRenderer.color = originalColor;
            }
        }
    }

    private void FixedUpdate()
    {
        if (rb != null)
        {
            rb.linearVelocity = Vector2.Lerp(rb.linearVelocity, Vector2.zero, knockbackDamping * Time.fixedDeltaTime);
        }
    }

    public bool TakeDamage(int damage, Vector2 knockbackImpulse)
    {
        if (isDead)
        {
            return false;
        }

        currentHp -= Mathf.Max(1, damage);
        MusouVfx2D.SpawnHitSpark(transform.position, knockbackImpulse, new Color(1f, 0.72f, 0.25f, 1f));

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.AddForce(knockbackImpulse, ForceMode2D.Impulse);
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.color = Color.red;
            flashTimer = hitFlashDuration;
        }

        if (currentHp <= 0)
        {
            isDead = true;
            MusouVfx2D.SpawnDeathBurst(transform.position, new Color(1f, 0.35f, 0.25f, 0.95f));
            Destroy(gameObject);
            return true;
        }

        return false;
    }
}
