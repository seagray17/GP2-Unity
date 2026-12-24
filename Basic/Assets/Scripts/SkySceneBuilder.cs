using UnityEngine;

public class SkySceneBuilder : MonoBehaviour
{
    private const string RootName = "SkyScene_Root";

    [SerializeField] private bool buildOnStart = true;

    private static Sprite cachedSquareSprite;
    private static Sprite cachedCircleSprite;

    private void Start()
    {
        if (buildOnStart && GameObject.Find(RootName) == null)
        {
            BuildScene();
        }
    }

    public static GameObject BuildScene()
    {
        GameObject existing = GameObject.Find(RootName);
        if (existing != null)
        {
            if (Application.isPlaying)
                Destroy(existing);
            else
                DestroyImmediate(existing);
        }

        GameObject root = new GameObject(RootName);

        // 0: 하늘 배경
        CreateShape(
            "Sky",
            root.transform,
            GetSquareSprite(),
            new Vector3(0f, 0f, 0f),
            new Vector3(20f, 12f, 1f),
            HexToColor("#7EC8E3"),
            0
        );

        // 1: 태양
        CreateShape(
            "Sun",
            root.transform,
            GetCircleSprite(),
            new Vector3(5.5f, 3.2f, 0f),
            new Vector3(2.2f, 2.2f, 1f),
            HexToColor("#FFE066"),
            1
        );

        // 2: 구름 2덩어리 (각각 Circle 3개 조합)
        CreateCloud("Cloud_Left", root.transform, new Vector3(-4.2f, 2.3f, 0f), 1.0f, 2);
        CreateCloud("Cloud_Right", root.transform, new Vector3(2.4f, 1.4f, 0f), 0.75f, 2);

        // 3~5: 열기구 (줄 -> 바구니 -> 풍선 본체)
        Transform balloonGroup = new GameObject("HotAirBalloon").transform;
        balloonGroup.SetParent(root.transform, false);
        balloonGroup.localPosition = new Vector3(-0.6f, -0.3f, 0f);

        CreateShape(
            "Rope_L",
            balloonGroup,
            GetSquareSprite(),
            new Vector3(-0.35f, -1.1f, 0f),
            new Vector3(0.08f, 1.1f, 1f),
            HexToColor("#5C4033"),
            3
        );

        CreateShape(
            "Rope_R",
            balloonGroup,
            GetSquareSprite(),
            new Vector3(0.35f, -1.1f, 0f),
            new Vector3(0.08f, 1.1f, 1f),
            HexToColor("#5C4033"),
            3
        );

        CreateShape(
            "Basket",
            balloonGroup,
            GetSquareSprite(),
            new Vector3(0f, -1.85f, 0f),
            new Vector3(0.95f, 0.7f, 1f),
            HexToColor("#8D5524"),
            4
        );

        CreateShape(
            "Balloon",
            balloonGroup,
            GetCircleSprite(),
            new Vector3(0f, 0.55f, 0f),
            new Vector3(2.6f, 2.9f, 1f),
            HexToColor("#E63946"),
            5
        );

        // 6~7: 비행기 (날개·꼬리날개 -> 동체·창문)
        CreateAirplane("Airplane", root.transform, new Vector3(3.4f, -0.6f, 0f), 0.95f, 6);

        // 8: 새 2마리 (날개 2개를 V자로 기울여 배치)
        CreateBird("Bird_1", root.transform, new Vector3(-2.4f, 3.3f, 0f), 0.85f, 8);
        CreateBird("Bird_2", root.transform, new Vector3(-1.3f, 2.9f, 0f), 0.65f, 8);

        return root;
    }

    private static void CreateCloud(string name, Transform parent, Vector3 position, float scale, int sortingOrder)
    {
        Transform cloud = new GameObject(name).transform;
        cloud.SetParent(parent, false);
        cloud.localPosition = position;
        cloud.localScale = Vector3.one * scale;

        Color white = Color.white;
        CreateShape("Cloud_1", cloud, GetCircleSprite(), new Vector3(-0.9f, -0.1f, 0f), new Vector3(1.5f, 1.2f, 1f), white, sortingOrder);
        CreateShape("Cloud_2", cloud, GetCircleSprite(), new Vector3(0f, 0.25f, 0f), new Vector3(1.9f, 1.5f, 1f), white, sortingOrder);
        CreateShape("Cloud_3", cloud, GetCircleSprite(), new Vector3(0.95f, -0.1f, 0f), new Vector3(1.45f, 1.15f, 1f), white, sortingOrder);
    }

