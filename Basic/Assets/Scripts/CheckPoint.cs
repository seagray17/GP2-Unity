using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class CheckPoint : MonoBehaviour
{
    [SerializeField] private float stopDuration = 2f;
    [SerializeField] private bool triggerOnce = true;

    private bool isTriggered = false;

    private void Awake()
    {
        // 트리거 방식으로 동작하도록 강제 설정
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {
            col.isTrigger = true;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (triggerOnce && isTriggered) return;

        // 충돌한 오브젝트 또는 그 부모에서 Car 컴포넌트를 찾음
        Car car = other.GetComponentInParent<Car>();
        if (car != null)
        {
            isTriggered = true;
            car.StopMovement(stopDuration);
        }
    }
}
