using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class SlowItem : MonoBehaviour
{
    [SerializeField] private float speedMultiplier = 0.5f; // 속도가 2배 느려짐 (1/2)
    [SerializeField] private float duration = 3f; // 0으로 설정 시 영구 지속

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerController2D player = other.GetComponent<PlayerController2D>();
        if (player != null)
        {
            player.ApplySpeedMultiplier(speedMultiplier, duration);
            Destroy(gameObject);
        }
    }
}
