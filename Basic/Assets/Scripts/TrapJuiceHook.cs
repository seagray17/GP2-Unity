using UnityEngine;

public class TrapJuiceHook : MonoBehaviour
{
    public enum HookType { FallingPot, TriggerZone, FakeGround, GoalFlag }
    public HookType hookType;

    private bool triggered = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (triggered || !other.CompareTag("Player")) return;

        if (hookType == HookType.TriggerZone)
        {
            triggered = true;
            if (GameJuiceManager.Instance != null)
                GameJuiceManager.Instance.PlayTrapTriggerEffect(transform.position);
        }
        else if (hookType == HookType.GoalFlag)
        {
            triggered = true;
            if (GameJuiceManager.Instance != null)
                GameJuiceManager.Instance.PlayClearEffect(transform.position);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (GameJuiceManager.Instance == null) return;

        if (hookType == HookType.FallingPot)
        {
            if (collision.gameObject.CompareTag("Player"))
            {
                GameJuiceManager.Instance.PlayDeathEffect(collision.transform.position);
            }
            else if (collision.gameObject.CompareTag("Ground") && !triggered)
            {
                triggered = true;
                GameJuiceManager.Instance.PlayTrapCrashEffect(transform.position);
            }
        }
        else if (hookType == HookType.FakeGround)
        {
            if (!triggered && collision.gameObject.CompareTag("Player"))
            {
                if (collision.contacts.Length > 0 && collision.contacts[0].normal.y <= -0.5f)
                {
                    triggered = true;
                    GameJuiceManager.Instance.PlayFakeGroundCrackEffect(transform.position);
                }
            }
        }
    }
}
