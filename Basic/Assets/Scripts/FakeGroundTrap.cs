using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class FakeGroundTrap : MonoBehaviour
{
    [Header("유령(가짜) 발판 설정")]
    [Tooltip("발판에 닿은 뒤 점프할 수 있도록 버텨주는 유예 시간(초)")]
    public float disappearDelay = 0.25f;
    [Tooltip("사라지기 직전에 반투명하게 깜빡이는 경고 효과 사용 여부")]
    public bool blinkBeforeDisappear = true;

    private bool isTriggered = false;
    private SpriteRenderer spriteRenderer;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!isTriggered && collision.gameObject.CompareTag("Player"))
        {
            // 플레이어가 발판 위쪽에서 밟았을 때만 작동
            if (collision.contacts.Length > 0 && collision.contacts[0].normal.y <= -0.5f)
            {
                isTriggered = true;
                StartCoroutine(DisappearRoutine());
            }
        }
    }

    private IEnumerator DisappearRoutine()
    {
        if (blinkBeforeDisappear && spriteRenderer != null)
        {
            Color originalColor = spriteRenderer.color;
            Color warningColor = new Color(originalColor.r, originalColor.g, originalColor.b, 0.45f);

            float elapsed = 0f;
            float interval = 0.05f;
            bool toggle = false;

            while (elapsed < disappearDelay)
            {
                spriteRenderer.color = toggle ? originalColor : warningColor;
                toggle = !toggle;
                yield return new WaitForSeconds(interval);
                elapsed += interval;
            }
        }
        else
        {
            yield return new WaitForSeconds(disappearDelay);
        }

        Destroy(gameObject);
    }
}
