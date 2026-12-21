using UnityEngine;

public class PlatformSnapCamera : MonoBehaviour
{
    [Header("추적 대상")]
    [SerializeField] private Transform target;

    [Header("카메라 오프셋 및 속도")]
    [SerializeField] private Vector2 offset = new Vector2(0f, 1.5f);
    [SerializeField] private float smoothTimeX = 0.12f;
    [SerializeField] private float smoothTimeY = 0.15f;

    [Header("플랫폼 스냅 설정")]
    [Tooltip("체크하면 발판(Ground)에 착지했을 때만 카메라 Y축 높이를 갱신합니다.")]
    [SerializeField] private bool snapOnlyWhenGrounded = true;
    [Tooltip("화면 아래로 추락할 때 카메라가 쫓아갈 최소 Y 높이 한계선")]
    [SerializeField] private float minCameraY = -3f;
    [Tooltip("플레이어가 너무 높이 점프해 화면 밖으로 나갈 경우 예외적으로 따라가는 여유 거리")]
    [SerializeField] private float maxAirborneDiffY = 4f;

    private float targetY;
    private float velocityX;
    private float velocityY;
    private Rigidbody2D targetRb;
    private Collider2D targetCol;

    private void Start()
    {
        if (target != null)
        {
            targetY = target.position.y + offset.y;
            targetRb = target.GetComponent<Rigidbody2D>();
            targetCol = target.GetComponent<Collider2D>();
        }
    }

    private void LateUpdate()
    {
        if (target == null) return;

        // X축: SmoothDamp를 사용해 물리 프레임과 렌더링 프레임 차이로 인한 미세 떨림 제거
        float desiredX = target.position.x + offset.x;
        float smoothedX = Mathf.SmoothDamp(transform.position.x, desiredX, ref velocityX, smoothTimeX);

        // Y축: 플랫폼 스냅 로직
        if (!snapOnlyWhenGrounded)
        {
            targetY = target.position.y + offset.y;
        }
        else
        {
            if (IsTargetGrounded())
            {
                targetY = target.position.y + offset.y;
            }
            else if (target.position.y + offset.y - targetY > maxAirborneDiffY)
            {
                targetY = target.position.y + offset.y - maxAirborneDiffY;
            }
        }

        float clampedTargetY = Mathf.Max(targetY, minCameraY);
        float smoothedY = Mathf.SmoothDamp(transform.position.y, clampedTargetY, ref velocityY, smoothTimeY);

        transform.position = new Vector3(smoothedX, smoothedY, transform.position.z);
    }

    private bool IsTargetGrounded()
    {
        if (targetRb == null || targetCol == null) return false;

        // 수직 속도가 거의 0일 때만 착지 판정
        if (Mathf.Abs(targetRb.linearVelocity.y) <= 0.05f)
        {
            Vector2 boxCenter = new Vector2(targetCol.bounds.center.x, targetCol.bounds.min.y - 0.05f);
            Vector2 boxSize = new Vector2(targetCol.bounds.size.x * 0.8f, 0.12f);

            // OverlapBoxAll을 사용해 Player 자신의 콜라이더에 가려지는 버그 방지
            Collider2D[] hits = Physics2D.OverlapBoxAll(boxCenter, boxSize, 0f);
            foreach (Collider2D hit in hits)
            {
                if (hit != targetCol && hit.CompareTag("Ground"))
                {
                    return true;
                }
            }
        }
        return false;
    }
}
