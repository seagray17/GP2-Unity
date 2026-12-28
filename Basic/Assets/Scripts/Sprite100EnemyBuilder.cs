#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

public class Sprite100EnemyBuilder : EditorWindow
{
    private const string PrimitivesFolder = "Assets/Sprites/Generated2DPrimitives";
    private const string PlayfieldLayer = "Playfield";
    private const int BaseOrder = 18;

    private string enemyName = "Enemy";
    private Vector3 spawnPosition = new Vector3(3f, -0.6f, -1f);

    [MenuItem("Tools/Build 100-Sprite Enemy")]
    public static void OpenWindow()
    {
        Sprite100EnemyBuilder window = GetWindow<Sprite100EnemyBuilder>("100-Sprite Enemy");
        window.minSize = new Vector2(340f, 180f);
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("100 Basic Sprite Enemy Builder", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Creates exactly 100 SpriteRenderer parts (Square, Circle, Triangle, Capsule, Diamond) under Playfield Sorting Layer.",
            MessageType.Info
        );
        enemyName = EditorGUILayout.TextField("Enemy Object Name", enemyName);
        spawnPosition = EditorGUILayout.Vector3Field("Spawn Position", spawnPosition);

        EditorGUILayout.Space(10f);
        if (GUILayout.Button("Build 100-Sprite Enemy in Scene", GUILayout.Height(34f)))
        {
            BuildEnemy();
        }
    }

    public static GameObject BuildEnemyObject(string objectName, Vector3 worldPos)
    {
        Sprite square = EnsurePrimitiveSprite("Square");
        Sprite circle = EnsurePrimitiveSprite("Circle");
        Sprite triangle = EnsurePrimitiveSprite("Triangle");
        Sprite capsule = EnsurePrimitiveSprite("Capsule");
        Sprite diamond = EnsurePrimitiveSprite("Diamond");

        GameObject root = new GameObject(string.IsNullOrWhiteSpace(objectName) ? "Enemy" : objectName);
        Undo.RegisterCreatedObjectUndo(root, "Create 100-Sprite Enemy");
        root.transform.position = worldPos;

        Transform visual = new GameObject("Visual").transform;
        visual.SetParent(root.transform, false);

        int count = 0;

        Color darkArmor = new Color(0.24f, 0.12f, 0.16f);
        Color crimsonPlate = new Color(0.68f, 0.16f, 0.22f);
        Color brightTrim = new Color(0.92f, 0.34f, 0.3f);
        Color glowEye = new Color(1f, 0.85f, 0.2f);
        Color hornBone = new Color(0.86f, 0.8f, 0.72f);
        Color bladeSteel = new Color(0.76f, 0.8f, 0.86f);
        Color capeColor = new Color(0.38f, 0.08f, 0.14f);

        AddPart(visual, "Skull", circle, new Vector3(0f, 0.62f, 0f), new Vector3(0.36f, 0.34f, 1f), 0f, darkArmor, BaseOrder + 2, ref count);
        for (int i = 0; i < 6; i++)
        {
            float x = -0.14f + i * 0.056f;
            AddPart(visual, $"HelmPlate_{i}", square, new Vector3(x, 0.71f, 0f), new Vector3(0.06f, 0.11f, 1f), 0f, crimsonPlate, BaseOrder + 3, ref count);
        }
        for (int i = 0; i < 4; i++)
        {
            float side = i < 2 ? -1f : 1f;
            int step = i % 2;
            AddPart(visual, $"Horn_{i}", triangle, new Vector3(side * (0.15f + step * 0.08f), 0.82f + step * 0.1f, 0f), new Vector3(0.09f, 0.18f, 1f), -side * (22f + step * 18f), hornBone, BaseOrder + 3, ref count);
        }
        AddPart(visual, "VisorSlit", square, new Vector3(-0.06f, 0.61f, 0f), new Vector3(0.22f, 0.05f, 1f), 0f, new Color(0.08f, 0.04f, 0.06f), BaseOrder + 4, ref count);
        AddPart(visual, "EyeLeft", diamond, new Vector3(-0.11f, 0.61f, 0f), new Vector3(0.06f, 0.045f, 1f), 0f, glowEye, BaseOrder + 5, ref count);
        AddPart(visual, "EyeRight", diamond, new Vector3(-0.02f, 0.61f, 0f), new Vector3(0.06f, 0.045f, 1f), 0f, glowEye, BaseOrder + 5, ref count);
        for (int i = 0; i < 4; i++)
        {
            AddPart(visual, $"JawTeeth_{i}", triangle, new Vector3(-0.12f + i * 0.06f, 0.51f, 0f), new Vector3(0.045f, 0.06f, 1f), 180f, hornBone, BaseOrder + 4, ref count);
        }

        AddPart(visual, "TorsoCore", square, new Vector3(0f, 0.18f, 0f), new Vector3(0.46f, 0.56f, 1f), 0f, darkArmor, BaseOrder + 1, ref count);
        for (int r = 0; r < 4; r++)
        {
            for (int c = 0; c < 4; c++)
            {
                float x = -0.15f + c * 0.1f;
                float y = 0.02f + r * 0.115f;
                Color col = (r + c) % 2 == 0 ? crimsonPlate : brightTrim;
                AddPart(visual, $"ChestScale_{r}_{c}", diamond, new Vector3(x, y, 0f), new Vector3(0.11f, 0.11f, 1f), 0f, col, BaseOrder + 2, ref count);
            }
        }
        for (int i = 0; i < 5; i++)
        {
            AddPart(visual, $"SpineSpike_{i}", triangle, new Vector3(0.26f, -0.02f + i * 0.11f, 0f), new Vector3(0.11f, 0.12f, 1f), -90f, hornBone, BaseOrder, ref count);
        }
        for (int i = 0; i < 6; i++)
        {
            AddPart(visual, $"TatteredCape_{i}", capsule, new Vector3(0.2f + i * 0.045f, 0.1f - i * 0.085f, 0f), new Vector3(0.12f, 0.34f, 1f), -16f - i * 3f, capeColor, BaseOrder - 1, ref count);
        }

        for (int i = 0; i < 12; i++)
        {
            bool left = i < 6;
            int idx = i % 6;
            float side = left ? -1f : 1f;
            float x = side * (0.28f + idx * 0.025f);
            float y = 0.36f - idx * 0.095f;
            Sprite sp = idx == 0 ? circle : (idx % 2 == 0 ? square : capsule);
            AddPart(visual, $"Arm_{(left ? "L" : "R")}_{idx}", sp, new Vector3(x, y, 0f), new Vector3(0.13f, 0.15f, 1f), side * 12f, idx == 0 ? crimsonPlate : darkArmor, BaseOrder + (left ? 3 : 0), ref count);
        }

        for (int i = 0; i < 18; i++)
        {
            bool left = i < 9;
            int idx = i % 9;
            float side = left ? -0.14f : 0.14f;
            float y = -0.14f - idx * 0.088f;
            Sprite sp = idx == 4 ? circle : (idx == 8 ? triangle : capsule);
            Vector3 scl = idx == 8 ? new Vector3(0.2f, 0.11f, 1f) : new Vector3(0.14f, 0.13f, 1f);
            float rot = idx == 8 ? 90f : 0f;
            AddPart(visual, $"Leg_{(left ? "L" : "R")}_{idx}", sp, new Vector3(side, y, 0f), scl, rot, idx % 2 == 0 ? darkArmor : crimsonPlate, BaseOrder + (left ? 2 : 0), ref count);
        }

        for (int i = 0; i < 14; i++)
        {
            float t = i / 13f;
            float x = -0.34f - t * 0.56f;
            float y = 0.18f + t * 0.44f;
            Sprite sp = i < 3 ? circle : (i == 3 ? diamond : (i == 13 ? triangle : square));
            Vector3 scl = i == 3 ? new Vector3(0.26f, 0.11f, 1f) : new Vector3(0.11f, 0.14f, 1f);
            Color col = i < 3 ? darkArmor : (i == 3 ? glowEye : bladeSteel);
            AddPart(visual, $"Cleaver_{i}", sp, new Vector3(x, y, 0f), scl, 52f, col, BaseOrder + 4, ref count);
        }

        int safety = 0;
        while (count < 100 && safety < 20)
        {
            float angle = safety * 36f * Mathf.Deg2Rad;
            Vector3 pos = new Vector3(Mathf.Cos(angle) * 0.22f, 0.18f + Mathf.Sin(angle) * 0.22f, 0f);
            AddPart(visual, $"ArmorRivet_{safety}", circle, pos, new Vector3(0.035f, 0.035f, 1f), 0f, brightTrim, BaseOrder + 3, ref count);
            safety++;
        }

        return root;
    }

