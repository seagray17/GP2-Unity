using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class GasterBlasterVfx : MonoBehaviour
{
    [SerializeField] private float telegraphDuration = 0.7f;
    [SerializeField] private float telegraphWidth = 0.14f;
    [SerializeField] private float fireWidth = 1.65f;

    private LineRenderer line;
    private float elapsed;

    private void Awake()
    {
        line = GetComponent<LineRenderer>();
        line.startWidth = telegraphWidth;
        line.endWidth = telegraphWidth;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float width = elapsed < telegraphDuration
            ? telegraphWidth
            : Mathf.Lerp(fireWidth, 0.05f, (elapsed - telegraphDuration) / 0.55f);
        line.startWidth = width;
        line.endWidth = width;
    }
}
