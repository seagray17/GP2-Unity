using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class Player : MonoBehaviour
{
    [Header("이동 설정")]
    [Tooltip("기본 이동 속도")]
    public float moveSpeed = 5f;
    [Tooltip("true면 2D(X, Y) 이동, false면 3D(X, Z) 이동으로 동작합니다.")]
    public bool is2DMode = true;

    [Header("대쉬 설정")]
    [Tooltip("대쉬 이동 속도")]
    public float dashSpeed = 15f;
    [Tooltip("대쉬 지속 시간 (초)")]
    public float dashDuration = 0.2f;
    [Tooltip("대쉬 재사용 대기시간 (초)")]
    public float dashCooldown = 1f;

    [Header("무작위 Transform 변형 설정")]
    [Tooltip("무작위 Transform 변형 기능 활성화 여부")]
    public bool enableRandomTransform = true;
    [Tooltip("Transform이 무작위로 바뀌는 시간 간격 (초)")]
    public float randomChangeInterval = 0.15f;
    [Tooltip("가만히 있을 때 무작위로 흔들리는 위치 범위")]
    public float idleRandomPositionRange = 0.05f;
    [Tooltip("움직일 때 무작위로 흔들리는 위치 범위")]
    public float moveRandomPositionRange = 0.1f;
    [Tooltip("무작위 회전 각도 범위 (도)")]
    public float randomRotationRange = 15f;
    [Tooltip("무작위 크기 배율 최소값")]
    public float minRandomScale = 0.85f;
    [Tooltip("무작위 크기 배율 최대값")]
    public float maxRandomScale = 1.15f;

    private InputAction moveAction;
    private InputAction dashAction;

    private Vector2 moveInput;
    private Vector3 lastMoveDir = Vector3.right;
    private bool isDashing = false;
    private bool canDash = true;

    private Rigidbody2D rb2D;
    private Rigidbody rb3D;

    private Vector3 baseScale;
    private Quaternion baseRotation;
    private float randomTimer = 0f;

    void Awake()
    {
        rb2D = GetComponent<Rigidbody2D>();
        rb3D = GetComponent<Rigidbody>();

        baseScale = transform.localScale;
        baseRotation = transform.localRotation;

        // New Input System 코드 기반 액션 바인딩
        moveAction = new InputAction("Move", InputActionType.Value);
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");

        dashAction = new InputAction("Dash", InputActionType.Button, "<Keyboard>/q");
        dashAction.performed += OnDashPerformed;
    }

    void OnEnable()
    {
        moveAction.Enable();
        dashAction.Enable();
    }

    void OnDisable()
    {
        moveAction.Disable();
        dashAction.Disable();
    }

    void OnDestroy()
    {
        dashAction.performed -= OnDashPerformed;
        moveAction.Dispose();
        dashAction.Dispose();
    }

    void Update()
    {
        moveInput = moveAction.ReadValue<Vector2>();
        bool isMoving = moveInput.sqrMagnitude > 0.01f;

        if (!isDashing)
        {
            Vector3 currentDir = is2DMode
                ? new Vector3(moveInput.x, moveInput.y, 0f).normalized
                : new Vector3(moveInput.x, 0f, moveInput.y).normalized;

            if (isMoving)
            {
                lastMoveDir = currentDir;
            }

            // Rigidbody가 없는 경우 Transform으로 직접 이동
            if (rb2D == null && rb3D == null)
            {
                transform.position += currentDir * moveSpeed * Time.deltaTime;
            }
        }

        // 가만히 있거나 움직일 때 Transform 무작위 변형 적용
        if (enableRandomTransform)
        {
            ApplyRandomTransform(isMoving);
        }
    }

    private void ApplyRandomTransform(bool isMoving)
    {
        randomTimer += Time.deltaTime;
        if (randomTimer < randomChangeInterval) return;

        randomTimer = 0f;

        // 1. 상태(정지 vs 이동)에 따른 무작위 위치 오프셋
        float posRange = isMoving ? moveRandomPositionRange : idleRandomPositionRange;
        Vector3 randomOffset = is2DMode
            ? new Vector3(Random.Range(-posRange, posRange), Random.Range(-posRange, posRange), 0f)
            : new Vector3(Random.Range(-posRange, posRange), 0f, Random.Range(-posRange, posRange));

        transform.position += randomOffset;

        // 2. 무작위 회전 (2D는 Z축 회전, 3D는 Y축 회전)
        float randomAngle = Random.Range(-randomRotationRange, randomRotationRange);
        transform.localRotation = is2DMode
            ? baseRotation * Quaternion.Euler(0f, 0f, randomAngle)
            : baseRotation * Quaternion.Euler(0f, randomAngle, 0f);

        // 3. 무작위 크기(Scale) 변형
        float randomScaleX = Random.Range(minRandomScale, maxRandomScale);
        float randomScaleY = Random.Range(minRandomScale, maxRandomScale);
        float randomScaleZ = is2DMode ? 1f : Random.Range(minRandomScale, maxRandomScale);

        transform.localScale = new Vector3(
            baseScale.x * randomScaleX,
            baseScale.y * randomScaleY,
            baseScale.z * randomScaleZ
        );
    }

    void FixedUpdate()
    {
        if (isDashing) return;

        if (is2DMode && rb2D != null)
        {
            rb2D.linearVelocity = moveInput.normalized * moveSpeed;
        }
        else if (!is2DMode && rb3D != null)
        {
            Vector3 moveDir = new Vector3(moveInput.x, 0f, moveInput.y).normalized;
            rb3D.linearVelocity = new Vector3(moveDir.x * moveSpeed, rb3D.linearVelocity.y, moveDir.z * moveSpeed);
        }
    }

    private void OnDashPerformed(InputAction.CallbackContext context)
    {
        if (canDash && !isDashing)
        {
            StartCoroutine(DashRoutine());
        }
    }

    private IEnumerator DashRoutine()
    {
        canDash = false;
        isDashing = true;

        float elapsed = 0f;
        while (elapsed < dashDuration)
        {
            if (is2DMode && rb2D != null)
            {
                rb2D.linearVelocity = new Vector2(lastMoveDir.x, lastMoveDir.y) * dashSpeed;
            }
            else if (!is2DMode && rb3D != null)
            {
                rb3D.linearVelocity = new Vector3(lastMoveDir.x * dashSpeed, rb3D.linearVelocity.y, lastMoveDir.z * dashSpeed);
            }
            else
            {
                transform.position += lastMoveDir * dashSpeed * Time.deltaTime;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        isDashing = false;

        yield return new WaitForSeconds(dashCooldown);
        canDash = true;
    }
}
