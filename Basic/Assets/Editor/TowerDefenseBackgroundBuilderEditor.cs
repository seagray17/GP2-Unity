#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TowerDefense.Editor
{
    public static class TowerDefenseBackgroundBuilderEditor
    {
        private const string PlayScenePath = "Assets/Scenes/TowerDefense/PlayScene.unity";
        private const string RootObjectName = "LayeredBackground2D";

        private static readonly string[] RequiredSortingLayers =
        {
            "Far Background",
            "Background",
            "Midground",
            "Playfield",
            "Foreground"
        };

        private enum BasicSpriteShape
        {
            Square,
            Circle,
            Triangle,
            Diamond,
            Capsule,
            Hexagon
        }

        [MenuItem("Tools/TowerDefense/Build 5-Layer 2D Background")]
        public static void BuildBackgroundForCurrentOrPlayScene()
        {
            EnsureSortingLayersExist();

            Scene activeScene = SceneManager.GetActiveScene();
            bool openedPlayScene = false;
            if (!activeScene.IsValid() || activeScene.path != PlayScenePath)
            {
                if (File.Exists(PlayScenePath))
                {
                    activeScene = EditorSceneManager.OpenScene(PlayScenePath, OpenSceneMode.Single);
                    openedPlayScene = true;
                }
            }

            GameObject existing = GameObject.Find(RootObjectName);
            if (existing != null)
            {
                UnityEngine.Object.DestroyImmediate(existing);
            }

            GameObject root = new GameObject(RootObjectName);

            BuildFarBackground(CreateLayerGroup(root.transform, "01_FarBackground"));
            BuildBackground(CreateLayerGroup(root.transform, "02_Background"));
            BuildMidground(CreateLayerGroup(root.transform, "03_Midground"));
            BuildPlayfieldBackdrop(CreateLayerGroup(root.transform, "04_Playfield"));
            BuildForeground(CreateLayerGroup(root.transform, "05_Foreground"));

            EditorSceneManager.MarkSceneDirty(activeScene);
            if (openedPlayScene || !string.IsNullOrEmpty(activeScene.path))
            {
                EditorSceneManager.SaveScene(activeScene);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[TowerDefense] Created 5-layer 2D background (Far Background -> Background -> Midground -> Playfield -> Foreground).");
        }

        private static void EnsureSortingLayersExist()
        {
            UnityEngine.Object[] tagManagers = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tagManagers == null || tagManagers.Length == 0)
            {
                return;
            }

            SerializedObject tagManager = new SerializedObject(tagManagers[0]);
            SerializedProperty sortingLayers = tagManager.FindProperty("m_SortingLayers");
            if (sortingLayers == null)
            {
                return;
            }

            foreach (string layerName in RequiredSortingLayers)
            {
                if (HasSortingLayer(sortingLayers, layerName))
                {
                    continue;
                }

                int insertIndex = sortingLayers.arraySize;
                sortingLayers.InsertArrayElementAtIndex(insertIndex);
                SerializedProperty entry = sortingLayers.GetArrayElementAtIndex(insertIndex);
                entry.FindPropertyRelative("name").stringValue = layerName;
                entry.FindPropertyRelative("uniqueID").intValue = GenerateUniqueLayerId(sortingLayers, layerName);
                entry.FindPropertyRelative("locked").boolValue = false;
            }

            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        private static bool HasSortingLayer(SerializedProperty sortingLayers, string targetName)
        {
            for (int i = 0; i < sortingLayers.arraySize; i++)
            {
                SerializedProperty entry = sortingLayers.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("name").stringValue == targetName)
                {
                    return true;
                }
            }

            return false;
        }

        private static int GenerateUniqueLayerId(SerializedProperty sortingLayers, string seedName)
        {
            int candidate = Animator.StringToHash(seedName);
            if (candidate == 0)
            {
                candidate = 1001;
            }

            bool exists = true;
            while (exists)
            {
                exists = false;
                for (int i = 0; i < sortingLayers.arraySize; i++)
                {
                    if (sortingLayers.GetArrayElementAtIndex(i).FindPropertyRelative("uniqueID").intValue == candidate)
                    {
                        candidate++;
                        exists = true;
                        break;
                    }
                }
            }

            return candidate;
        }

        private static Transform CreateLayerGroup(Transform parent, string name)
        {
            GameObject group = new GameObject(name);
            group.transform.SetParent(parent, false);
            return group.transform;
        }

        private static void BuildFarBackground(Transform parent)
        {
            const string layer = "Far Background";
            CreateSpriteObject(parent, "SkyUpper", BasicSpriteShape.Square, layer, 0,
                new Vector3(0f, 2.2f, 6.0f), new Vector3(24f, 8.5f, 1f), 0f, new Color(0.06f, 0.10f, 0.18f, 1f));
            CreateSpriteObject(parent, "SkyHorizonBand", BasicSpriteShape.Square, layer, 1,
                new Vector3(0f, -1.8f, 5.9f), new Vector3(24f, 5.5f, 1f), 0f, new Color(0.11f, 0.17f, 0.28f, 1f));
            CreateSpriteObject(parent, "DistantSunGlow", BasicSpriteShape.Circle, layer, 2,
                new Vector3(5.8f, 3.6f, 5.8f), new Vector3(4.6f, 4.6f, 1f), 0f, new Color(0.95f, 0.78f, 0.45f, 0.22f));
            CreateSpriteObject(parent, "DistantSunCore", BasicSpriteShape.Circle, layer, 3,
                new Vector3(5.8f, 3.6f, 5.75f), new Vector3(2.0f, 2.0f, 1f), 0f, new Color(0.98f, 0.86f, 0.58f, 0.85f));
            CreateSpriteObject(parent, "FarStar_01", BasicSpriteShape.Diamond, layer, 4,
                new Vector3(-7.6f, 4.1f, 5.7f), new Vector3(0.28f, 0.28f, 1f), 0f, new Color(0.85f, 0.92f, 1.0f, 0.65f));
            CreateSpriteObject(parent, "FarStar_02", BasicSpriteShape.Diamond, layer, 4,
                new Vector3(-3.1f, 4.4f, 5.7f), new Vector3(0.22f, 0.22f, 1f), 0f, new Color(0.85f, 0.92f, 1.0f, 0.55f));
            CreateSpriteObject(parent, "FarStar_03", BasicSpriteShape.Diamond, layer, 4,
                new Vector3(1.6f, 4.2f, 5.7f), new Vector3(0.25f, 0.25f, 1f), 0f, new Color(0.85f, 0.92f, 1.0f, 0.60f));
        }

        private static void BuildBackground(Transform parent)
        {
            const string layer = "Background";
            CreateSpriteObject(parent, "MountainPeak_Left", BasicSpriteShape.Triangle, layer, 0,
                new Vector3(-7.4f, 1.9f, 4.5f), new Vector3(7.2f, 5.2f, 1f), 0f, new Color(0.14f, 0.21f, 0.31f, 1f));
            CreateSpriteObject(parent, "MountainPeak_Center", BasicSpriteShape.Triangle, layer, 1,
                new Vector3(-0.6f, 2.4f, 4.4f), new Vector3(8.6f, 6.2f, 1f), 0f, new Color(0.16f, 0.24f, 0.35f, 1f));
            CreateSpriteObject(parent, "MountainPeak_Right", BasicSpriteShape.Triangle, layer, 0,
                new Vector3(6.8f, 1.8f, 4.5f), new Vector3(7.6f, 5.0f, 1f), 0f, new Color(0.13f, 0.20f, 0.30f, 1f));
            CreateSpriteObject(parent, "CloudBand_Left", BasicSpriteShape.Capsule, layer, 2,
                new Vector3(-5.2f, 3.8f, 4.3f), new Vector3(3.8f, 0.65f, 1f), 90f, new Color(0.75f, 0.84f, 0.95f, 0.16f));
            CreateSpriteObject(parent, "CloudBand_Right", BasicSpriteShape.Capsule, layer, 2,
                new Vector3(2.4f, 3.4f, 4.3f), new Vector3(3.2f, 0.55f, 1f), 90f, new Color(0.75f, 0.84f, 0.95f, 0.14f));
        }

        private static void BuildMidground(Transform parent)
        {
            const string layer = "Midground";
            CreateSpriteObject(parent, "RollingHill_Left", BasicSpriteShape.Circle, layer, 0,
                new Vector3(-6.2f, -3.5f, 3.0f), new Vector3(11.0f, 5.8f, 1f), 0f, new Color(0.13f, 0.27f, 0.22f, 1f));
            CreateSpriteObject(parent, "RollingHill_Right", BasicSpriteShape.Circle, layer, 1,
                new Vector3(5.8f, -3.7f, 2.95f), new Vector3(11.6f, 6.0f, 1f), 0f, new Color(0.15f, 0.30f, 0.24f, 1f));
            CreateSpriteObject(parent, "MidPine_01", BasicSpriteShape.Triangle, layer, 2,
                new Vector3(-9.4f, 3.6f, 2.8f), new Vector3(1.1f, 1.8f, 1f), 0f, new Color(0.10f, 0.24f, 0.18f, 1f));
            CreateSpriteObject(parent, "MidPine_02", BasicSpriteShape.Triangle, layer, 2,
                new Vector3(-8.8f, -3.8f, 2.8f), new Vector3(1.25f, 2.0f, 1f), 0f, new Color(0.11f, 0.26f, 0.19f, 1f));
            CreateSpriteObject(parent, "MidPine_03", BasicSpriteShape.Triangle, layer, 2,
                new Vector3(9.3f, 3.4f, 2.8f), new Vector3(1.15f, 1.85f, 1f), 0f, new Color(0.10f, 0.24f, 0.18f, 1f));
            CreateSpriteObject(parent, "MidStoneRuins_01", BasicSpriteShape.Hexagon, layer, 3,
                new Vector3(9.0f, -3.5f, 2.75f), new Vector3(1.3f, 1.1f, 1f), 12f, new Color(0.28f, 0.33f, 0.37f, 1f));
        }

        private static void BuildPlayfieldBackdrop(Transform parent)
        {
            const string layer = "Playfield";
            CreateSpriteObject(parent, "ArenaOuterBorder", BasicSpriteShape.Square, layer, -20,
                new Vector3(0f, 0f, 1.0f), new Vector3(17.6f, 10.6f, 1f), 0f, new Color(0.16f, 0.22f, 0.20f, 1f));
            CreateSpriteObject(parent, "ArenaGroundMat", BasicSpriteShape.Square, layer, -19,
                new Vector3(0f, 0f, 0.95f), new Vector3(17.0f, 10.0f, 1f), 0f, new Color(0.11f, 0.18f, 0.16f, 1f));
            CreateSpriteObject(parent, "CornerAnchor_TL", BasicSpriteShape.Hexagon, layer, -18,
                new Vector3(-8.5f, 5.0f, 0.9f), new Vector3(0.75f, 0.75f, 1f), 0f, new Color(0.32f, 0.42f, 0.38f, 1f));
            CreateSpriteObject(parent, "CornerAnchor_TR", BasicSpriteShape.Hexagon, layer, -18,
                new Vector3(8.5f, 5.0f, 0.9f), new Vector3(0.75f, 0.75f, 1f), 0f, new Color(0.32f, 0.42f, 0.38f, 1f));
            CreateSpriteObject(parent, "CornerAnchor_BL", BasicSpriteShape.Hexagon, layer, -18,
                new Vector3(-8.5f, -5.0f, 0.9f), new Vector3(0.75f, 0.75f, 1f), 0f, new Color(0.32f, 0.42f, 0.38f, 1f));
            CreateSpriteObject(parent, "CornerAnchor_BR", BasicSpriteShape.Hexagon, layer, -18,
                new Vector3(8.5f, -5.0f, 0.9f), new Vector3(0.75f, 0.75f, 1f), 0f, new Color(0.32f, 0.42f, 0.38f, 1f));
        }

        private static void BuildForeground(Transform parent)
        {
            const string layer = "Foreground";
            CreateSpriteObject(parent, "ForeFoliage_BottomLeft", BasicSpriteShape.Circle, layer, 10,
                new Vector3(-9.8f, -5.2f, -1.2f), new Vector3(3.4f, 2.2f, 1f), 0f, new Color(0.04f, 0.09f, 0.07f, 0.92f));
            CreateSpriteObject(parent, "ForeFoliage_BottomRight", BasicSpriteShape.Circle, layer, 10,
                new Vector3(9.8f, -5.2f, -1.2f), new Vector3(3.6f, 2.3f, 1f), 0f, new Color(0.04f, 0.09f, 0.07f, 0.92f));
            CreateSpriteObject(parent, "ForeRock_TopLeft", BasicSpriteShape.Hexagon, layer, 11,
                new Vector3(-10.1f, 5.1f, -1.25f), new Vector3(2.4f, 1.8f, 1f), -18f, new Color(0.05f, 0.07f, 0.10f, 0.88f));
            CreateSpriteObject(parent, "ForeRock_TopRight", BasicSpriteShape.Hexagon, layer, 11,
                new Vector3(10.1f, 5.1f, -1.25f), new Vector3(2.4f, 1.8f, 1f), 22f, new Color(0.05f, 0.07f, 0.10f, 0.88f));
            CreateSpriteObject(parent, "ForeAtmosphereDiamond_01", BasicSpriteShape.Diamond, layer, 12,
                new Vector3(-8.9f, -1.4f, -1.3f), new Vector3(0.35f, 0.35f, 1f), 0f, new Color(0.75f, 0.95f, 0.85f, 0.20f));
            CreateSpriteObject(parent, "ForeAtmosphereDiamond_02", BasicSpriteShape.Diamond, layer, 12,
                new Vector3(8.9f, 1.1f, -1.3f), new Vector3(0.32f, 0.32f, 1f), 0f, new Color(0.75f, 0.95f, 0.85f, 0.20f));
        }

        private static GameObject CreateSpriteObject(
            Transform parent,
            string name,
            BasicSpriteShape shape,
            string sortingLayerName,
            int sortingOrder,
            Vector3 position,
            Vector3 scale,
            float zRotation,
            Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            float resolvedRotation = shape == BasicSpriteShape.Diamond && usedSquareFallbackForDiamond
                ? zRotation + 45f
                : zRotation;
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(0f, 0f, resolvedRotation);
            go.transform.localScale = scale;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = LoadBuiltIn2DSprite(shape, out bool rotatedSquareFallback);
            if (rotatedSquareFallback)
            {
                go.transform.rotation = Quaternion.Euler(0f, 0f, zRotation + 45f);
            }
            sr.color = color;
            sr.sortingLayerName = sortingLayerName;
            sr.sortingOrder = sortingOrder;
            return go;
        }

        private static bool usedSquareFallbackForDiamond;

        private static string[] GetCandidateAssetNames(BasicSpriteShape shape)
        {
            switch (shape)
            {
                case BasicSpriteShape.Diamond:
                    return new[] { "IsometricDiamond", "Diamond" };
                case BasicSpriteShape.Hexagon:
                    return new[] { "HexagonFlatTop", "HexagonPointedTop", "Hexagon" };
                default:
                    return new[] { shape.ToString() };
            }
        }

        private static Sprite LoadBuiltIn2DSprite(BasicSpriteShape shape, out bool rotatedSquareFallback)
        {
            rotatedSquareFallback = false;
            usedSquareFallbackForDiamond = false;

            string[] names = GetCandidateAssetNames(shape);
            foreach (string fileName in names)
            {
                string[] candidatePaths =
                {
                    $"Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/{fileName}.png",
                    $"Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/{fileName}.png"
                };

                foreach (string path in candidatePaths)
                {
                    Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    if (sprite != null)
                    {
                        return sprite;
                    }
                }

                string[] guids = AssetDatabase.FindAssets($"{fileName} t:Sprite", new[] { "Packages/com.unity.2d.sprite" });
                foreach (string guid in guids)
                {
                    string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                    if (string.Equals(Path.GetFileNameWithoutExtension(assetPath), fileName, StringComparison.OrdinalIgnoreCase))
                    {
                        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                        if (sprite != null)
                        {
                            return sprite;
                        }
                    }
                }
            }

            if (shape == BasicSpriteShape.Diamond)
            {
                Sprite square = LoadBuiltIn2DSprite(BasicSpriteShape.Square, out _);
                if (square != null)
                {
                    rotatedSquareFallback = true;
                    usedSquareFallbackForDiamond = true;
                    return square;
                }
            }

            Debug.LogWarning($"[TowerDefense] Could not locate built-in 2D Sprite '{shape}'. Ensure com.unity.2d.sprite package is installed.");
            return null;
        }
    }
}
#endif
