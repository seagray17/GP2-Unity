using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Animator))]
public class PlayerAnimationController : MonoBehaviour
{
    [Header("Movement & Health")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float maxHealth = 100f;

    [Header("Guard Damage Reduction")]
    [Range(0f, 1f)]
    [SerializeField] private float guardDamageReduction = 0.7f;

    [Header("Animator State Names (Base Layer)")]
    [SerializeField] private string idleState = "Idle";
    [SerializeField] private string walkState = "walk";
    [SerializeField] private string attackState = "Attack";
    [SerializeField] private string hitState = "Hit";
    [SerializeField] private string deathState = "Death";
    [SerializeField] private string guardState = "Guard";

    private Animator animator;
    private InputAction moveAction;
    private InputAction attackAction;
    private InputAction guardAction;

    private float currentHealth;
    private float lockedUntilTime;
    private string currentState;
    private bool isDead;

    public float CurrentHealth => currentHealth;
    public float GuardDamageReduction => guardDamageReduction;
    public bool IsDead => isDead;
    public bool IsGuarding => !isDead && guardAction != null && guardAction.IsPressed();

    private void Awake()
    {
        animator = GetComponent<Animator>();
        animator.applyRootMotion = false;
        currentHealth = maxHealth;

        moveAction = new InputAction(name: "Move", type: InputActionType.Value);
        moveAction.AddCompositeBinding("1DAxis")
            .With("Negative", "<Keyboard>/a")
            .With("Positive", "<Keyboard>/d");

        attackAction = new InputAction(name: "Attack", type: InputActionType.Button, binding: "<Keyboard>/f");
        attackAction.performed += OnAttackPerformed;

        guardAction = new InputAction(name: "Guard", type: InputActionType.Button, binding: "<Keyboard>/g");
    }

    private void OnEnable()
    {
        moveAction?.Enable();
        attackAction?.Enable();
        guardAction?.Enable();
    }

    private void OnDisable()
    {
        moveAction?.Disable();
        attackAction?.Disable();
        guardAction?.Disable();
    }

    private void OnDestroy()
    {
        if (attackAction != null)
        {
            attackAction.performed -= OnAttackPerformed;
            attackAction.Dispose();
        }

        moveAction?.Dispose();
        guardAction?.Dispose();
    }

    private void Start()
    {
        PlayState(idleState, false);
    }

    private void Update()
    {
        if (isDead)
        {
            return;
        }

        if (IsGuarding)
        {
            if (Time.time >= lockedUntilTime)
            {
                PlayState(guardState, false);
            }
            HoldGuardPoseAtEnd();
            return;
        }

        float moveInput = moveAction.ReadValue<float>();
        if (Mathf.Abs(moveInput) > 0.01f)
        {
            transform.position += Vector3.right * (moveInput * moveSpeed * Time.deltaTime);

            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * (moveInput > 0f ? 1f : -1f);
            transform.localScale = scale;
        }

        if (Time.time < lockedUntilTime)
        {
            return;
        }

        string locomotionState = Mathf.Abs(moveInput) > 0.01f ? walkState : idleState;
        PlayState(locomotionState, false);
    }

    private void OnAttackPerformed(InputAction.CallbackContext context)
    {
        if (isDead || IsGuarding || Time.time < lockedUntilTime)
        {
            return;
        }

        PlayLockedState(attackState);
    }

    public void TakeDamage(float damage)
    {
        if (isDead)
        {
            return;
        }

        bool guarded = IsGuarding;
        float incomingDamage = Mathf.Max(0f, damage);
        float finalDamage = guarded
            ? incomingDamage * (1f - Mathf.Clamp01(guardDamageReduction))
            : incomingDamage;

        currentHealth = Mathf.Max(0f, currentHealth - finalDamage);
        if (currentHealth <= 0f)
        {
            isDead = true;
            lockedUntilTime = float.PositiveInfinity;
            PlayState(deathState, true);
            return;
        }

        if (guarded)
        {
            PlayLockedState(guardState);
        }
        else
        {
            PlayLockedState(hitState);
        }
    }

    private void HoldGuardPoseAtEnd()
    {
        if (currentState != guardState || animator == null)
        {
            return;
        }

        AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
        if (info.IsName(guardState) && info.normalizedTime >= 1f)
        {
            animator.Play(guardState, 0, 1f);
        }
    }

    private void PlayLockedState(string stateName)
    {
        PlayState(stateName, true);
        float duration = GetClipLength(stateName);
        lockedUntilTime = Time.time + (duration > 0f ? duration : 0.35f);
    }

    private void PlayState(string stateName, bool forceRestart)
    {
        if (animator == null || animator.runtimeAnimatorController == null || string.IsNullOrEmpty(stateName))
        {
            return;
        }

        if (!forceRestart && currentState == stateName)
        {
            return;
        }

        currentState = stateName;
        animator.Play(stateName, 0, 0f);
    }

    private float GetClipLength(string clipOrStateName)
    {
        if (animator == null || animator.runtimeAnimatorController == null)
        {
            return 0f;
        }

        foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
        {
            if (clip != null && clip.name == clipOrStateName)
            {
                return clip.length;
            }
        }

        return 0f;
    }
}
