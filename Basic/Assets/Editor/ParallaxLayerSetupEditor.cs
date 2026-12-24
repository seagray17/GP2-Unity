using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ParallaxLayerSetupEditor
{
    private static readonly string[] SupportedRoots =
    {
        "SpaceLayeredScene_Root",
        "SkyLayeredScene_Root"
    };

    [MenuItem("Tools/Parallax/현재 5단계 장면에 패럴랙스 자동 적용")]
    public static void AttachParallaxToActiveScene()
    {
        int appliedCount = 0;

        foreach (string rootName in SupportedRoots)
        {
            GameObject root = GameObject.Find(rootName);
            if (root == null)
                continue;

            ParallaxLayerController controller = root.GetComponent<ParallaxLayerController>();
            if (controller == null)
            {
                controller = Undo.AddComponent<ParallaxLayerController>(root);
            }
            else
            {
                Undo.RecordObject(controller, "Configure Parallax Layer Controller");
            }

            controller.AutoBindLayers();
            EditorUtility.SetDirty(controller);
            Selection.activeGameObject = root;
            EditorSceneManager.MarkSceneDirty(root.scene);
            appliedCount++;
        }

        if (appliedCount == 0)
        {
            EditorUtility.DisplayDialog(
                "패럴랙스 적용 안내",
                "하이어라키에서 SpaceLayeredScene_Root 또는 SkyLayeredScene_Root를 찾지 못했습니다.\n먼저 5단계 우주 또는 하늘 장면을 배치해 주세요.",
                "확인"
            );
        }
    }

    [MenuItem("Tools/Parallax/현재 5단계 장면에서 패럴랙스 제거")]
    public static void RemoveParallaxFromActiveScene()
    {
        foreach (string rootName in SupportedRoots)
        {
            GameObject root = GameObject.Find(rootName);
            if (root == null)
                continue;

            ParallaxLayerController controller = root.GetComponent<ParallaxLayerController>();
            if (controller != null)
            {
                Undo.DestroyObjectImmediate(controller);
                EditorSceneManager.MarkSceneDirty(root.scene);
            }
        }
    }
}
