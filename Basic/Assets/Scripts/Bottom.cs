using UnityEngine;

public class Bottom : MonoBehaviour
{
    [SerializeField] private float shakeAngle = 3f;
    [SerializeField] private float shakeSpeed = 20f;
    private Quaternion initialLocalRot;

    private void Awake()
    {
        initialLocalRot = transform.localRotation;
    }

    // rotation z 값을 회전시켜서 흔들리는 것으로 표현
    public void Shake(bool isMoving)
    {
        if (isMoving)
        {
            float zAngle = Mathf.Sin(Time.time * shakeSpeed) * shakeAngle;
            transform.localRotation = initialLocalRot * Quaternion.Euler(0f, 0f, zAngle);
        }
        else
        {
            transform.localRotation = Quaternion.Lerp(transform.localRotation, initialLocalRot, Time.deltaTime * 10f);
        }
    }
}
