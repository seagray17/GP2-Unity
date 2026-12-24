using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SpaceLayeredSceneEditor
{
    private const string RootName = "SpaceLayeredScene_Root";
    private const string SpriteFolder = "Assets/GeneratedSprites";
    private const string SquarePath = SpriteFolder + "/Square.png";
    private const string CirclePath = SpriteFolder + "/Circle.png";

    private static readonly string[] RequiredSortingLayers =
    {
        "Far Background",
        "Background",
        "Midground",
        "Playfield",
        "Foreground"
    };

    [MenuItem("Tools/Space Practice/5단계 Sorting Layer 우주 장면 배치")]
    public static void BuildFiveLayerSpaceScene()
    {
        EnsureSortingLayers();

        Sprite square = EnsureSavedSprite(SquarePath, CreateSquareTexture(64), 64f);
        Sprite circle = EnsureSavedSprite(CirclePath, CreateCircleTexture(128), 128f);

        GameObject existing = GameObject.Find(RootName);
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing);
        }

        GameObject root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Build 5-Layer Space Scene");

        // 1. Far Background (원경): 깊은 우주 바탕, 은하수 띠, 먼 별들
        Transform farBg = CreateGroup("01_FarBackground", root.transform);
        CreateShape("Space_Base", farBg, square, new Vector3(0f, 0f, 0f), new Vector3(20f, 12f, 1f), HexToColor("#0B0D1F"), "Far Background", 0);
        CreateShape("MilkyWay_Band", farBg, square, new Vector3(0f, 0.3f, 0f), new Vector3(24f, 3.2f, 1f), HexToColor("#1A1F42"), "Far Background", 1, -18f);
        CreateShape("MilkyWay_Core", farBg, square, new Vector3(0f, 0.3f, 0f), new Vector3(24f, 1.1f, 1f), HexToColor("#283063"), "Far Background", 2, -18f);

        Vector2[] farStars =
        {
            new Vector2(-7.8f, 3.9f), new Vector2(-6.1f, 2.2f), new Vector2(-4.5f, 4.1f),
            new Vector2(-2.9f, -3.5f), new Vector2(-1.4f, 3.7f), new Vector2(0.8f, 4.2f),
            new Vector2(2.6f, 2.8f), new Vector2(4.4f, 3.9f), new Vector2(6.8f, 2.5f),
            new Vector2(7.7f, -1.8f), new Vector2(5.1f, -3.7f), new Vector2(-7.2f, -2.6f)
        };
        for (int i = 0; i < farStars.Length; i++)
        {
            float size = (i % 3 == 0) ? 0.14f : 0.09f;
            CreateShape($"FarStar_{i + 1}", farBg, circle, new Vector3(farStars[i].x, farStars[i].y, 0f), new Vector3(size, size, 1f), HexToColor("#DCE6FF"), "Far Background", 3);
        }

        // 2. Background (배경): 성운 구름과 고리 달린 먼 행성
        Transform bg = CreateGroup("02_Background", root.transform);
        CreateShape("Nebula_Purple", bg, circle, new Vector3(-4.6f, 1.8f, 0f), new Vector3(6.2f, 3.8f, 1f), HexToColor("#3A235C"), "Background", 0, 15f);
        CreateShape("Nebula_Teal", bg, circle, new Vector3(3.8f, -1.5f, 0f), new Vector3(5.8f, 3.4f, 1f), HexToColor("#16425B"), "Background", 0, -12f);
        CreateRingPlanet("RingPlanet", bg, circle, new Vector3(5.2f, 2.5f, 0f), 0.9f, "Background", 2);

        // 3. Midground (중경): 크레이터가 있는 중간 행성, 위성, 소행성대
        Transform mid = CreateGroup("03_Midground", root.transform);
        CreateCraterPlanet("MidPlanet", mid, circle, new Vector3(-4.9f, -1.3f, 0f), 1.0f, "Midground", 0);
        CreateShape("Moon", mid, circle, new Vector3(-2.6f, 1.6f, 0f), new Vector3(0.75f, 0.75f, 1f), HexToColor("#CFCFD9"), "Midground", 2);
        CreateAsteroid("Asteroid_1", mid, square, circle, new Vector3(1.6f, 2.7f, 0f), 0.7f, 25f, "Midground", 3);
        CreateAsteroid("Asteroid_2", mid, square, circle, new Vector3(2.9f, 1.9f, 0f), 0.5f, -40f, "Midground", 3);
        CreateAsteroid("Asteroid_3", mid, square, circle, new Vector3(0.4f, -2.5f, 0f), 0.6f, 12f, "Midground", 3);

        // 4. Playfield (주경/플레이 영역): 중심 우주선과 인공위성
        Transform playfield = CreateGroup("04_Playfield", root.transform);
        CreateSpaceship("Spaceship", playfield, square, circle, new Vector3(-0.3f, 0.2f, 0f), 1.0f, "Playfield", 0);
        CreateSatellite("Satellite", playfield, square, circle, new Vector3(3.3f, 0.35f, 0f), 0.85f, "Playfield", 4);

        // 5. Foreground (전경): 카메라 가장 가까운 큰 소행성 실루엣과 근접 별빛
        Transform fg = CreateGroup("05_Foreground", root.transform);
        CreateAsteroid("ForeAsteroid_Left", fg, square, circle, new Vector3(-6.8f, -3.7f, 0f), 1.9f, 18f, "Foreground", 0, "#141626");
        CreateAsteroid("ForeAsteroid_Right", fg, square, circle, new Vector3(6.9f, -3.9f, 0f), 1.75f, -28f, "Foreground", 0, "#141626");
        CreateSparkleStar("ForeStar_1", fg, square, new Vector3(-1.8f, 3.4f, 0f), 0.75f, "Foreground", 2);
        CreateSparkleStar("ForeStar_2", fg, square, new Vector3(4.2f, -2.6f, 0f), 0.6f, "Foreground", 2);

        Selection.activeGameObject = root;
        EditorSceneManager.MarkSceneDirty(root.scene);
    }

    [MenuItem("Tools/Space Practice/5단계 우주 장면 삭제")]
    public static void ClearFiveLayerSpaceScene()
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

    private static void CreateRingPlanet(
        string name,
        Transform parent,
        Sprite circle,
        Vector3 position,
        float scale,
        string sortingLayer,
        int baseOrder)
    {
        Transform group = CreateGroup(name, parent);
        group.localPosition = position;
        group.localScale = Vector3.one * scale;
        group.localRotation = Quaternion.Euler(0f, 0f, -16f);

        CreateShape("Ring_Outer", group, circle, Vector3.zero, new Vector3(4.2f, 1.0f, 1f), HexToColor("#D8B98C"), sortingLayer, baseOrder);
        CreateShape("Ring_Gap", group, circle, Vector3.zero, new Vector3(2.9f, 0.65f, 1f), HexToColor("#141834"), sortingLayer, baseOrder + 1);
        CreateShape("Planet_Body", group, circle, Vector3.zero, new Vector3(2.2f, 2.2f, 1f), HexToColor("#E0A458"), sortingLayer, baseOrder + 2);
    }

    private static void CreateCraterPlanet(
        string name,
        Transform parent,
        Sprite circle,
        Vector3 position,
        float scale,
        string sortingLayer,
        int baseOrder)
    {
        Transform group = CreateGroup(name, parent);
        group.localPosition = position;
        group.localScale = Vector3.one * scale;

        CreateShape("Planet_Body", group, circle, Vector3.zero, new Vector3(2.9f, 2.9f, 1f), HexToColor("#4E6E8E"), sortingLayer, baseOrder);
        CreateShape("Crater_1", group, circle, new Vector3(-0.65f, 0.45f, 0f), new Vector3(0.65f, 0.55f, 1f), HexToColor("#3B5570"), sortingLayer, baseOrder + 1);
        CreateShape("Crater_2", group, circle, new Vector3(0.55f, -0.35f, 0f), new Vector3(0.85f, 0.7f, 1f), HexToColor("#3B5570"), sortingLayer, baseOrder + 1);
        CreateShape("Crater_3", group, circle, new Vector3(-0.15f, -0.75f, 0f), new Vector3(0.45f, 0.4f, 1f), HexToColor("#3B5570"), sortingLayer, baseOrder + 1);
    }

    private static void CreateAsteroid(
        string name,
        Transform parent,
        Sprite square,
        Sprite circle,
        Vector3 position,
        float scale,
        float zRotation,
        string sortingLayer,
        int sortingOrder,
        string hexColor = "#6E6A7C")
    {
        Transform rock = CreateGroup(name, parent);
        rock.localPosition = position;
        rock.localRotation = Quaternion.Euler(0f, 0f, zRotation);
        rock.localScale = Vector3.one * scale;

        Color color = HexToColor(hexColor);
        CreateShape("Rock_Core", rock, circle, Vector3.zero, new Vector3(1.25f, 1.0f, 1f), color, sortingLayer, sortingOrder);
        CreateShape("Rock_Edge", rock, square, new Vector3(0.32f, 0.16f, 0f), new Vector3(0.75f, 0.68f, 1f), color, sortingLayer, sortingOrder, 24f);
    }

    private static void CreateSpaceship(
        string name,
        Transform parent,
        Sprite square,
        Sprite circle,
        Vector3 position,
        float scale,
        string sortingLayer,
        int baseOrder)
    {
        Transform ship = CreateGroup(name, parent);
        ship.localPosition = position;
        ship.localScale = Vector3.one * scale;
        ship.localRotation = Quaternion.Euler(0f, 0f, 10f);

        CreateShape("Flame_Outer", ship, circle, new Vector3(-1.65f, 0f, 0f), new Vector3(1.0f, 0.46f, 1f), HexToColor("#FF6B35"), sortingLayer, baseOrder);
        CreateShape("Flame_Inner", ship, circle, new Vector3(-1.45f, 0f, 0f), new Vector3(0.6f, 0.25f, 1f), HexToColor("#FFE66D"), sortingLayer, baseOrder + 1);
        CreateShape("Fin_Top", ship, square, new Vector3(-0.85f, 0.52f, 0f), new Vector3(0.65f, 0.55f, 1f), HexToColor("#E63946"), sortingLayer, baseOrder + 1, -24f);
        CreateShape("Fin_Bottom", ship, square, new Vector3(-0.85f, -0.52f, 0f), new Vector3(0.65f, 0.55f, 1f), HexToColor("#E63946"), sortingLayer, baseOrder + 1, 24f);
        CreateShape("Hull", ship, square, Vector3.zero, new Vector3(2.2f, 0.72f, 1f), HexToColor("#F1FAEE"), sortingLayer, baseOrder + 2);
        CreateShape("Nose", ship, circle, new Vector3(1.1f, 0f, 0f), new Vector3(0.9f, 0.72f, 1f), HexToColor("#E63946"), sortingLayer, baseOrder + 2);
        CreateShape("Window_Rim", ship, circle, new Vector3(0.35f, 0.04f, 0f), new Vector3(0.46f, 0.46f, 1f), HexToColor("#1D3557"), sortingLayer, baseOrder + 3);
        CreateShape("Window_Glass", ship, circle, new Vector3(0.35f, 0.04f, 0f), new Vector3(0.34f, 0.34f, 1f), HexToColor("#72EFDD"), sortingLayer, baseOrder + 4);
    }

    private static void CreateSatellite(
        string name,
        Transform parent,
        Sprite square,
        Sprite circle,
        Vector3 position,
        float scale,
        string sortingLayer,
        int baseOrder)
    {
        Transform sat = CreateGroup(name, parent);
        sat.localPosition = position;
        sat.localScale = Vector3.one * scale;
        sat.localRotation = Quaternion.Euler(0f, 0f, -20f);

        CreateShape("Panel_L", sat, square, new Vector3(-1.05f, 0f, 0f), new Vector3(1.1f, 0.42f, 1f), HexToColor("#2A6F97"), sortingLayer, baseOrder);
        CreateShape("Panel_R", sat, square, new Vector3(1.05f, 0f, 0f), new Vector3(1.1f, 0.42f, 1f), HexToColor("#2A6F97"), sortingLayer, baseOrder);
        CreateShape("Strut", sat, square, Vector3.zero, new Vector3(1.4f, 0.08f, 1f), HexToColor("#ADB5BD"), sortingLayer, baseOrder + 1);
        CreateShape("Core", sat, square, Vector3.zero, new Vector3(0.55f, 0.55f, 1f), HexToColor("#E9ECEF"), sortingLayer, baseOrder + 2);
        CreateShape("Dish", sat, circle, new Vector3(0f, 0.45f, 0f), new Vector3(0.45f, 0.25f, 1f), HexToColor("#CED4DA"), sortingLayer, baseOrder + 2);
    }

    private static void CreateSparkleStar(
        string name,
        Transform parent,
        Sprite square,
        Vector3 position,
        float scale,
        string sortingLayer,
        int sortingOrder)
    {
        Transform star = CreateGroup(name, parent);
        star.localPosition = position;
        star.localScale = Vector3.one * scale;

        Color glow = HexToColor("#FFF8D6");
        CreateShape("Ray_H", star, square, Vector3.zero, new Vector3(0.75f, 0.09f, 1f), glow, sortingLayer, sortingOrder);
        CreateShape("Ray_V", star, square, Vector3.zero, new Vector3(0.09f, 0.75f, 1f), glow, sortingLayer, sortingOrder);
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

    private static Sprite EnsureSavedSprite(string assetPath, Texture2D sourceTex, float pixelsPerUnit)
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
        if (importer != null && (importer.textureType != TextureImporterType.Sprite || !Mathf.Approximately(importer.spritePixelsPerUnit, pixelsPerUnit)))
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }
}
