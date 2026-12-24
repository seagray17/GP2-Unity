using UnityEngine;

public class ParallaxLayerController : MonoBehaviour
{
    public enum ParallaxMode
    {
        AutoScroll,
        FollowCamera
    }

    [Header("이동 방식")]
    [SerializeField] private ParallaxMode mode = ParallaxMode.AutoScroll;

    [Header("자동 스크롤 설정 (AutoScroll)")]
    [SerializeField] private Vector2 scrollDirection = Vector2.left;
    [SerializeField] private float baseSpeed = 1.6f;

    [Header("카메라 추적 설정 (FollowCamera)")]
    [SerializeField] private Transform targetCamera;

    [Header("화면 밖 반복(Wrap) 범위")]
    [SerializeField] private float wrapHalfWidth = 10.5f;
    [SerializeField] private bool wrapBackgroundBase = false;

    [Header("5단계 레이어 루트 (자동 연결 가능)")]
    [SerializeField] private Transform farBackground;
    [SerializeField] private Transform background;
    [SerializeField] private Transform midground;
    [SerializeField] private Transform playfield;
    [SerializeField] private Transform foreground;

    [Header("거리별 시차 배율 (0 = 정지, 클수록 카메라와 가까움)")]
    [Range(0f, 2f)] [SerializeField] private float farBackgroundFactor = 0.08f;
    [Range(0f, 2f)] [SerializeField] private float backgroundFactor = 0.22f;
    [Range(0f, 2f)] [SerializeField] private float midgroundFactor = 0.48f;
    [Range(0f, 2f)] [SerializeField] private float playfieldFactor = 0.0f;
    [Range(0f, 2f)] [SerializeField] private float foregroundFactor = 1.15f;

    private Vector3 lastCameraPos;

    private void Awake()
    {
        AutoBindLayers();
        if (targetCamera == null && Camera.main != null)
        {
            targetCamera = Camera.main.transform;
        }
    }

    private void Start()
    {
        if (targetCamera != null)
        {
            lastCameraPos = targetCamera.position;
        }
    }

    public void AutoBindLayers()
    {
        if (farBackground == null) farBackground = transform.Find("01_FarBackground");
        if (background == null) background = transform.Find("02_Background");
        if (midground == null) midground = transform.Find("03_Midground");
        if (playfield == null) playfield = transform.Find("04_Playfield");
        if (foreground == null) foreground = transform.Find("05_Foreground");
    }

    private void LateUpdate()
    {
        Vector2 baseDelta = Vector2.zero;

        if (mode == ParallaxMode.AutoScroll)
        {
            Vector2 dir = scrollDirection.sqrMagnitude > 0.0001f ? scrollDirection.normalized : Vector2.left;
            baseDelta = dir * (baseSpeed * Time.deltaTime);
        }
        else if (targetCamera != null)
        {
            Vector3 camDelta = targetCamera.position - lastCameraPos;
            lastCameraPos = targetCamera.position;
            baseDelta = new Vector2(-camDelta.x, -camDelta.y);
        }

        if (baseDelta.sqrMagnitude <= 0.0000001f)
            return;

        MoveLayerChildren(farBackground, baseDelta * farBackgroundFactor);
        MoveLayerChildren(background, baseDelta * backgroundFactor);
        MoveLayerChildren(midground, baseDelta * midgroundFactor);
        MoveLayerChildren(playfield, baseDelta * playfieldFactor);
        MoveLayerChildren(foreground, baseDelta * foregroundFactor);
    }

    private void MoveLayerChildren(Transform layerRoot, Vector2 delta)
    {
        if (layerRoot == null || delta.sqrMagnitude <= 0.0000001f)
            return;

        for (int i = 0; i < layerRoot.childCount; i++)
        {
            Transform item = layerRoot.GetChild(i);

            if (!wrapBackgroundBase && IsFullScreenBase(item.name))
                continue;

            Vector3 pos = item.localPosition;
            pos.x += delta.x;
            pos.y += delta.y;

            if (pos.x < -wrapHalfWidth)
                pos.x += wrapHalfWidth * 2f;
            else if (pos.x > wrapHalfWidth)
                pos.x -= wrapHalfWidth * 2f;

            item.localPosition = pos;
        }
    }

    private static bool IsFullScreenBase(string objectName)
    {
        return objectName == "Sky_Base"
            || objectName == "Sky_HorizonGlow"
            || objectName == "Space_Base"
            || objectName == "MilkyWay_Band"
            || objectName == "MilkyWay_Core";
    }
}