    private void BuildEnemy()
    {
        GameObject enemy = BuildEnemyObject(enemyName, spawnPosition);
        Selection.activeGameObject = enemy;
        EditorGUIUtility.PingObject(enemy);
    }

    private static void AddPart(
        Transform parent,
        string partName,
        Sprite sprite,
        Vector3 localPos,
        Vector3 localScale,
        float rotZ,
        Color color,
        int order,
        ref int count)
    {
        if (count >= 100)
        {
            return;
        }

        GameObject go = new GameObject(partName);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        go.transform.localEulerAngles = new Vector3(0f, 0f, rotZ);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingLayerName = PlayfieldLayer;
        sr.sortingOrder = order;
        count++;
    }

    private static Sprite EnsurePrimitiveSprite(string shapeName)
    {
        if (!Directory.Exists(PrimitivesFolder))
        {
            Directory.CreateDirectory(PrimitivesFolder);
        }

        string path = $"{PrimitivesFolder}/{shapeName}.png";
        Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (existing != null)
        {
            return existing;
        }

        int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
        {
            float ny = (y + 0.5f) / size * 2f - 1f;
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f) / size * 2f - 1f;
                bool inside = shapeName switch
                {
                    "Circle" => nx * nx + ny * ny <= 1f,
                    "Triangle" => ny >= -1f && Mathf.Abs(nx) <= (1f - ny) * 0.5f,
                    "Diamond" => Mathf.Abs(nx) + Mathf.Abs(ny) <= 1f,
                    "Capsule" => Mathf.Abs(ny) <= 0.5f
                        ? Mathf.Abs(nx) <= 0.5f
                        : nx * nx + Mathf.Pow(Mathf.Abs(ny) - 0.5f, 2f) <= 0.25f,
                    _ => true
                };
                tex.SetPixel(x, y, inside ? Color.white : Color.clear);
            }
        }
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 64f;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
#endif
