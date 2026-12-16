using UnityEngine;

public class Coin : MonoBehaviour
{
    [Header("회전 설정")]
    [Tooltip("초당 회전 속도 (도/초)")]
    public Vector3 rotationSpeed = new Vector3(0f, 180f, 0f);

    [Header("크기 변화(펄스) 설정")]
    [Tooltip("크기가 변하는 속도")]
    public float scaleSpeed = 3f;
    [Tooltip("최소 크기 비율 (원래 크기 대비)")]
    public float minScaleRatio = 0.8f;
    [Tooltip("최대 크기 비율 (원래 크기 대비)")]
    public float maxScaleRatio = 1.2f;

    private Vector3 initialScale;

    void Start()
    {
        initialScale = transform.localScale;
    }

    void Update()
    {
        // 1. 계속해서 회전
        transform.Rotate(rotationSpeed * Time.deltaTime);

        // 2. 부드럽게 작아졌다가 커지는 크기 변화 (Sin 파동 활용)
        float t = (Mathf.Sin(Time.time * scaleSpeed) + 1f) * 0.5f;
        float currentRatio = Mathf.Lerp(minScaleRatio, maxScaleRatio, t);
        transform.localScale = initialScale * currentRatio;
    }
}
