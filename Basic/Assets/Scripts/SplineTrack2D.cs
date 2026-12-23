using UnityEngine;
using UnityEngine.InputSystem;

public class SplineTrack2D : MonoBehaviour
{
    public Vector2[] controlPoints = new Vector2[]
    {
        new Vector2(24f, 0f),
        new Vector2(20f, 15f),
        new Vector2(4f, 12f),
        new Vector2(-6f, 20f),
        new Vector2(-24f, 13f),
        new Vector2(-22f, -6f),
        new Vector2(-12f, -18f),
        new Vector2(8f, -14f),
        new Vector2(22f, -12f)
    };

    public int samplesPerSegment = 24;
    public float roadWidth = 9.0f;
    public float borderWidth = 0.65f;
    public Color asphaltColor = new Color(0.22f, 0.24f, 0.27f, 1f);
    public Color borderColor = Color.white;
    public Color startLineColor = Color.white;
    public bool randomizeOnRKey = true;

    public Vector2[] sampledPoints;

    private InputAction regenerateAction;
    private bool needsRebuild = false;
    private MeshFilter roadFilter;
    private MeshRenderer roadRenderer;
    private MeshFilter borderFilter;
    private MeshRenderer borderRenderer;
    private GameObject startLineObj;
    private SpriteRenderer startLineRenderer;
    private float pulseTimer = 0f;

    void Start()
    {
        transform.position = Vector3.zero;
        transform.rotation = Quaternion.identity;
        transform.localScale = Vector3.one;

        GameObject borderObj = new GameObject("SplineBorder");
        borderObj.transform.SetParent(transform, false);
        borderFilter = borderObj.AddComponent<MeshFilter>();
        borderRenderer = borderObj.AddComponent<MeshRenderer>();
        borderRenderer.material = new Material(Shader.Find("Sprites/Default"));
        borderRenderer.sortingOrder = -11;

        GameObject roadObj = new GameObject("SplineRoad");
        roadObj.transform.SetParent(transform, false);
        roadFilter = roadObj.AddComponent<MeshFilter>();
        roadRenderer = roadObj.AddComponent<MeshRenderer>();
        roadRenderer.material = new Material(Shader.Find("Sprites/Default"));
        roadRenderer.sortingOrder = -10;

        startLineObj = new GameObject("SplineStartLine");
        startLineObj.transform.SetParent(transform, false);
        Texture2D lineTex = new Texture2D(16, 4);
        for (int y = 0; y < 4; y++)
        {
            for (int x = 0; x < 16; x++)
            {
                bool checker = ((x + y) % 2) == 0;
                lineTex.SetPixel(x, y, checker ? startLineColor : Color.black);
            }
        }
        lineTex.Apply();
        startLineRenderer = startLineObj.AddComponent<SpriteRenderer>();
        startLineRenderer.sprite = Sprite.Create(lineTex, new Rect(0, 0, 16, 4), new Vector2(0.5f, 0.5f), 16f);
        startLineRenderer.sortingOrder = -5;

        if (randomizeOnRKey)
        {
            regenerateAction = new InputAction("RegenerateSplineTrack", InputActionType.Button);
            regenerateAction.AddBinding("<Keyboard>/r");
            regenerateAction.Enable();
        }

        needsRebuild = true;
    }

    void Update()
    {
        pulseTimer += Time.deltaTime * 2.5f;
        if (startLineRenderer != null)
        {
            float brightness = 0.85f + 0.15f * Mathf.Sin(pulseTimer);
            startLineRenderer.color = new Color(brightness, brightness, brightness, 1f);
        }

        if (regenerateAction != null && regenerateAction.WasPressedThisFrame())
        {
            int count = Random.Range(8, 12);
            controlPoints = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                float angle = (i / (float)count) * Mathf.PI * 2f;
                float wave = Random.Range(0.72f, 1.25f);
                float rx = 22f * wave;
                float ry = 14.5f * wave;
                controlPoints[i] = new Vector2(Mathf.Cos(angle) * rx, Mathf.Sin(angle) * ry);
            }
            roadWidth = Mathf.Max(7.5f, Random.Range(8.0f, 11.5f));
            float shade = Random.Range(0.16f, 0.30f);
            asphaltColor = new Color(shade, shade + 0.02f, shade + 0.04f, 1f);
            needsRebuild = true;
        }

