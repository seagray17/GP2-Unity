#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

public class ParallaxBackgroundSetupEditor : EditorWindow
{
    private const string PrimitivesFolder = "Assets/Sprites/Generated2DPrimitives";
    private static readonly string[] LayerNames =
    {
        "Far Background",
        "Background",
        "Midground",
        "Playfield",
        "Foreground"
    };

    private Transform followTarget;
    private float tileWidth = 24f;
    private int totalSpriteBudget = 10000;

    [MenuItem("Tools/Parallax 5-Layer Background Setup")]
    public static void OpenWindow()
    {
        ParallaxBackgroundSetupEditor window = GetWindow<ParallaxBackgroundSetupEditor>("5-Layer 10k Background");
        window.minSize = new Vector2(400f, 240f);
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("5-Layer Infinite Parallax (10,000 Basic Sprites)", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Splits 10,000 basic SpriteRenderers (Square, Circle, Triangle, Capsule, Diamond) across 5 Sorting Layers with 3 repeating tiles per layer.",
            MessageType.Info
        );

        followTarget = (Transform)EditorGUILayout.ObjectField("Follow Target (Player)", followTarget, typeof(Transform), true);
        tileWidth = EditorGUILayout.FloatField("Tile Width", tileWidth);
        totalSpriteBudget = EditorGUILayout.IntSlider("Total Sprites", totalSpriteBudget, 500, 15000);

        EditorGUILayout.Space(10f);
        if (GUILayout.Button("Build 10,000-Sprite Infinite Parallax Background", GUILayout.Height(36f)))
        {
            BuildBackground();
        }
    }

    private void BuildBackground()
    {
        RegisterSortingLayers();

        Sprite[] shapes =
        {
            EnsurePrimitiveSprite("Square"),
            EnsurePrimitiveSprite("Circle"),
            EnsurePrimitiveSprite("Triangle"),
            EnsurePrimitiveSprite("Capsule"),
            EnsurePrimitiveSprite("Diamond")
        };

        GameObject oldRoot = GameObject.Find("ParallaxBackgroundRoot");
        if (oldRoot != null)
        {
            Undo.DestroyObjectImmediate(oldRoot);
        }

        GameObject root = new GameObject("ParallaxBackgroundRoot");
        Undo.RegisterCreatedObjectUndo(root, "Create 10k Parallax Background");

        Transform target = followTarget;
        if (target == null)
        {
            PlayerAnimationController player = Object.FindFirstObjectByType<PlayerAnimationController>();
            if (player != null)
            {
                target = player.transform;
            }
            else if (Camera.main != null)
            {
                target = Camera.main.transform;
            }
        }

        float[] factors = { 0.08f, 0.22f, 0.48f, 1.0f, 1.28f };
        int[] weights = { 2400, 2200, 2200, 2000, 1200 };
        float[] zOffsets = { 8f, 5f, 2.5f, 0.8f, -2.5f };

        int allocated = 0;
        for (int layerIdx = 0; layerIdx < LayerNames.Length; layerIdx++)
        {
            int layerTotal = (layerIdx == LayerNames.Length - 1)
                ? Mathf.Max(0, totalSpriteBudget - allocated)
                : Mathf.RoundToInt(totalSpriteBudget * (weights[layerIdx] / 10000f));
            allocated += layerTotal;

            GameObject layerObj = new GameObject($"Layer_{layerIdx + 1}_{LayerNames[layerIdx]}");
            layerObj.transform.SetParent(root.transform, false);
            layerObj.transform.position = new Vector3(0f, 0f, zOffsets[layerIdx]);

            InfiniteParallaxLayer parallax = layerObj.AddComponent<InfiniteParallaxLayer>();
            SerializedObject so = new SerializedObject(parallax);
            SerializedProperty targetProp = so.FindProperty("target");
            if (targetProp != null) targetProp.objectReferenceValue = target;
            SerializedProperty factorProp = so.FindProperty("parallaxFactor");
            if (factorProp != null) factorProp.floatValue = factors[layerIdx];
            SerializedProperty widthProp = so.FindProperty("tileWidth");
            if (widthProp != null) widthProp.floatValue = tileWidth;
            so.ApplyModifiedPropertiesWithoutUndo();

            int perTile = layerTotal / 3;
            int remainder = layerTotal % 3;

            for (int t = 0; t < 3; t++)
            {
                GameObject tileObj = new GameObject($"Tile_{t}");
                tileObj.transform.SetParent(layerObj.transform, false);
                tileObj.transform.localPosition = new Vector3((t - 1) * tileWidth, 0f, 0f);

                int countInTile = perTile + (t < remainder ? 1 : 0);
                PopulateTile(tileObj.transform, layerIdx, LayerNames[layerIdx], countInTile, tileWidth, shapes, t * 9973 + layerIdx * 3571);
            }
        }

        Selection.activeGameObject = root;
        EditorUtility.DisplayDialog(
            "Background Created",
            $"Created {allocated:N0} basic SpriteRenderers across 5 Sorting Layers (3 infinite-scroll tiles per layer).",
            "OK"
        );
    }

