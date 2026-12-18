using UnityEngine;

public class Window : MonoBehaviour
{
    [SerializeField] private float shakeAmount = 0.02f;
    [SerializeField] private float shakeSpeed = 30f;
    private Vector3 initialLocalPos;

    private void Awake()
    {
        initialLocalPos = transform.localPosition;
    }

    public void Shake(bool isMoving)
    {
        if (isMoving)
        {
            float offsetY = Mathf.Cos(Time.time * shakeSpeed) * shakeAmount;
            transform.localPosition = initialLocalPos + new Vector3(0f, offsetY, 0f);
        }
        else
        {
            transform.localPosition = Vector3.Lerp(transform.localPosition, initialLocalPos, Time.deltaTime * 10f);
        }
    }
}
