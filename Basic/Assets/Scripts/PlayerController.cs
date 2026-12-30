using System.Collections;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(CombatStats))]
public class PlayerController : MonoBehaviour
{
    [Header("이동 및 아레나")]
    [SerializeField] private float moveSpeed = 7.5f;
    [SerializeField] private float dashSpeed = 20f;
    [SerializeField] private float dashDuration = 0.18f;
    [SerializeField] private float arenaRadius = 11.5f;
    [SerializeField] private Transform castPoint;

    [Header("프리렌 모티프 VFX 프리팹")]
    [SerializeField] private GameObject zoltraakPrefab;
    [SerializeField] private GameObject defenseHexPrefab;
    [SerializeField] private GameObject judradjimCirclePrefab;
    [SerializeField] private GameObject judradjimBoltPrefab;
    [SerializeField] private GameObject flightTrailPrefab;

    [Header("쿨타임(초)")]
    [SerializeField] private float zoltraakCooldown = 0.45f;
    [SerializeField] private float defenseCooldown = 3.5f;
    [SerializeField] private float judradjimCooldown = 6.0f;
    [SerializeField] private float dashCooldown = 1.6f;

    public float ZoltraakCooldown => zoltraakCooldown;
    public float DefenseCooldown => defenseCooldown;
    public float JudradjimCooldown => judradjimCooldown;
    public float DashCooldown => dashCooldown;

    public float ZoltraakRemaining => Mathf.Max(0f, nextZoltraak - Time.time);
    public float DefenseRemaining => Mathf.Max(0f, nextDefense - Time.time);
    public float JudradjimRemaining => Mathf.Max(0f, nextJudradjim - Time.time);
    public float DashRemaining => Mathf.Max(0f, nextDash - Time.time);

    private CombatStats stats;
    private ProceduralCharacterAnim charAnim;
    private Camera mainCam;

    private float nextZoltraak;
    private float nextDefense;
    private float nextJudradjim;
    private float nextDash;
    private bool isDashing;

    private void Awake()
    {
        Time.timeScale = 1f;
        stats = GetComponent<CombatStats>();
        charAnim = GetComponent<ProceduralCharacterAnim>();
        mainCam = Camera.main;

        if (TryGetComponent(out CharacterController cc))
        {
            cc.enabled = false;
        }
    }

    private void Update()
    {
        if (charAnim == null) charAnim = GetComponent<ProceduralCharacterAnim>();

        float dt = Time.unscaledDeltaTime;

        Vector2 move2D = ReadMoveInput();
        Vector3 moveInput = new Vector3(move2D.x, 0f, move2D.y).normalized;

        stats.IsMoving = moveInput.sqrMagnitude > 0.01f;

        if (!isDashing && stats.IsMoving)
        {
            MoveFree(moveInput * (moveSpeed * dt));
        }

        ClampToArena();

        Vector3 aimPoint = GetMouseWorldPoint();
        Vector3 lookDir = aimPoint - transform.position;
        lookDir.y = 0f;
        Vector3 forwardDir = lookDir.sqrMagnitude > 0.001f ? lookDir.normalized : transform.forward;
        transform.rotation = Quaternion.LookRotation(forwardDir, Vector3.up);

        if (IsZoltraakHeld() && Time.time >= nextZoltraak)
        {
            CastZoltraak(forwardDir);
            nextZoltraak = Time.time + zoltraakCooldown;
        }

        if (WasDefensePressed() && Time.time >= nextDefense)
        {
            StartCoroutine(CastDefenseHex());
            nextDefense = Time.time + defenseCooldown;
        }

        if (WasJudradjimPressed() && Time.time >= nextJudradjim)
        {
            StartCoroutine(CastJudradjim(aimPoint));
            nextJudradjim = Time.time + judradjimCooldown;
        }

        if (WasDashPressed() && Time.time >= nextDash)
        {
            Vector3 dashDir = stats.IsMoving ? moveInput : forwardDir;
            StartCoroutine(DashRoutine(dashDir));
            nextDash = Time.time + dashCooldown;
        }
    }

    private void MoveFree(Vector3 delta)
    {
        transform.position += new Vector3(delta.x, 0f, delta.z);
    }

    private void ClampToArena()
    {
        Vector2 flatPos = new Vector2(transform.position.x, transform.position.z);
        if (flatPos.magnitude > arenaRadius)
        {
            flatPos = flatPos.normalized * arenaRadius;
        }
        transform.position = new Vector3(flatPos.x, 1f, flatPos.y);
    }

    private Vector2 ReadMoveInput()
    {
        float x = 0f;
        float y = 0f;

#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) y += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) y -= 1f;
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Mathf.Approximately(x, 0f) && Mathf.Approximately(y, 0f))
        {
            x = Input.GetAxisRaw("Horizontal");
            y = Input.GetAxisRaw("Vertical");
        }
#endif
        return new Vector2(x, y);
    }

    private bool IsZoltraakHeld()
    {
#if ENABLE_INPUT_SYSTEM
        bool keyHeld = Keyboard.current != null && Keyboard.current.jKey.isPressed;
        bool mouseHeld = Mouse.current != null && Mouse.current.leftButton.isPressed;
        if (keyHeld || mouseHeld) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKey(KeyCode.J) || Input.GetMouseButton(0);
#else
        return false;
#endif
    }

    private bool WasDefensePressed()
    {
#if ENABLE_INPUT_SYSTEM
        bool keyDown = Keyboard.current != null && Keyboard.current.kKey.wasPressedThisFrame;
        bool mouseDown = Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
        if (keyDown || mouseDown) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.K) || Input.GetMouseButtonDown(1);
