using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public interface ISkyInputProvider
{
    Vector2 MoveInput { get; }
    bool BoostHeld { get; }
    bool ActionPressed { get; }
    string ActiveSchemeName { get; }
}

public class SkyPlayerInput : MonoBehaviour, ISkyInputProvider
{
    public enum InputScheme
    {
        Keyboard,
        PointerFollow,
        AutoHybrid
    }

    [Header("입력 방식 선택")]
    [SerializeField] private InputScheme scheme = InputScheme.AutoHybrid;

    [Header("마우스/터치 추적 설정")]
    [SerializeField] private Camera targetCamera;
    [SerializeField] private float pointerDeadZone = 0.15f;
    [SerializeField] private float pointerFullRange = 1.6f;

    [Header("입력 보정")]
    [SerializeField] private float inputSmoothSpeed = 14f;

    public Vector2 MoveInput { get; private set; }
    public bool BoostHeld { get; private set; }
    public bool ActionPressed { get; private set; }
    public string ActiveSchemeName { get; private set; } = "Keyboard";

    private Vector2 rawMove;
    private Vector2 smoothedMove;

    private void Awake()
    {
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }
    }

    private void Update()
    {
        Vector2 keyboardDir = ReadKeyboardDirection();
        bool pointerActive = TryGetPointerScreenPosition(out Vector2 pointerScreenPos);
        Vector2 pointerDir = pointerActive ? ReadPointerDirection(pointerScreenPos) : Vector2.zero;

        switch (scheme)
        {
            case InputScheme.Keyboard:
                rawMove = keyboardDir;
                ActiveSchemeName = "Keyboard";
                break;

            case InputScheme.PointerFollow:
                rawMove = pointerDir;
                ActiveSchemeName = "PointerFollow";
                break;

            case InputScheme.AutoHybrid:
            default:
                if (keyboardDir.sqrMagnitude > 0.001f)
                {
                    rawMove = keyboardDir;
                    ActiveSchemeName = "Keyboard";
                }
                else if (pointerActive)
                {
                    rawMove = pointerDir;
                    ActiveSchemeName = "PointerFollow";
                }
                else
                {
                    rawMove = Vector2.zero;
                }
                break;
        }

        if (rawMove.sqrMagnitude > 1f)
        {
            rawMove.Normalize();
        }

        float t = 1f - Mathf.Exp(-inputSmoothSpeed * Time.deltaTime);
        smoothedMove = Vector2.Lerp(smoothedMove, rawMove, t);
        if (smoothedMove.sqrMagnitude < 0.0001f && rawMove.sqrMagnitude < 0.0001f)
        {
            smoothedMove = Vector2.zero;
        }

        MoveInput = smoothedMove;
        BoostHeld = ReadBoostHeld();
        ActionPressed = ReadActionPressed();
    }

    public void SetInputScheme(InputScheme newScheme)
    {
        scheme = newScheme;
    }

    private static Vector2 ReadKeyboardDirection()
    {
        float x = 0f;
        float y = 0f;

#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) x -= 1f;
            if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) x += 1f;
            if (kb.downArrowKey.isPressed || kb.sKey.isPressed) y -= 1f;
            if (kb.upArrowKey.isPressed || kb.wKey.isPressed) y += 1f;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) x -= 1f;
        if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) x += 1f;
        if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S)) y -= 1f;
        if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W)) y += 1f;
#endif

        return new Vector2(x, y);
    }

    private static bool TryGetPointerScreenPosition(out Vector2 screenPos)
    {
#if ENABLE_INPUT_SYSTEM
        Touchscreen ts = Touchscreen.current;
        if (ts != null && ts.primaryTouch.press.isPressed)
        {
            screenPos = ts.primaryTouch.position.ReadValue();
            return true;
        }

        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.isPressed)
        {
            screenPos = mouse.position.ReadValue();
            return true;
        }

        screenPos = Vector2.zero;
        return false;
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.touchCount > 0)
        {
            screenPos = Input.GetTouch(0).position;
            return true;
        }

        if (Input.GetMouseButton(0))
        {
            screenPos = Input.mousePosition;
            return true;
        }

        screenPos = Vector2.zero;
        return false;
#else
        screenPos = Vector2.zero;
        return false;
#endif
    }

    private static bool ReadBoostHeld()
    {
#if ENABLE_INPUT_SYSTEM
        bool shiftHeld = Keyboard.current != null
            && (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed);
        bool rightMouseHeld = Mouse.current != null && Mouse.current.rightButton.isPressed;
        return shiftHeld || rightMouseHeld;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKey(KeyCode.LeftShift)
            || Input.GetKey(KeyCode.RightShift)
            || Input.GetMouseButton(1);
#else
        return false;
#endif
    }

    private static bool ReadActionPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.Space);
#else
        return false;
#endif
    }

    private Vector2 ReadPointerDirection(Vector2 screenPosition)
    {
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
            if (targetCamera == null)
                return Vector2.zero;
        }

        Vector3 screenPos = new Vector3(
            screenPosition.x,
            screenPosition.y,
            Mathf.Abs(targetCamera.transform.position.z - transform.position.z)
        );
        Vector3 worldPos = targetCamera.ScreenToWorldPoint(screenPos);
        Vector2 delta = new Vector2(worldPos.x - transform.position.x, worldPos.y - transform.position.y);
        float distance = delta.magnitude;

        if (distance <= pointerDeadZone)
            return Vector2.zero;

        float strength = Mathf.InverseLerp(pointerDeadZone, Mathf.Max(pointerDeadZone + 0.01f, pointerFullRange), distance);
        return (delta / distance) * strength;
    }
}
