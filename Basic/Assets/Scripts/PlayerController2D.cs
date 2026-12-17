using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
public class PlayerController2D : MonoBehaviour
{
    [Header("이동 설정")]
    [SerializeField] private float baseMoveSpeed = 5f;
    private float currentSpeedMultiplier = 1f;

    private Rigidbody2D rb;
    private Vector2 moveInput;
    private InputAction moveAction;
    private Coroutine speedRoutine;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;

        // 별도의 InputActionAsset 없이 코드로 즉시 WASD 및 방향키 바인딩 (New Input System)
        moveAction = new InputAction("Move", InputActionType.Value);
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/upArrow")
            .With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow")
            .With("Right", "<Keyboard>/rightArrow");
    }

    private void OnEnable()
    {
        moveAction.Enable();
    }

    private void OnDisable()
    {
        moveAction.Disable();
    }

    private void Update()
    {
        moveInput = moveAction.ReadValue<Vector2>();
    }

    private void FixedUpdate()
    {
        rb.linearVelocity = moveInput * (baseMoveSpeed * currentSpeedMultiplier);
    }

    public void ApplySpeedMultiplier(float multiplier, float duration)
    {
        if (speedRoutine != null)
        {
            StopCoroutine(speedRoutine);
        }
        speedRoutine = StartCoroutine(SpeedModifierRoutine(multiplier, duration));
    }

    private IEnumerator SpeedModifierRoutine(float multiplier, float duration)
    {
        currentSpeedMultiplier = multiplier;
        if (duration > 0f)
        {
            yield return new WaitForSeconds(duration);
            currentSpeedMultiplier = 1f;
        }
        speedRoutine = null;
    }
}