#else
        return false;
#endif
    }

    private bool WasJudradjimPressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && (Keyboard.current.lKey.wasPressedThisFrame || Keyboard.current.eKey.wasPressedThisFrame))
            return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.L) || Input.GetKeyDown(KeyCode.E);
#else
        return false;
#endif
    }

    private bool WasDashPressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.Space);
#else
        return false;
#endif
    }

    private Vector2 ReadMouseScreenPosition()
    {
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null)
            return Mouse.current.position.ReadValue();
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.mousePosition;
#else
        return new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
#endif
    }

    private void CastZoltraak(Vector3 dir)
    {
        if (zoltraakPrefab == null) return;
        Vector3 spawnPos = castPoint != null ? castPoint.position : transform.position + dir;
        GameObject vfx = Instantiate(zoltraakPrefab, spawnPos, Quaternion.LookRotation(dir));
        if (vfx.TryGetComponent(out VfxProjectile proj))
        {
            proj.Init(dir, "Enemy");
        }

        if (charAnim != null) charAnim.TriggerCast(0, 0.22f);
        MoveFree(-dir * 0.14f);
        GameJuice juice = GameJuice.Ensure();
        juice.PunchScale(transform, new Vector3(-0.12f, 0.08f, 0.22f), 0.1f);
        juice.Shake(0.09f, 0.06f);
        juice.SpawnBurst(spawnPos, new Color(0.5f, 0.94f, 1f), 6, 4.2f);
    }

    private IEnumerator CastDefenseHex()
    {
        if (defenseHexPrefab == null) yield break;
        stats.IsShieldActive = true;
        if (charAnim != null) charAnim.TriggerCast(1, 0.35f);

        GameObject shield = Instantiate(
            defenseHexPrefab,
            transform.position + transform.forward * 1.15f,
            transform.rotation,
            transform
        );
        GameJuice juice = GameJuice.Ensure();
        juice.PunchScale(shield.transform, new Vector3(0.32f, 0.32f, 0.32f), 0.16f);
        juice.SpawnBurst(shield.transform.position, new Color(0.45f, 0.9f, 1f), 10, 4.5f);

        yield return new WaitForSeconds(1.4f);
        stats.IsShieldActive = false;
        Destroy(shield);
    }

    private IEnumerator CastJudradjim(Vector3 targetPos)
    {
        if (judradjimCirclePrefab == null || judradjimBoltPrefab == null) yield break;
        if (charAnim != null) charAnim.TriggerCast(1, 0.5f);

        targetPos.y = 0.05f;
        GameObject circle = Instantiate(judradjimCirclePrefab, targetPos, Quaternion.identity);
        GameJuice juice = GameJuice.Ensure();
        juice.PunchScale(circle.transform, new Vector3(0.18f, 0f, 0.18f), 0.2f);

        yield return new WaitForSeconds(0.55f);

        GameObject bolt = Instantiate(judradjimBoltPrefab, targetPos, Quaternion.identity);
        juice.Shake(0.44f, 0.24f);
        juice.SpawnBurst(targetPos + Vector3.up * 0.4f, new Color(0.65f, 0.55f, 1f), 22, 8.8f);

        Collider[] hits = Physics.OverlapSphere(targetPos, 3.2f);
        foreach (Collider hit in hits)
        {
            if (hit.CompareTag("Enemy") && hit.TryGetComponent(out CombatStats enemyStats))
            {
                enemyStats.TakeDamage(28f);
            }
        }

        yield return new WaitForSeconds(0.6f);
        Destroy(circle);
        Destroy(bolt);
    }

    private IEnumerator DashRoutine(Vector3 dir)
    {
        isDashing = true;
        GameJuice juice = GameJuice.Ensure();
        juice.PunchScale(transform, new Vector3(-0.22f, -0.14f, 0.38f), dashDuration);
        juice.SpawnBurst(transform.position, new Color(0.75f, 0.95f, 1f), 9, 4.5f);

        GameObject trail = flightTrailPrefab != null
            ? Instantiate(flightTrailPrefab, transform.position, Quaternion.LookRotation(dir), transform)
            : null;

        float elapsed = 0f;
        while (elapsed < dashDuration)
        {
            MoveFree(dir * (dashSpeed * Time.unscaledDeltaTime));
            ClampToArena();
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        isDashing = false;
        if (trail != null) Destroy(trail, 0.35f);
    }

    private Vector3 GetMouseWorldPoint()
    {
        if (mainCam == null) mainCam = Camera.main;
        if (mainCam == null) return transform.position + transform.forward * 5f;
        Vector2 screenPos = ReadMouseScreenPosition();
        Ray ray = mainCam.ScreenPointToRay(new Vector3(screenPos.x, screenPos.y, 0f));
        Plane ground = new Plane(Vector3.up, Vector3.zero);
        return ground.Raycast(ray, out float enter) ? ray.GetPoint(enter) : transform.position + transform.forward * 5f;
    }
}
