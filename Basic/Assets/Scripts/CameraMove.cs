using UnityEngine;

public class CameraMove : MonoBehaviour
{
    [Header("추적 대상 설정")]
    [Tooltip("카메라가 중심에 두고 따라다닐 플레이어 Transform")]
    public Transform player;

    [Header("카메라 이동 설정")]
    [Tooltip("플레이어 위치에 도달하는 데 걸리는 대략적인 시간 (초)")]
    public float smoothTime = 0.25f;

    [Tooltip("플레이어 중심으로부터의 추가 거리(X, Y 오프셋)")]
    public Vector2 offset = Vector2.zero;

    private Vector3 currentVelocity = Vector3.zero;
    private float initialZ;

    void Start()
    {
        initialZ = transform.position.z;
    }

    void LateUpdate()
    {
        if (player == null) return;

        // 플레이어의 X, Y 좌표를 목표로 설정하고 카메라의 기존 Z 좌표는 유지
        Vector3 targetPosition = new Vector3(
            player.position.x + offset.x,
            player.position.y + offset.y,
            initialZ
        );

        // 일정 시간(smoothTime)에 걸쳐 부드럽게 목표 위치로 이동
        transform.position = Vector3.SmoothDamp(
            transform.position,
            targetPosition,
            ref currentVelocity,
            smoothTime
        );
    }
}