    private static void CreateAirplane(string name, Transform parent, Vector3 position, float scale, int baseOrder)
    {
        Transform plane = new GameObject(name).transform;
        plane.SetParent(parent, false);
        plane.localPosition = position;
        plane.localScale = Vector3.one * scale;

        Color wingColor = HexToColor("#1D3557");
        Color bodyColor = HexToColor("#F1FAEE");
        Color windowColor = HexToColor("#457B9D");

        // 날개와 꼬리날개 (동체 뒤)
        CreateShape("TailFin", plane, GetSquareSprite(), new Vector3(-1.15f, 0.42f, 0f), new Vector3(0.45f, 0.6f, 1f), wingColor, baseOrder, 18f);
        CreateShape("Wing_Top", plane, GetSquareSprite(), new Vector3(-0.1f, 0.45f, 0f), new Vector3(0.65f, 0.9f, 1f), wingColor, baseOrder, -22f);
        CreateShape("Wing_Bottom", plane, GetSquareSprite(), new Vector3(-0.1f, -0.45f, 0f), new Vector3(0.65f, 0.9f, 1f), wingColor, baseOrder, 22f);

        // 동체와 기수 (날개 앞)
        CreateShape("Body", plane, GetSquareSprite(), new Vector3(0f, 0f, 0f), new Vector3(2.4f, 0.55f, 1f), bodyColor, baseOrder + 1);
        CreateShape("Nose", plane, GetCircleSprite(), new Vector3(1.2f, 0f, 0f), new Vector3(0.55f, 0.55f, 1f), bodyColor, baseOrder + 1);

        // 창문 (동체 앞)
        CreateShape("Window_1", plane, GetCircleSprite(), new Vector3(0.55f, 0.05f, 0f), new Vector3(0.2f, 0.2f, 1f), windowColor, baseOrder + 2);
        CreateShape("Window_2", plane, GetCircleSprite(), new Vector3(0.1f, 0.05f, 0f), new Vector3(0.2f, 0.2f, 1f), windowColor, baseOrder + 2);
        CreateShape("Window_3", plane, GetCircleSprite(), new Vector3(-0.35f, 0.05f, 0f), new Vector3(0.2f, 0.2f, 1f), windowColor, baseOrder + 2);
    }

    private static void CreateBird(string name, Transform parent, Vector3 position, float scale, int sortingOrder)
    {
        Transform bird = new GameObject(name).transform;
        bird.SetParent(parent, false);
        bird.localPosition = position;
        bird.localScale = Vector3.one * scale;

        Color birdColor = HexToColor("#2B2D42");
        CreateShape("Wing_L", bird, GetSquareSprite(), new Vector3(-0.26f, 0.08f, 0f), new Vector3(0.6f, 0.1f, 1f), birdColor, sortingOrder, -28f);
        CreateShape("Wing_R", bird, GetSquareSprite(), new Vector3(0.26f, 0.08f, 0f), new Vector3(0.6f, 0.1f, 1f), birdColor, sortingOrder, 28f);
    }

    private static GameObject CreateShape(
        string name,
        Transform parent,
        Sprite sprite,
        Vector3 localPosition,
        Vector3 localScale,
        Color color,
        int sortingOrder,
        float zRotation = 0f)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localRotation = Quaternion.Euler(0f, 0f, zRotation);
        go.transform.localScale = localScale;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingLayerName = "Default";
        sr.sortingOrder = sortingOrder;

        return go;
    }

    private static Color HexToColor(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color color);
        return color;
    }

    public static Sprite GetSquareSprite()
    {
        if (cachedSquareSprite != null) return cachedSquareSprite;

        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.name = "ProceduralSquare";

        Color[] pixels = new Color[size * size];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = Color.white;

        tex.SetPixels(pixels);
        tex.Apply();

        cachedSquareSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        cachedSquareSprite.name = "ProceduralSquareSprite";
        return cachedSquareSprite;
    }

    public static Sprite GetCircleSprite()
    {
        if (cachedCircleSprite != null) return cachedCircleSprite;

        const int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.name = "ProceduralCircle";

        float center = (size - 1) * 0.5f;
        float radius = size * 0.48f;
        Color[] pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();

        cachedCircleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        cachedCircleSprite.name = "ProceduralCircleSprite";
        return cachedCircleSprite;
    }
}