        if (needsRebuild && controlPoints != null && controlPoints.Length >= 4)
        {
            needsRebuild = false;

            int segCount = controlPoints.Length;
            int steps = Mathf.Max(4, samplesPerSegment);
            int total = segCount * steps;
            sampledPoints = new Vector2[total];

            for (int i = 0; i < segCount; i++)
            {
                Vector2 p0 = controlPoints[(i - 1 + segCount) % segCount];
                Vector2 p1 = controlPoints[i];
                Vector2 p2 = controlPoints[(i + 1) % segCount];
                Vector2 p3 = controlPoints[(i + 2) % segCount];

                for (int s = 0; s < steps; s++)
                {
                    float t = s / (float)steps;
                    float t2 = t * t;
                    float t3 = t2 * t;

                    Vector2 point = 0.5f * (
                        (2f * p1) +
                        (-p0 + p2) * t +
                        (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                        (-p0 + 3f * p1 - 3f * p2 + p3) * t3
                    );
                    sampledPoints[i * steps + s] = point;
                }
            }

            float halfRoad = Mathf.Max(7.0f, roadWidth) * 0.5f;
            float halfBorder = halfRoad + borderWidth;

            Vector3[] roadVerts = new Vector3[total * 2];
            Vector3[] borderVerts = new Vector3[total * 2];
            Color[] roadColors = new Color[total * 2];
            Color[] borderColors = new Color[total * 2];
            int[] tris = new int[total * 6];

            for (int i = 0; i < total; i++)
            {
                Vector2 prev = sampledPoints[(i - 1 + total) % total];
                Vector2 next = sampledPoints[(i + 1) % total];
                Vector2 tangent = (next - prev).normalized;
                Vector2 normal = new Vector2(-tangent.y, tangent.x);
                Vector2 p = sampledPoints[i];

                roadVerts[i * 2] = new Vector3(p.x - normal.x * halfRoad, p.y - normal.y * halfRoad, 0f);
                roadVerts[i * 2 + 1] = new Vector3(p.x + normal.x * halfRoad, p.y + normal.y * halfRoad, 0f);
                roadColors[i * 2] = asphaltColor;
                roadColors[i * 2 + 1] = asphaltColor;

                borderVerts[i * 2] = new Vector3(p.x - normal.x * halfBorder, p.y - normal.y * halfBorder, 0f);
                borderVerts[i * 2 + 1] = new Vector3(p.x + normal.x * halfBorder, p.y + normal.y * halfBorder, 0f);
                borderColors[i * 2] = borderColor;
                borderColors[i * 2 + 1] = borderColor;

                int nextI = (i + 1) % total;
                int v0 = i * 2;
                int v1 = i * 2 + 1;
                int v2 = nextI * 2;
                int v3 = nextI * 2 + 1;

                int ti = i * 6;
                tris[ti] = v0;
                tris[ti + 1] = v2;
                tris[ti + 2] = v1;
                tris[ti + 3] = v1;
                tris[ti + 4] = v2;
                tris[ti + 5] = v3;
            }

            Mesh roadMesh = new Mesh();
            roadMesh.vertices = roadVerts;
            roadMesh.colors = roadColors;
            roadMesh.triangles = tris;
            roadMesh.RecalculateBounds();
            roadFilter.mesh = roadMesh;

            Mesh borderMesh = new Mesh();
            borderMesh.vertices = borderVerts;
            borderMesh.colors = borderColors;
            borderMesh.triangles = tris;
            borderMesh.RecalculateBounds();
            borderFilter.mesh = borderMesh;

            if (startLineObj != null && total > 1)
            {
                Vector2 startPos = sampledPoints[0];
                Vector2 startDir = (sampledPoints[1] - sampledPoints[total - 1]).normalized;
                float angleDeg = Mathf.Atan2(startDir.y, startDir.x) * Mathf.Rad2Deg - 90f;
                startLineObj.transform.position = new Vector3(startPos.x, startPos.y, -0.5f);
                startLineObj.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);
                startLineObj.transform.localScale = new Vector3(halfRoad * 2f, 0.8f, 1f);
            }
        }
    }
}
