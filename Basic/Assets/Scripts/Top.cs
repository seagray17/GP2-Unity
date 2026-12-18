using UnityEngine;

public class Top : MonoBehaviour
{
    [SerializeField] private float shakeAmount = 0.03f;
    [SerializeField] private float shakeSpeed = 25f;
    private Vector3 initialLocalPos;

    private void Awake()
    {
        initialLocalPos = transform.localPosition;
    }

    public void Shake(bool isMoving)
    {
        if (isMoving)
        {
            float offsetY = Mathf.Sin(Time.time * shakeSpeed) * shakeAmount;
            transform.localPosition = initialLocalPos + new Vector3(0f, offsetY, 0f);
        }
        else
        {
            transform.localPosition = Vector3.Lerp(transform.localPosition, initialLocalPos, Time.deltaTime * 10f);
        }
    }
}
