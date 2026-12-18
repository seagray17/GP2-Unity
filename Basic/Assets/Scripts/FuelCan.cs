using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class FuelCan : MonoBehaviour
{
    [SerializeField] private float fuelAmount = 30f;

    public float FuelAmount => fuelAmount;

    private void Reset()
    {
        SetupTrigger();
    }

    private void Awake()
    {
        SetupTrigger();
    }

    private void SetupTrigger()
    {
        gameObject.tag = "Object";
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {
            col.isTrigger = true;
        }
    }

    // 아이템 쪽에서도 Car와의 트리거 충돌을 감지해 안전하게 처리
    private void OnTriggerEnter2D(Collider2D other)
    {
        Car car = other.GetComponentInParent<Car>();
        if (car != null && gameObject.activeSelf)
        {
            car.AddFuel(fuelAmount);
            Destroy(gameObject);
        }
    }
}
