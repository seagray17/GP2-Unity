using UnityEngine;

public class FrontWheel : MonoBehaviour
{
    [SerializeField] private float rotateSpeed = 360f;
    [SerializeField] private float bounceAmount = 0.02f;
    [SerializeField] private float bounceSpeed = 25f;
    private Vector3 initialLocalPos;

    private void Awake()
    {
        initialLocalPos = transform.localPosition;
    }

    public void Shake(bool isMoving, float direction)
    {
        if (isMoving)
        {
            transform.Rotate(0f, 0f, -direction * rotateSpeed * Time.deltaTime);
            float offsetY = Mathf.Abs(Mathf.Cos(Time.time * bounceSpeed)) * bounceAmount;
            transform.localPosition = initialLocalPos + new Vector3(0f, offsetY, 0f);
        }
        else
        {
            transform.localPosition = Vector3.Lerp(transform.localPosition, initialLocalPos, Time.deltaTime * 10f);
        }
    }
}
