using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class PlayerJuice : MonoBehaviour
{
    [Header("스쿼시 & 스트레치 (신축 탄성)")]
    [SerializeField] private Vector3 jumpStretchScale = new Vector3(0.75f, 1.32f, 1f);
    [SerializeField] private Vector3 landSquashScale = new Vector3(1.32f, 0.72f, 1f);
    [SerializeField] private float scaleReturnSpeed = 14f;

    [Header("이동 기울기 (Tilt)")]
    [SerializeField] private float maxTiltAngle = 8f;
    [SerializeField] private float tiltSpeed = 12f;

    [Header("이동 잔상 트레일")]
    [SerializeField] private bool enableTrail = true;

    private Rigidbody2D rb;
    private Collider2D col;
    private Vector3 originalScale;
    private Vector3 targetVisualScale;
    private bool wasGrounded;
    private float prevVelocityY;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        originalScale = transform.localScale;
        targetVisualScale = originalScale;

        if (enableTrail && GetComponent<TrailRenderer>() == null)
        {
            TrailRenderer trail = gameObject.AddComponent<TrailRenderer>();
            trail.time = 0.14f;
            trail.startWidth = 0.85f;
            trail.endWidth = 0.05f;
            trail.numCapVertices = 2;

            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null) trail.material = new Material(shader);

            Gradient grad = new Gradient();
            grad.SetKeys(
                new GradientColorKey[] {
                    new GradientColorKey(new Color(0.35f, 0.65f, 1f), 0f),
                    new GradientColorKey(new Color(0.35f, 0.65f, 1f), 1f)
                },
                new GradientAlphaKey[] {
                    new GradientAlphaKey(0.45f, 0f),
                    new GradientAlphaKey(0f, 1f)
                }
            );
            trail.colorGradient = grad;
            trail.sortingOrder = -1;
        }
    }

    private void Update()
    {
        bool isGrounded = CheckGrounded();

        // 점프 도약 순간 감지
        if (wasGrounded && !isGrounded && rb.linearVelocity.y > 1.5f)
        {
            transform.localScale = new Vector3(
                originalScale.x * jumpStretchScale.x,
                originalScale.y * jumpStretchScale.y,
                originalScale.z
            );
            if (GameJuiceManager.Instance != null)
            {
                GameJuiceManager.Instance.PlayJumpEffect(transform.position);
            }
        }

        // 착지 순간 감지
        if (!wasGrounded && isGrounded && prevVelocityY < -1.5f)
        {
            transform.localScale = new Vector3(
                originalScale.x * landSquashScale.x,
                originalScale.y * landSquashScale.y,
                originalScale.z
            );
            if (GameJuiceManager.Instance != null)
            {
                GameJuiceManager.Instance.PlayLandEffect(transform.position);
            }
        }

        // 원래 크기로 부드럽게 탄성 복원
        transform.localScale = Vector3.Lerp(transform.localScale, originalScale, scaleReturnSpeed * Time.deltaTime);

        // 좌우 이동 속도에 따른 미세 기울기
        float targetAngle = -rb.linearVelocity.x * (maxTiltAngle / 6f);
        Quaternion targetRot = Quaternion.Euler(0f, 0f, targetAngle);
        transform.rotation = Quaternion.Lerp(transform.rotation, targetRot, tiltSpeed * Time.deltaTime);

        wasGrounded = isGrounded;
        prevVelocityY = rb.linearVelocity.y;
    }

    private bool CheckGrounded()
    {
        if (col == null) return false;
        Vector2 boxCenter = new Vector2(col.bounds.center.x, col.bounds.min.y - 0.05f);
        Vector2 boxSize = new Vector2(col.bounds.size.x * 0.8f, 0.12f);
        Collider2D[] hits = Physics2D.OverlapBoxAll(boxCenter, boxSize, 0f);
        foreach (Collider2D hit in hits)
        {
            if (hit != col && hit.CompareTag("Ground"))
            {
                return true;
            }
        }
        return false;
    }
}