    private static void PopulateTile(
        Transform tile,
        int layerIdx,
        string sortingLayer,
        int count,
        float width,
        Sprite[] shapes,
        int seed)
    {
        System.Random rng = new System.Random(seed);
        float halfW = width * 0.5f;

        for (int i = 0; i < count; i++)
        {
            float rx = (float)(rng.NextDouble() * width - halfW);
            float ry;
            Vector3 scl;
            float rotZ = 0f;
            Sprite sp;
            Color col;
            int order;

            switch (layerIdx)
            {
                case 0:
                    if (i == 0)
                    {
                        sp = shapes[0];
                        rx = 0f;
                        ry = 1.6f;
                        scl = new Vector3(width + 0.2f, 11f, 1f);
                        col = new Color(0.06f, 0.08f, 0.16f, 1f);
                        order = -100;
                    }
                    else
                    {
                        sp = (i % 5 == 0) ? shapes[1] : shapes[4];
                        ry = (float)(rng.NextDouble() * 6.8 - 0.6);
                        float s = (float)(0.04 + rng.NextDouble() * 0.12);
                        scl = new Vector3(s, s, 1f);
                        col = new Color(0.75f, 0.84f, 1f, (float)(0.22 + rng.NextDouble() * 0.55));
                        order = -50 + (i % 20);
                    }
                    break;

                case 1:
                    sp = (i % 4 == 0) ? shapes[3] : shapes[2];
                    if (i % 4 == 0)
                    {
                        ry = (float)(2.4 + rng.NextDouble() * 3.4);
                        scl = new Vector3((float)(0.6 + rng.NextDouble() * 1.4), (float)(0.16 + rng.NextDouble() * 0.28), 1f);
                        rotZ = 90f;
                        col = new Color(0.24f, 0.3f, 0.45f, 0.32f);
                        order = -20;
                    }
                    else
                    {
                        float h = (float)(0.9 + rng.NextDouble() * 3.2);
                        ry = -1.5f + h * 0.4f;
                        scl = new Vector3(h * 0.9f, h, 1f);
                        col = new Color(0.11f, 0.15f, 0.27f, 0.82f);
                        order = -10 + (i % 10);
                    }
                    break;

                case 2:
                    sp = (i % 3 == 0) ? shapes[1] : (i % 2 == 0 ? shapes[0] : shapes[4]);
                    ry = (float)(-1.65 + rng.NextDouble() * 2.1);
                    scl = new Vector3((float)(0.18 + rng.NextDouble() * 0.65), (float)(0.2 + rng.NextDouble() * 1.15), 1f);
                    col = new Color(0.16f, 0.23f, 0.33f, 0.72f);
                    order = i % 15;
                    break;

                case 3:
                    if (i == 0)
                    {
                        sp = shapes[0];
                        rx = 0f;
                        ry = -2.0f;
                        scl = new Vector3(width + 0.1f, 1.0f, 1f);
                        col = new Color(0.22f, 0.27f, 0.35f, 1f);
                        order = -5;
                    }
                    else
                    {
                        sp = (i % 3 == 0) ? shapes[4] : shapes[0];
                        ry = (float)(-1.52 - rng.NextDouble() * 0.92);
                        scl = new Vector3((float)(0.12 + rng.NextDouble() * 0.42), (float)(0.05 + rng.NextDouble() * 0.14), 1f);
                        col = new Color(0.31f, 0.37f, 0.48f, 0.65f);
                        order = -2 + (i % 4);
                    }
                    break;

                default:
                    sp = (i % 2 == 0) ? shapes[1] : shapes[3];
                    ry = (float)(-2.55 + rng.NextDouble() * 0.78);
                    scl = new Vector3((float)(0.16 + rng.NextDouble() * 0.42), (float)(0.14 + rng.NextDouble() * 0.32), 1f);
                    col = new Color(0.04f, 0.06f, 0.1f, 0.62f);
                    order = 30 + (i % 10);
                    break;
            }

            GameObject go = new GameObject($"BG_{layerIdx}_{i}");
            go.transform.SetParent(tile, false);
            go.transform.localPosition = new Vector3(rx, ry, 0f);
            go.transform.localScale = scl;
            if (rotZ != 0f)
            {
                go.transform.localEulerAngles = new Vector3(0f, 0f, rotZ);
            }

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.color = col;
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = order;
        }
    }

    private static void RegisterSortingLayers()
    {
        SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty sortingLayers = tagManager.FindProperty("m_SortingLayers");

        for (int i = 0; i < LayerNames.Length; i++)
        {
            string targetName = LayerNames[i];
            bool exists = false;
            for (int j = 0; j < sortingLayers.arraySize; j++)
            {
                if (sortingLayers.GetArrayElementAtIndex(j).FindPropertyRelative("name").stringValue == targetName)
                {
                    exists = true;
                    break;
                }
            }

            if (!exists)
            {
                int idx = sortingLayers.arraySize;
                sortingLayers.InsertArrayElementAtIndex(idx);
                SerializedProperty entry = sortingLayers.GetArrayElementAtIndex(idx);
                entry.FindPropertyRelative("name").stringValue = targetName;
                entry.FindPropertyRelative("uniqueID").intValue = 1200 + i * 17;
            }
        }

        tagManager.ApplyModifiedProperties();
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
