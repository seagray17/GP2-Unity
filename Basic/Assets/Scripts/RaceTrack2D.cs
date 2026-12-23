using UnityEngine;

public class RaceTrack2D : MonoBehaviour
{
    public RaceTrackData data;

    public float outerRadiusX = 28f;
    public float outerRadiusY = 18f;
    public float innerRadiusX = 18f;
    public float innerRadiusY = 10f;
    public Color asphaltColor = new Color(0.22f, 0.24f, 0.27f, 1f);
    public Color grassColor = new Color(0.18f, 0.45f, 0.22f, 1f);
    public Color startLineColor = Color.white;
    public Vector2 trackCenter = Vector2.zero;

    private int texSize = 256;
    private float startLinePulseSpeed = 2.5f;
    private float pulseTimer = 0f;
    private GameObject startLineObj;
    private SpriteRenderer startLineRenderer;

    void Start()
    {
        if (data != null)
        {
            outerRadiusX = data.outerRadiusX;
            outerRadiusY = data.outerRadiusY;
            innerRadiusX = data.innerRadiusX;
            innerRadiusY = data.innerRadiusY;
            asphaltColor = data.asphaltColor;
            grassColor = data.grassColor;
            startLineColor = data.startLineColor;
            trackCenter = data.trackCenter;
            texSize = Mathf.Max(32, data.textureSize);
            startLinePulseSpeed = data.startLinePulseSpeed;
        }
        else
        {
            trackCenter = Vector2.zero;
        }

        transform.position = new Vector3(trackCenter.x, trackCenter.y, 0f);

        Texture2D trackTex = new Texture2D(texSize, texSize);
        Vector2 half = new Vector2((texSize - 1) * 0.5f, (texSize - 1) * 0.5f);
        float innerRatioX = innerRadiusX / Mathf.Max(outerRadiusX, 0.01f);
        float innerRatioY = innerRadiusY / Mathf.Max(outerRadiusY, 0.01f);

        for (int y = 0; y < texSize; y++)
        {
            float ny = (y - half.y) / half.y;
            for (int x = 0; x < texSize; x++)
            {
                float nx = (x - half.x) / half.x;
                float outerDist = nx * nx + ny * ny;
                float innerDist = (nx / innerRatioX) * (nx / innerRatioX) + (ny / innerRatioY) * (ny / innerRatioY);

                if (outerDist <= 1f && innerDist >= 1f)
                {
                    bool isBorder = outerDist >= 0.94f || innerDist <= 1.09f;
                    trackTex.SetPixel(x, y, isBorder ? Color.white : asphaltColor);
                }
                else if (innerDist < 1f)
                {
                    trackTex.SetPixel(x, y, grassColor);
                }
                else
                {
                    trackTex.SetPixel(x, y, Color.clear);
                }
            }
        }
        trackTex.Apply();

        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr == null)
        {
            sr = gameObject.AddComponent<SpriteRenderer>();
        }
        sr.sprite = Sprite.Create(trackTex, new Rect(0, 0, texSize, texSize), new Vector2(0.5f, 0.5f), texSize * 0.5f);
        sr.sortingOrder = -10;
        transform.localScale = new Vector3(outerRadiusX, outerRadiusY, 1f);

        startLineObj = new GameObject("StartLine");
        startLineObj.transform.SetParent(transform, false);
        float midX = ((outerRadiusX + innerRadiusX) * 0.5f) / outerRadiusX;
        float roadWidth = (outerRadiusX - innerRadiusX) / outerRadiusX;
        startLineObj.transform.localPosition = new Vector3(midX, 0f, -0.5f);
        startLineObj.transform.localScale = new Vector3(roadWidth, 0.04f, 1f);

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
    }

    void Update()
    {
        pulseTimer += Time.deltaTime * startLinePulseSpeed;
        if (startLineRenderer != null)
        {
            float brightness = 0.85f + 0.15f * Mathf.Sin(pulseTimer);
            startLineRenderer.color = new Color(brightness, brightness, brightness, 1f);
        }
    }
}
