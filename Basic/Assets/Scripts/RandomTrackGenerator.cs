using UnityEngine;
using UnityEngine.InputSystem;

public class RandomTrackGenerator : MonoBehaviour
{
    public RaceTrackData targetTrackData;
    public RaceTrack2D targetTrack;
    public bool randomizeOnStart = true;

    public Vector2 innerRadiusXRange = new Vector2(14f, 22f);
    public Vector2 innerRadiusYRange = new Vector2(8f, 15f);
    public Vector2 roadWidthXRange = new Vector2(8f, 13f);
    public Vector2 roadWidthYRange = new Vector2(7f, 11f);
    public Vector2 pulseSpeedRange = new Vector2(1.5f, 4.5f);

    private bool needsRegenerate = false;
    private InputAction regenerateAction;

    void Start()
    {
        if (targetTrack == null)
        {
            targetTrack = GetComponent<RaceTrack2D>();
        }
        if (targetTrack == null)
        {
            targetTrack = Object.FindObjectOfType<RaceTrack2D>();
        }

        if (targetTrackData == null)
        {
            targetTrackData = ScriptableObject.CreateInstance<RaceTrackData>();
        }

        regenerateAction = new InputAction("RegenerateTrack", InputActionType.Button);
        regenerateAction.AddBinding("<Keyboard>/r");
        regenerateAction.Enable();

        needsRegenerate = randomizeOnStart;
    }

    void Update()
    {
        if (regenerateAction != null && regenerateAction.WasPressedThisFrame())
        {
            needsRegenerate = true;
        }

        if (needsRegenerate)
        {
            needsRegenerate = false;

            if (targetTrack == null)
            {
                targetTrack = GetComponent<RaceTrack2D>();
            }
            if (targetTrack == null)
            {
                targetTrack = Object.FindObjectOfType<RaceTrack2D>();
            }
            if (targetTrackData == null)
            {
                targetTrackData = ScriptableObject.CreateInstance<RaceTrackData>();
            }

            float innerX = Random.Range(innerRadiusXRange.x, innerRadiusXRange.y);
            float innerY = Random.Range(innerRadiusYRange.x, innerRadiusYRange.y);
            float widthX = Mathf.Max(7.0f, Random.Range(roadWidthXRange.x, roadWidthXRange.y));
            float widthY = Mathf.Max(7.0f, Random.Range(roadWidthYRange.x, roadWidthYRange.y));

            targetTrackData.innerRadiusX = innerX;
            targetTrackData.innerRadiusY = innerY;
            targetTrackData.outerRadiusX = innerX + widthX;
            targetTrackData.outerRadiusY = innerY + widthY;

            float asphaltShade = Random.Range(0.16f, 0.32f);
            targetTrackData.asphaltColor = new Color(asphaltShade, asphaltShade + 0.02f, asphaltShade + 0.04f, 1f);
            targetTrackData.grassColor = Color.HSVToRGB(Random.Range(0.24f, 0.44f), Random.Range(0.45f, 0.72f), Random.Range(0.32f, 0.55f));
            targetTrackData.startLineColor = Color.HSVToRGB(Random.Range(0f, 1f), Random.Range(0f, 0.35f), 1f);
            targetTrackData.trackCenter = Vector2.zero;
            targetTrackData.textureSize = 256;
            targetTrackData.startLinePulseSpeed = Random.Range(pulseSpeedRange.x, pulseSpeedRange.y);

            if (targetTrack != null)
            {
                targetTrack.data = targetTrackData;
                targetTrack.outerRadiusX = targetTrackData.outerRadiusX;
                targetTrack.outerRadiusY = targetTrackData.outerRadiusY;
                targetTrack.innerRadiusX = targetTrackData.innerRadiusX;
                targetTrack.innerRadiusY = targetTrackData.innerRadiusY;
                targetTrack.asphaltColor = targetTrackData.asphaltColor;
                targetTrack.grassColor = targetTrackData.grassColor;
                targetTrack.startLineColor = targetTrackData.startLineColor;
                targetTrack.trackCenter = targetTrackData.trackCenter;

                int texSize = Mathf.Max(32, targetTrackData.textureSize);
                Texture2D trackTex = new Texture2D(texSize, texSize);
                Vector2 half = new Vector2((texSize - 1) * 0.5f, (texSize - 1) * 0.5f);
                float innerRatioX = targetTrackData.innerRadiusX / Mathf.Max(targetTrackData.outerRadiusX, 0.01f);
                float innerRatioY = targetTrackData.innerRadiusY / Mathf.Max(targetTrackData.outerRadiusY, 0.01f);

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
                            trackTex.SetPixel(x, y, isBorder ? Color.white : targetTrackData.asphaltColor);
                        }
                        else if (innerDist < 1f)
                        {
                            trackTex.SetPixel(x, y, targetTrackData.grassColor);
                        }
                        else
                        {
                            trackTex.SetPixel(x, y, Color.clear);
                        }
                    }
                }
                trackTex.Apply();

                SpriteRenderer sr = targetTrack.GetComponent<SpriteRenderer>();
                if (sr == null)
                {
                    sr = targetTrack.gameObject.AddComponent<SpriteRenderer>();
                }
                sr.sprite = Sprite.Create(trackTex, new Rect(0, 0, texSize, texSize), new Vector2(0.5f, 0.5f), texSize * 0.5f);
                sr.sortingOrder = -10;
                targetTrack.transform.position = Vector3.zero;
                targetTrack.transform.localScale = new Vector3(targetTrackData.outerRadiusX, targetTrackData.outerRadiusY, 1f);

                Transform startLine = targetTrack.transform.Find("StartLine");
                if (startLine != null)
                {
                    float midX = ((targetTrackData.outerRadiusX + targetTrackData.innerRadiusX) * 0.5f) / targetTrackData.outerRadiusX;
                    float roadWidth = (targetTrackData.outerRadiusX - targetTrackData.innerRadiusX) / targetTrackData.outerRadiusX;
                    startLine.localPosition = new Vector3(midX, 0f, -0.5f);
                    startLine.localScale = new Vector3(roadWidth, 0.04f, 1f);

                    Texture2D lineTex = new Texture2D(16, 4);
                    for (int y = 0; y < 4; y++)
                    {
                        for (int x = 0; x < 16; x++)
                        {
                            bool checker = ((x + y) % 2) == 0;
                            lineTex.SetPixel(x, y, checker ? targetTrackData.startLineColor : Color.black);
                        }
                    }
                    lineTex.Apply();

                    SpriteRenderer lineSr = startLine.GetComponent<SpriteRenderer>();
                    if (lineSr != null)
                    {
                        lineSr.sprite = Sprite.Create(lineTex, new Rect(0, 0, 16, 4), new Vector2(0.5f, 0.5f), 16f);
                    }
                }
            }
        }

        if (targetTrack != null && targetTrackData != null)
        {
            targetTrack.outerRadiusX = targetTrackData.outerRadiusX;
            targetTrack.outerRadiusY = targetTrackData.outerRadiusY;
            targetTrack.innerRadiusX = targetTrackData.innerRadiusX;
            targetTrack.innerRadiusY = targetTrackData.innerRadiusY;
        }
    }
}
