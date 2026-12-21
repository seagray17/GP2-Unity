using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class FallingTrap : MonoBehaviour
{
    [Header("낙하 함정 설정")]
    public float fallGravityScale = 4f;
    [Tooltip("체크하면 바닥(Ground)에 닿았을 때 함정이 사라집니다.")]
    public bool destroyOnHit = true;
    [Tooltip("바닥에 닿은 뒤 사라지기까지 걸리는 시간(초)")]
    public float destroyDelayAfterHit = 0.05f;

    private Rigidbody2D rb;
    private bool isTriggered = false;
    private bool hasHitGround = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
    }

    public void ActivateTrap()
    {
        if (isTriggered) return;
        isTriggered = true;
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = fallGravityScale;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            // 바닥에 닿아 사라지는 중이 아닐 때만 플레이어 사망 판정
            if (!hasHitGround)
            {
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.RestartStage();
                }
                else
                {
                    UnityEngine.SceneManagement.SceneManager.LoadScene(
                        UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex
                    );
                }
            }
        }
        else if (destroyOnHit && collision.gameObject.CompareTag("Ground"))
        {
            if (!hasHitGround)
            {
                hasHitGround = true;
                Destroy(gameObject, destroyDelayAfterHit);
            }
        }
    }
}
