using UnityEngine;

public class ArenaCameraCenter : MonoBehaviour
{
    [Header("아레나 중앙 정렬 설정")]
    [SerializeField] private Vector3 arenaCenter = Vector3.zero;
    [SerializeField] private float height = 25f;
    [SerializeField] private float backOffset = 10.5f;
    [SerializeField] private float topHudBiasZ = 1.6f;
    [SerializeField] private float fieldOfView = 52f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoAttach()
    {
        Camera cam = Camera.main;
        if (cam == null) cam = FindFirstObjectByType<Camera>();
        if (cam == null) return;

        if (cam.GetComponent<ArenaCameraCenter>() == null)
        {
            cam.gameObject.AddComponent<ArenaCameraCenter>();
        }
    }

    private void Start()
    {
        DetectArenaCenter();
        ApplyCenterAlignment();
    }

    private void OnValidate()
    {
        ApplyCenterAlignment();
    }

    private void DetectArenaCenter()
    {
        GameObject arena = GameObject.Find("ArenaGround");
        if (arena != null)
        {
            arenaCenter = new Vector3(arena.transform.position.x, 0f, arena.transform.position.z);
        }
    }

    [ContextMenu("Apply Center Alignment")]
    public void ApplyCenterAlignment()
    {
        Camera cam = GetComponent<Camera>();
        if (cam != null)
        {
            cam.fieldOfView = fieldOfView;
        }

        Vector3 lookTarget = arenaCenter + new Vector3(0f, 0f, topHudBiasZ);
        transform.position = arenaCenter + new Vector3(0f, height, -backOffset);
        transform.LookAt(lookTarget, Vector3.up);
    }
}
