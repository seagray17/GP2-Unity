using System;
using UnityEngine;

public class CombatStats : MonoBehaviour
{
    [SerializeField] private float maxHp = 100f;
    public float MaxHp => maxHp;
    public float CurrentHp { get; private set; }
    public bool IsShieldActive { get; set; }
    public bool IsMoving { get; set; }

    public event Action<float, float> OnHpChanged;
    public event Action OnDied;

    private void Awake()
    {
        CurrentHp = maxHp;
    }

    public void TakeDamage(float amount, bool isBlueAttack = false)
    {
        if (CurrentHp <= 0f) return;
        if (isBlueAttack && !IsMoving) return;

        bool blocked = IsShieldActive;
        float finalDamage = blocked ? amount * 0.15f : amount;
        CurrentHp = Mathf.Max(0f, CurrentHp - finalDamage);
        OnHpChanged?.Invoke(CurrentHp, maxHp);

        GameJuice juice = GameJuice.Ensure();
        if (blocked)
        {
            juice.FlashRenderer(gameObject, new Color(0.45f, 0.92f, 1f), 0.08f);
            juice.SpawnBurst(transform.position + Vector3.up * 0.5f, new Color(0.45f, 0.92f, 1f), 8, 5f);
            juice.Shake(0.14f, 0.08f);
        }
        else
        {
            juice.FlashRenderer(gameObject, Color.white, 0.09f);
            juice.PunchScale(transform, new Vector3(0.28f, -0.22f, 0.28f), 0.14f);
            juice.SpawnBurst(transform.position + Vector3.up * 0.5f, CompareTag("Enemy") ? new Color(0.55f, 0.92f, 1f) : new Color(1f, 0.35f, 0.4f), 12, 6.5f);
            juice.Hitstop(amount >= 20f ? 0.055f : 0.028f);
            juice.Shake(amount >= 20f ? 0.38f : 0.2f, amount >= 20f ? 0.16f : 0.1f);
        }

        if (CurrentHp <= 0f)
        {
            juice.Hitstop(0.12f);
            juice.Shake(0.55f, 0.32f);
            juice.SpawnBurst(transform.position + Vector3.up * 0.6f, Color.white, 28, 9.5f);
            OnDied?.Invoke();
        }
    }
}
