using UnityEngine;

[RequireComponent(typeof(SkyPlayerInput))]
public class SkyPlayerController : MonoBehaviour
{
    [Header("이동 설정")]
    [SerializeField] private float moveSpeed = 5.5f;
    [SerializeField] private float boostMultiplier = 1.65f;
    [SerializeField] private float maxTiltAngle = 14f;
    [SerializeField] private float tiltSmooth = 10f;

    [Header("화면 이동 제한 (Orthographic Size = 5 기준)")]
    [SerializeField] private float minX = -7.2f;
    [SerializeField] private float maxX = 7.2f;
    [SerializeField] private float minY = -3.8f;
    [SerializeField] private float maxY = 3.8f;

    [Header("대시(Space) 설정")]
    [SerializeField] private float dashDistance = 1.8f;
    [SerializeField] private float dashCooldown = 0.9f;

    private SkyPlayerInput playerInput;
    private float nextDashTime;

    public float CurrentSpeedMultiplier => playerInput != null && playerInput.BoostHeld ? boostMultiplier : 1f;

    private void Awake()
    {
        playerInput = GetComponent<SkyPlayerInput>();
    }

    private void Update()
    {
        if (playerInput == null)
            return;

        Vector2 moveDir = playerInput.MoveInput;
        float currentSpeed = moveSpeed * CurrentSpeedMultiplier;

        Vector3 pos = transform.localPosition;
        pos.x += moveDir.x * currentSpeed * Time.deltaTime;
        pos.y += moveDir.y * currentSpeed * Time.deltaTime;

        if (playerInput.ActionPressed && Time.time >= nextDashTime)
        {
            Vector2 dashDir = moveDir.sqrMagnitude > 0.01f ? moveDir.normalized : Vector2.right;
            pos.x += dashDir.x * dashDistance;
            pos.y += dashDir.y * dashDistance;
            nextDashTime = Time.time + dashCooldown;
        }

        pos.x = Mathf.Clamp(pos.x, minX, maxX);
        pos.y = Mathf.Clamp(pos.y, minY, maxY);
        transform.localPosition = pos;

        float targetZ = moveDir.y * maxTiltAngle;
        Quaternion targetRot = Quaternion.Euler(0f, 0f, targetZ);
        transform.localRotation = Quaternion.Lerp(transform.localRotation, targetRot, tiltSmooth * Time.deltaTime);
    }
}
