using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class Car : MonoBehaviour
{
    [Header("Movement & Jump Settings")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float jumpForce = 7f;

    [Header("Fuel & Score Settings")]
    [SerializeField] private float maxFuel = 100f;
    [SerializeField] private float currentFuel = 100f;
    [SerializeField] private float fuelConsumptionRate = 5f;
    [SerializeField] private int drumCount = 0;

    [Header("Car Parts")]
    [SerializeField] private Top topPart;
    [SerializeField] private Window windowPart;
    [SerializeField] private Bottom bottomPart;
    [SerializeField] private BackWheel backWheelPart;
    [SerializeField] private FrontWheel frontWheelPart;

    private Rigidbody2D rb;
    private InputAction moveAction;
    private InputAction jumpAction;

    private float moveInput;
    private bool canMove = true;
    private bool isGrounded = false;
    private Coroutine stopCoroutine;

    public float CurrentFuel => currentFuel;
    public float MaxFuel => maxFuel;
    public int DrumCount => drumCount;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;

        // 뉴 인풋 시스템 런타임 자동 등록 - 좌우 이동
        moveAction = new InputAction(name: "Move", type: InputActionType.Value);
        moveAction.AddCompositeBinding("1DAxis")
            .With("Negative", "<Keyboard>/a")
            .With("Positive", "<Keyboard>/d")
            .With("Negative", "<Keyboard>/leftArrow")
            .With("Positive", "<Keyboard>/rightArrow");

        // 뉴 인풋 시스템 런타임 자동 등록 - 점프
        jumpAction = new InputAction(name: "Jump", type: InputActionType.Button);
        jumpAction.AddBinding("<Keyboard>/space");
        jumpAction.AddBinding("<Keyboard>/w");
        jumpAction.AddBinding("<Keyboard>/upArrow");

        if (topPart == null) topPart = GetComponentInChildren<Top>();
        if (windowPart == null) windowPart = GetComponentInChildren<Window>();
        if (bottomPart == null) bottomPart = GetComponentInChildren<Bottom>();
        if (backWheelPart == null) backWheelPart = GetComponentInChildren<BackWheel>();
        if (frontWheelPart == null) frontWheelPart = GetComponentInChildren<FrontWheel>();
    }

    private void OnEnable()
    {
        moveAction?.Enable();
        jumpAction?.Enable();
        jumpAction.performed += OnJumpPerformed;
    }

    private void OnDisable()
    {
        jumpAction.performed -= OnJumpPerformed;
        moveAction?.Disable();
        jumpAction?.Disable();
    }

    private void Update()
    {
        bool hasFuel = currentFuel > 0f;
        moveInput = (canMove && hasFuel) ? moveAction.ReadValue<float>() : 0f;

        bool isMoving = canMove && hasFuel && Mathf.Abs(moveInput) > 0.01f;

        if (isMoving)
        {
            currentFuel = Mathf.Max(0f, currentFuel - fuelConsumptionRate * Time.deltaTime);
        }

        if (topPart != null) topPart.Shake(isMoving);
        if (windowPart != null) windowPart.Shake(isMoving);
        if (bottomPart != null) bottomPart.Shake(isMoving);
        if (backWheelPart != null) backWheelPart.Shake(isMoving, moveInput);
        if (frontWheelPart != null) frontWheelPart.Shake(isMoving, moveInput);
    }

    private void FixedUpdate()
    {
        rb.linearVelocity = new Vector2(moveInput * moveSpeed, rb.linearVelocity.y);
    }

    private void OnJumpPerformed(InputAction.CallbackContext context)
    {
        if (canMove && isGrounded && currentFuel > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
            rb.AddForce(Vector2.up * jumpForce, ForceMode2D.Impulse);
            isGrounded = false;
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Ground") || collision.gameObject.CompareTag("Object"))
        {
            foreach (ContactPoint2D contact in collision.contacts)
            {
                if (contact.normal.y > 0.5f)
                {
                    isGrounded = true;
                    break;
                }
            }
        }
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Ground") || collision.gameObject.CompareTag("Object"))
        {
            foreach (ContactPoint2D contact in collision.contacts)
            {
                if (contact.normal.y > 0.5f)
                {
                    isGrounded = true;
                    return;
                }
            }
        }
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Ground") || collision.gameObject.CompareTag("Object"))
        {
            isGrounded = false;
        }
    }

    // 트리거(Trigger) 충돌로 연료통과 드럼통 획득
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Object")) return;

        if (other.TryGetComponent(out FuelCan fuelCan))
        {
            AddFuel(fuelCan.FuelAmount);
            Destroy(other.gameObject);
        }
        else if (other.TryGetComponent(out Drum drum))
        {
            AddDrum(drum.ScoreValue);
            Destroy(other.gameObject);
        }
    }

    public void AddFuel(float amount)
    {
        currentFuel = Mathf.Min(maxFuel, currentFuel + amount);
        Debug.Log($"[트리거 획득] 연료 +{amount} (현재: {currentFuel}/{maxFuel})");
    }

    public void AddDrum(int amount)
    {
        drumCount += amount;
        Debug.Log($"[트리거 획득] 드럼통 +{amount} (총: {drumCount}개)");
    }

    public void StopMovement(float duration)
    {
        if (stopCoroutine != null)
        {
            StopCoroutine(stopCoroutine);
        }
        stopCoroutine = StartCoroutine(StopMovementRoutine(duration));
    }

    private IEnumerator StopMovementRoutine(float duration)
    {
        canMove = false;
        yield return new WaitForSeconds(duration);
        canMove = true;
        stopCoroutine = null;
    }
}
