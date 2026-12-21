using UnityEngine;

public class TrapTriggerZone : MonoBehaviour
{
    [SerializeField] private FallingTrap targetTrap;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player") && targetTrap != null)
        {
            targetTrap.ActivateTrap();
        }
    }
}
