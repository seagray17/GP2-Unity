using UnityEngine;

[RequireComponent(typeof(MonsterChase2D))]
public class MonsterHealth2D : MonoBehaviour
{
    [Header("Health Settings")]
    [SerializeField] private int maxHp = 40;
    [SerializeField] private float hitFlashDuration = 0.08f;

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

    public bool TakeDamage(int damage, Vector2 knockbackImpulse)
    {
        if (isDead)
        {
            return false;
        }

        currentHp -= Mathf.Max(1, damage);

        if (rb != null)
        {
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
            Destroy(gameObject);
            return true;
        }

        return false;
    }
}
