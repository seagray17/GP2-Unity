using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SkyLayeredSceneEditor
{
    private const string RootName = "SkyLayeredScene_Root";
    private const string SpriteFolder = "Assets/GeneratedSprites";
    private const string SquarePath = SpriteFolder + "/Square.png";
    private const string SkyGradientPath = SpriteFolder + "/SkyGradient.png";
    private const string CirclePath = SpriteFolder + "/Circle.png";
    private const string TrianglePath = SpriteFolder + "/Triangle.png";
    private const string CapsulePath = SpriteFolder + "/Capsule.png";
    private const string DiamondPath = SpriteFolder + "/Diamond.png";

    private static readonly string[] RequiredSortingLayers =
    {
        "Far Background",
        "Background",
        "Midground",
        "Playfield",
        "Foreground"
    };

    [MenuItem("Tools/Sky Practice/5단계 Sorting Layer 하늘 장면 배치")]
    public static void BuildFiveLayerSkyScene()
    {
        EnsureSortingLayers();

        Sprite square = EnsureSavedSprite(SquarePath, CreateSquareTexture(64), 64f, TextureWrapMode.Clamp);
        Sprite skyGradient = EnsureSavedSprite(SkyGradientPath, CreateSkyGradientTexture(32, 512), 512f, TextureWrapMode.Clamp);
        Sprite circle = EnsureSavedSprite(CirclePath, CreateCircleTexture(128), 128f, TextureWrapMode.Clamp);
        Sprite triangle = EnsureSavedSprite(TrianglePath, CreateTriangleTexture(128), 128f, TextureWrapMode.Clamp);
        Sprite capsule = EnsureSavedSprite(CapsulePath, CreateCapsuleTexture(128), 128f, TextureWrapMode.Clamp);
        Sprite diamond = EnsureSavedSprite(DiamondPath, CreateDiamondTexture(128), 128f, TextureWrapMode.Clamp);

        GameObject existing = GameObject.Find(RootName);
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing);
        }

        GameObject root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Build 5-Layer Sky Scene");

        // 1. Far Background (원경): 끊김 없는 연속 그라데이션 하늘 + 부드러운 지평선 안개 + 아치형 무지개 + 태양
        Transform farBg = CreateGroup("01_FarBackground", root.transform);
        CreateShape("Sky_ContinuousGradient", farBg, skyGradient, Vector3.zero, new Vector3(330f, 12.2f, 1f), Color.white, "Far Background", 0);
        CreateShape("Horizon_SoftGlow", farBg, circle, new Vector3(4.8f, -4.6f, 0f), new Vector3(18f, 5.2f, 1f), new Color(1f, 0.94f, 0.80f, 0.42f), "Far Background", 1);

        CreateRainbow("Rainbow_Arc", farBg, circle, new Vector3(-3.2f, -2.9f, 0f), 1.0f, "Far Background", 2);
        CreateSunWithRays("Sun_Group", farBg, circle, diamond, new Vector3(5.6f, 3.1f, 0f), 1.0f, "Far Background", 10);

        // 2. Background (배경): 원거리 능선(Triangle), 수평 적운 띠, 높은 비행운(Capsule)
        Transform bg = CreateGroup("02_Background", root.transform);
        CreateMountainRidge("DistantRidge_Left", bg, triangle, new Vector3(-5.8f, -4.3f, 0f), new Vector3(7.4f, 3.1f, 1f), HexToColor("#8BB8D0"), "Background", 0);
        CreateMountainRidge("DistantRidge_Center", bg, triangle, new Vector3(0.8f, -4.5f, 0f), new Vector3(8.2f, 2.7f, 1f), HexToColor("#99C4DA"), "Background", 0);
        CreateMountainRidge("DistantRidge_Right", bg, triangle, new Vector3(6.8f, -4.2f, 0f), new Vector3(6.8f, 3.2f, 1f), HexToColor("#84B2CB"), "Background", 0);

        CreateShape("DistantCloudBank_L", bg, capsule, new Vector3(-4.6f, -3.55f, 0f), new Vector3(1.55f, 8.5f, 1f), new Color(0.93f, 0.97f, 1f, 0.88f), "Background", 2, 90f);
        CreateShape("DistantCloudBank_R", bg, capsule, new Vector3(4.2f, -3.65f, 0f), new Vector3(1.65f, 9.2f, 1f), new Color(0.93f, 0.97f, 1f, 0.88f), "Background", 2, 90f);

        CreateContrail("HighContrail", bg, capsule, new Vector3(-2.4f, 3.4f, 0f), 1.0f, "Background", 3);
        CreateLayeredCloud("HighCloud_Left", bg, circle, capsule, new Vector3(-5.0f, 2.4f, 0f), 0.72f, HexToColor("#F0F8FC"), HexToColor("#C9DFEC"), "Background", 4);
        CreateLayeredCloud("HighCloud_Right", bg, circle, capsule, new Vector3(2.3f, 2.1f, 0f), 0.64f, HexToColor("#F0F8FC"), HexToColor("#C9DFEC"), "Background", 4);

        // 3. Midground (중경): 입체 뭉게구름(밑그림자 포함), 멀리 떠 있는 소형 열기구, 새 무리
        Transform mid = CreateGroup("03_Midground", root.transform);
        CreateLayeredCloud("MidCloud_CenterLeft", mid, circle, capsule, new Vector3(-2.3f, 0.85f, 0f), 0.96f, HexToColor("#FFFFFF"), HexToColor("#D2E6F2"), "Midground", 0);
        CreateLayeredCloud("MidCloud_Right", mid, circle, capsule, new Vector3(4.8f, 0.35f, 0f), 0.86f, HexToColor("#FFFFFF"), HexToColor("#D2E6F2"), "Midground", 0);
        CreateStripedBalloon("DistantBalloon", mid, square, circle, triangle, diamond, new Vector3(-5.8f, 0.55f, 0f), 0.45f, "Midground", 3);

        CreateDetailedBird("Bird_1", mid, capsule, triangle, new Vector3(-2.6f, 3.1f, 0f), 0.82f, HexToColor("#354259"), "Midground", 7);
        CreateDetailedBird("Bird_2", mid, capsule, triangle, new Vector3(-1.45f, 2.72f, 0f), 0.68f, HexToColor("#354259"), "Midground", 7);
        CreateDetailedBird("Bird_3", mid, capsule, triangle, new Vector3(-0.55f, 3.2f, 0f), 0.56f, HexToColor("#354259"), "Midground", 7);

        // 4. Playfield (주경/플레이 영역): 줄무늬 열기구(버너 불꽃 포함)와 프로펠러 비행기
        Transform playfield = CreateGroup("04_Playfield", root.transform);
        CreateStripedBalloon("HotAirBalloon", playfield, square, circle, triangle, diamond, new Vector3(-1.35f, -0.25f, 0f), 1.0f, "Playfield", 0);
        CreateAirplane("Airplane", playfield, square, circle, triangle, capsule, diamond, new Vector3(2.85f, -0.35f, 0f), 0.98f, "Playfield", 6);

        // 5. Foreground (전경): 카메라 가장 가까운 큰 구름, 근접 새, 반짝이는 대기 입자(Diamond)
        Transform fg = CreateGroup("05_Foreground", root.transform);
        CreateLayeredCloud("ForeCloud_BottomLeft", fg, circle, capsule, new Vector3(-6.1f, -4.15f, 0f), 1.5f, HexToColor("#F8FCFF"), HexToColor("#C4DDEA"), "Foreground", 0);
        CreateLayeredCloud("ForeCloud_BottomRight", fg, circle, capsule, new Vector3(6.2f, -4.25f, 0f), 1.42f, HexToColor("#F8FCFF"), HexToColor("#C4DDEA"), "Foreground", 0);
        CreateDetailedBird("ForeBird", fg, capsule, triangle, new Vector3(1.1f, 3.35f, 0f), 1.15f, HexToColor("#1B2430"), "Foreground", 3);

        CreateShape("AirSparkle_1", fg, diamond, new Vector3(-3.8f, 1.55f, 0f), new Vector3(0.22f, 0.22f, 1f), HexToColor("#FFFBE6"), "Foreground", 5);
        CreateShape("AirSparkle_2", fg, diamond, new Vector3(0.65f, 1.85f, 0f), new Vector3(0.18f, 0.18f, 1f), HexToColor("#FFFBE6"), "Foreground", 5);
        CreateShape("AirSparkle_3", fg, diamond, new Vector3(4.9f, -1.65f, 0f), new Vector3(0.2f, 0.2f, 1f), HexToColor("#FFFBE6"), "Foreground", 5);

        Selection.activeGameObject = root;
        EditorSceneManager.MarkSceneDirty(root.scene);
    }

    [MenuItem("Tools/Sky Practice/5단계 하늘 장면 삭제")]
    public static void ClearFiveLayerSkyScene()
    {
        GameObject root = GameObject.Find(RootName);
        if (root != null)
        {
            Undo.DestroyObjectImmediate(root);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }
    }

    private static void EnsureSortingLayers()
    {
        Object[] tagManagerAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (tagManagerAssets == null || tagManagerAssets.Length == 0)
            return;

        SerializedObject tagManager = new SerializedObject(tagManagerAssets[0]);
        SerializedProperty sortingLayers = tagManager.FindProperty("m_SortingLayers");
        if (sortingLayers == null || !sortingLayers.isArray)
            return;

        foreach (string layerName in RequiredSortingLayers)
        {
            if (HasSortingLayer(sortingLayers, layerName))
                continue;

            int newIndex = sortingLayers.arraySize;
            sortingLayers.InsertArrayElementAtIndex(newIndex);
            SerializedProperty newLayer = sortingLayers.GetArrayElementAtIndex(newIndex);
            newLayer.FindPropertyRelative("name").stringValue = layerName;
            newLayer.FindPropertyRelative("uniqueID").intValue = GenerateUniqueLayerId(sortingLayers, layerName);
            newLayer.FindPropertyRelative("locked").boolValue = false;
        }

        int targetStart = 0;
        for (int i = 0; i < sortingLayers.arraySize; i++)
        {
            string name = sortingLayers.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue;
            if (name == "Default")
            {
                targetStart = i + 1;
                break;
            }
        }

        for (int offset = 0; offset < RequiredSortingLayers.Length; offset++)
        {
            string desiredName = RequiredSortingLayers[offset];
            int currentIndex = FindSortingLayerIndex(sortingLayers, desiredName);
            int desiredIndex = Mathf.Min(targetStart + offset, sortingLayers.arraySize - 1);
            if (currentIndex >= 0 && currentIndex != desiredIndex)
            {
                sortingLayers.MoveArrayElement(currentIndex, desiredIndex);
            }
        }

        tagManager.ApplyModifiedProperties();
    }

    private static bool HasSortingLayer(SerializedProperty sortingLayers, string layerName)
    {
        return FindSortingLayerIndex(sortingLayers, layerName) >= 0;
    }

    private static int FindSortingLayerIndex(SerializedProperty sortingLayers, string layerName)
    {
        for (int i = 0; i < sortingLayers.arraySize; i++)
        {
            SerializedProperty entry = sortingLayers.GetArrayElementAtIndex(i);
            if (entry.FindPropertyRelative("name").stringValue == layerName)
                return i;
        }
        return -1;
    }

    private static int GenerateUniqueLayerId(SerializedProperty sortingLayers, string seed)
    {
        int candidate = Mathf.Abs(seed.GetHashCode());
        if (candidate == 0) candidate = 1;

        while (true)
        {
            bool exists = false;
            for (int i = 0; i < sortingLayers.arraySize; i++)
            {
                if (sortingLayers.GetArrayElementAtIndex(i).FindPropertyRelative("uniqueID").intValue == candidate)
                {
                    exists = true;
                    break;
                }
            }

            if (!exists)
                return candidate;

            candidate++;
        }
    }

    private static Transform CreateGroup(string name, Transform parent)
    {
        GameObject group = new GameObject(name);
        group.transform.SetParent(parent, false);
        return group.transform;
    }

    private static void CreateSunWithRays(
        string name,
        Transform parent,
        Sprite circle,
        Sprite diamond,
        Vector3 position,
        float scale,
        string sortingLayer,
        int baseOrder)
    {
        Transform group = CreateGroup(name, parent);
        group.localPosition = position;
        group.localScale = Vector3.one * scale;

        CreateShape("Sun_OuterGlow", group, circle, Vector3.zero, new Vector3(4.6f, 4.6f, 1f), new Color(1f, 0.94f, 0.66f, 0.36f), sortingLayer, baseOrder);
        CreateShape("Sun_RayCrossA", group, diamond, Vector3.zero, new Vector3(4.5f, 0.42f, 1f), new Color(1f, 0.96f, 0.72f, 0.45f), sortingLayer, baseOrder + 1, 0f);
        CreateShape("Sun_RayCrossB", group, diamond, Vector3.zero, new Vector3(4.5f, 0.42f, 1f), new Color(1f, 0.96f, 0.72f, 0.45f), sortingLayer, baseOrder + 1, 90f);
        CreateShape("Sun_RayDiagA", group, diamond, Vector3.zero, new Vector3(3.8f, 0.32f, 1f), new Color(1f, 0.96f, 0.72f, 0.38f), sortingLayer, baseOrder + 1, 45f);
        CreateShape("Sun_RayDiagB", group, diamond, Vector3.zero, new Vector3(3.8f, 0.32f, 1f), new Color(1f, 0.96f, 0.72f, 0.38f), sortingLayer, baseOrder + 1, -45f);
        CreateShape("Sun_MidHalo", group, circle, Vector3.zero, new Vector3(2.9f, 2.9f, 1f), new Color(1f, 0.90f, 0.50f, 0.65f), sortingLayer, baseOrder + 2);
        CreateShape("Sun_Core", group, circle, Vector3.zero, new Vector3(2.05f, 2.05f, 1f), HexToColor("#FFD13B"), sortingLayer, baseOrder + 3);
    }

    private static void CreateRainbow(
        string name,
        Transform parent,
        Sprite circle,
        Vector3 position,
        float scale,
        string sortingLayer,
        int baseOrder)
    {
        Transform rainbow = CreateGroup(name, parent);
        rainbow.localPosition = position;
        rainbow.localScale = Vector3.one * scale;

        // 안쪽 원으로 하늘을 덮지 않도록 반투명 고리처럼 쌓아 연속 그라데이션 하늘이 그대로 비치게 함
        string[] bandHex =
        {
            "#F6A5A5",
            "#FBD19E",
            "#FCF0AD",
            "#B7E6B8",
            "#A8D8F5",
            "#C8B8F0"
        };

        float radius = 10.6f;
        for (int i = 0; i < bandHex.Length; i++)
        {
            Color c = HexToColor(bandHex[i]);
            c.a = 0.24f;
            CreateShape($"Band_{i + 1}", rainbow, circle, Vector3.zero, new Vector3(radius, radius, 1f), c, sortingLayer, baseOrder + i);
            radius -= 0.42f;
        }
    }

    private static void CreateMountainRidge(
        string name,
        Transform parent,
        Sprite triangle,
        Vector3 position,
        Vector3 scale,
        Color color,
        string sortingLayer,
        int baseOrder)
    {
        Transform ridge = CreateGroup(name, parent);
        ridge.localPosition = position;

        CreateShape("Peak_Body", ridge, triangle, Vector3.zero, scale, color, sortingLayer, baseOrder);
        CreateShape("Snow_Cap", ridge, triangle, new Vector3(0f, scale.y * 0.33f, 0f), new Vector3(scale.x * 0.34f, scale.y * 0.34f, 1f), HexToColor("#EEF7FC"), sortingLayer, baseOrder + 1);
    }

    private static void CreateContrail(
        string name,
        Transform parent,
        Sprite capsule,
        Vector3 position,
        float scale,
        string sortingLayer,
        int sortingOrder)
    {
        Transform trail = CreateGroup(name, parent);
        trail.localPosition = position;
        trail.localScale = Vector3.one * scale;
        trail.localRotation = Quaternion.Euler(0f, 0f, -8f);

        CreateShape("Trail_Main", trail, capsule, Vector3.zero, new Vector3(0.14f, 4.8f, 1f), new Color(0.96f, 0.98f, 1f, 0.72f), sortingLayer, sortingOrder, 90f);
        CreateShape("Trail_Fade", trail, capsule, new Vector3(-2.8f, 0f, 0f), new Vector3(0.08f, 2.2f, 1f), new Color(0.86f, 0.94f, 0.98f, 0.45f), sortingLayer, sortingOrder, 90f);
    }

    private static void CreateLayeredCloud(
        string name,
        Transform parent,
        Sprite circle,
        Sprite capsule,
        Vector3 position,
        float scale,
        Color topColor,
        Color shadowColor,
        string sortingLayer,
        int baseOrder)
    {
        Transform cloud = CreateGroup(name, parent);
        cloud.localPosition = position;
        cloud.localScale = Vector3.one * scale;

        CreateShape("Base_Shadow", cloud, capsule, new Vector3(0.05f, -0.34f, 0f), new Vector3(0.68f, 3.15f, 1f), shadowColor, sortingLayer, baseOrder, 90f);
        CreateShape("Puff_Left", cloud, circle, new Vector3(-0.92f, -0.05f, 0f), new Vector3(1.42f, 1.18f, 1f), topColor, sortingLayer, baseOrder + 1);
        CreateShape("Puff_Center", cloud, circle, new Vector3(-0.08f, 0.32f, 0f), new Vector3(1.92f, 1.56f, 1f), topColor, sortingLayer, baseOrder + 1);
        CreateShape("Puff_Right", cloud, circle, new Vector3(0.92f, 0.02f, 0f), new Vector3(1.48f, 1.22f, 1f), topColor, sortingLayer, baseOrder + 1);
    }

    private static void CreateStripedBalloon(
        string name,
        Transform parent,
        Sprite square,
        Sprite circle,
        Sprite triangle,
        Sprite diamond,
        Vector3 position,
        float scale,
        string sortingLayer,
        int baseOrder)
    {
        Transform group = CreateGroup(name, parent);
        group.localPosition = position;
        group.localScale = Vector3.one * scale;

        CreateShape("Rope_L", group, square, new Vector3(-0.34f, -1.08f, 0f), new Vector3(0.07f, 1.15f, 1f), HexToColor("#5C4033"), sortingLayer, baseOrder, -8f);
        CreateShape("Rope_R", group, square, new Vector3(0.34f, -1.08f, 0f), new Vector3(0.07f, 1.15f, 1f), HexToColor("#5C4033"), sortingLayer, baseOrder, 8f);

        CreateShape("Burner_FlameOuter", group, diamond, new Vector3(0f, -1.05f, 0f), new Vector3(0.32f, 0.48f, 1f), HexToColor("#FF7B29"), sortingLayer, baseOrder + 1);
        CreateShape("Burner_FlameInner", group, diamond, new Vector3(0f, -1.1f, 0f), new Vector3(0.18f, 0.28f, 1f), HexToColor("#FFF07C"), sortingLayer, baseOrder + 2);

        CreateShape("Basket_Body", group, square, new Vector3(0f, -1.85f, 0f), new Vector3(0.92f, 0.68f, 1f), HexToColor("#8D5524"), sortingLayer, baseOrder + 1);
        CreateShape("Basket_Rim", group, square, new Vector3(0f, -1.5f, 0f), new Vector3(1.02f, 0.14f, 1f), HexToColor("#5C3718"), sortingLayer, baseOrder + 2);

        CreateShape("Envelope_Neck", group, triangle, new Vector3(0f, -0.58f, 0f), new Vector3(1.1f, 0.72f, 1f), HexToColor("#C92A37"), sortingLayer, baseOrder + 2, 180f);
        CreateShape("Envelope_Main", group, circle, new Vector3(0f, 0.56f, 0f), new Vector3(2.62f, 2.86f, 1f), HexToColor("#E63946"), sortingLayer, baseOrder + 3);
        CreateShape("Envelope_StripeMid", group, circle, new Vector3(0f, 0.56f, 0f), new Vector3(1.38f, 2.84f, 1f), HexToColor("#FFD166"), sortingLayer, baseOrder + 4);
        CreateShape("Envelope_CenterBand", group, diamond, new Vector3(0f, 0.56f, 0f), new Vector3(0.62f, 2.68f, 1f), HexToColor("#FFFDF7"), sortingLayer, baseOrder + 5);
    }

    private static void CreateAirplane(
        string name,
        Transform parent,
        Sprite square,
        Sprite circle,
        Sprite triangle,
        Sprite capsule,
        Sprite diamond,
        Vector3 position,
        float scale,
        string sortingLayer,
        int baseOrder)
    {
        Transform plane = CreateGroup(name, parent);
        plane.localPosition = position;
        plane.localScale = Vector3.one * scale;

        Color accent = HexToColor("#1D3557");
        Color body = HexToColor("#F8FAFC");
        Color stripe = HexToColor("#E63946");
        Color window = HexToColor("#56CFE1");

        CreateShape("TailFin", plane, triangle, new Vector3(-1.12f, 0.52f, 0f), new Vector3(0.85f, 0.85f, 1f), accent, sortingLayer, baseOrder, 10f);
        CreateShape("Wing_Top", plane, triangle, new Vector3(-0.18f, 0.62f, 0f), new Vector3(0.95f, 1.15f, 1f), accent, sortingLayer, baseOrder, -16f);
        CreateShape("Wing_Bottom", plane, triangle, new Vector3(-0.18f, -0.62f, 0f), new Vector3(0.95f, 1.15f, 1f), accent, sortingLayer, baseOrder, 196f);

        CreateShape("Fuselage", plane, capsule, Vector3.zero, new Vector3(0.76f, 2.95f, 1f), body, sortingLayer, baseOrder + 1, 90f);
        CreateShape("Body_Stripe", plane, square, new Vector3(-0.08f, -0.08f, 0f), new Vector3(2.25f, 0.1f, 1f), stripe, sortingLayer, baseOrder + 2);

        CreateShape("Cockpit", plane, capsule, new Vector3(0.82f, 0.16f, 0f), new Vector3(0.28f, 0.52f, 1f), window, sortingLayer, baseOrder + 3, 76f);
        CreateShape("Window_1", plane, circle, new Vector3(0.25f, 0.08f, 0f), new Vector3(0.2f, 0.2f, 1f), window, sortingLayer, baseOrder + 3);
        CreateShape("Window_2", plane, circle, new Vector3(-0.18f, 0.08f, 0f), new Vector3(0.2f, 0.2f, 1f), window, sortingLayer, baseOrder + 3);
        CreateShape("Window_3", plane, circle, new Vector3(-0.61f, 0.08f, 0f), new Vector3(0.2f, 0.2f, 1f), window, sortingLayer, baseOrder + 3);

        CreateShape("Prop_Spinner", plane, circle, new Vector3(1.5f, 0f, 0f), new Vector3(0.22f, 0.22f, 1f), stripe, sortingLayer, baseOrder + 3);
        CreateShape("Prop_Blade", plane, diamond, new Vector3(1.54f, 0f, 0f), new Vector3(0.14f, 1.05f, 1f), HexToColor("#CBD5E1"), sortingLayer, baseOrder + 2);
    }

    private static void CreateDetailedBird(
        string name,
        Transform parent,
        Sprite capsule,
        Sprite triangle,
        Vector3 position,
        float scale,
        Color color,
        string sortingLayer,
        int sortingOrder)
    {
        Transform bird = CreateGroup(name, parent);
        bird.localPosition = position;
        bird.localScale = Vector3.one * scale;

        CreateShape("Body", bird, capsule, Vector3.zero, new Vector3(0.14f, 0.34f, 1f), color, sortingLayer, sortingOrder, 90f);
        CreateShape("Wing_L", bird, triangle, new Vector3(-0.24f, 0.14f, 0f), new Vector3(0.56f, 0.24f, 1f), color, sortingLayer, sortingOrder, -26f);
        CreateShape("Wing_R", bird, triangle, new Vector3(0.24f, 0.14f, 0f), new Vector3(0.56f, 0.24f, 1f), color, sortingLayer, sortingOrder, 26f);
    }

    private static GameObject CreateShape(
        string name,
        Transform parent,
        Sprite sprite,
        Vector3 localPosition,
        Vector3 localScale,
        Color color,
        string sortingLayer,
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
        sr.sortingLayerName = sortingLayer;
        sr.sortingOrder = sortingOrder;

        return go;
    }

    private static Color HexToColor(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color color);
        return color;
    }

    private static Texture2D CreateSquareTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[size * size];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = Color.white;
        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    private static Texture2D CreateSkyGradientTexture(int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        Color horizon = HexToColor("#FDEBD0");
        Color lower = HexToColor("#B6E6F7");
        Color mid = HexToColor("#69BCE3");
        Color zenith = HexToColor("#2E86C1");

        Color[] pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            float t = (float)y / (height - 1);
            Color rowColor;
            if (t < 0.24f)
            {
                rowColor = Color.Lerp(horizon, lower, Mathf.SmoothStep(0f, 1f, t / 0.24f));
            }
            else if (t < 0.62f)
            {
                rowColor = Color.Lerp(lower, mid, Mathf.SmoothStep(0f, 1f, (t - 0.24f) / 0.38f));
            }
            else
            {
                rowColor = Color.Lerp(mid, zenith, Mathf.SmoothStep(0f, 1f, (t - 0.62f) / 0.38f));
            }

            for (int x = 0; x < width; x++)
            {
                pixels[y * width + x] = rowColor;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    private static Texture2D CreateCircleTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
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
        return tex;
    }

    private static Texture2D CreateTriangleTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            float v = (float)y / (size - 1);
            float halfWidth = (1f - v) * 0.48f;
            for (int x = 0; x < size; x++)
            {
                float u = Mathf.Abs((float)x / (size - 1) - 0.5f);
                float alpha = Mathf.Clamp01((halfWidth - u) * size * 0.65f + 0.5f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    private static Texture2D CreateCapsuleTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[size * size];
        float radius = size * 0.24f;
        float centerX = (size - 1) * 0.5f;
        float bottomY = radius + size * 0.02f;
        float topY = (size - 1) - radius - size * 0.02f;

        for (int y = 0; y < size; y++)
        {
            float clampedY = Mathf.Clamp(y, bottomY, topY);
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(centerX, clampedY));
                float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    private static Texture2D CreateDiamondTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            float v = Mathf.Abs((float)y / (size - 1) - 0.5f);
            for (int x = 0; x < size; x++)
            {
                float u = Mathf.Abs((float)x / (size - 1) - 0.5f);
                float manhattan = u + v;
                float alpha = Mathf.Clamp01((0.48f - manhattan) * size * 0.65f + 0.5f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    private static Sprite EnsureSavedSprite(string assetPath, Texture2D sourceTex, float pixelsPerUnit, TextureWrapMode wrapMode)
    {
        if (!AssetDatabase.IsValidFolder(SpriteFolder))
        {
            AssetDatabase.CreateFolder("Assets", "GeneratedSprites");
        }

        if (!File.Exists(assetPath))
        {
            byte[] png = sourceTex.EncodeToPNG();
            File.WriteAllBytes(assetPath, png);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        }

        Object.DestroyImmediate(sourceTex);

        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null && (importer.textureType != TextureImporterType.Sprite
            || !Mathf.Approximately(importer.spritePixelsPerUnit, pixelsPerUnit)
            || importer.wrapMode != wrapMode))
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.wrapMode = wrapMode;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }
}
