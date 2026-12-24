using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SkySceneBuilderEditor
{
    private const string SpriteFolder = "Assets/GeneratedSprites";
    private const string SquarePath = SpriteFolder + "/Square.png";
    private const string CirclePath = SpriteFolder + "/Circle.png";

    [MenuItem("Tools/Sky Practice/하늘 장면 자동 배치")]
    public static void BuildSkySceneMenu()
    {
        Sprite square = EnsureSavedSprite(SquarePath, SkySceneBuilder.GetSquareSprite().texture, 64f);
        Sprite circle = EnsureSavedSprite(CirclePath, SkySceneBuilder.GetCircleSprite().texture, 128f);

        GameObject root = SkySceneBuilder.BuildScene();
        foreach (SpriteRenderer sr in root.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr.sprite != null && sr.sprite.name.Contains("Circle"))
                sr.sprite = circle;
            else
                sr.sprite = square;
        }

        Undo.RegisterCreatedObjectUndo(root, "Build Sky Scene");
        Selection.activeGameObject = root;
        EditorSceneManager.MarkSceneDirty(root.scene);
    }

    [MenuItem("Tools/Sky Practice/하늘 장면 삭제")]
    public static void ClearSkySceneMenu()
    {
        GameObject root = GameObject.Find("SkyScene_Root");
        if (root != null)
        {
            Undo.DestroyObjectImmediate(root);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }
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
