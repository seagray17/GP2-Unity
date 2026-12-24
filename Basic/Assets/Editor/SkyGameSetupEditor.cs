using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SkyGameSetupEditor
{
    private const string RootName = "SkyLayeredScene_Root";
    private const string DiamondPath = "Assets/GeneratedSprites/Diamond.png";
    private const string CirclePath = "Assets/GeneratedSprites/Circle.png";

    [MenuItem("Tools/Sky Practice/하늘 비행 게임 자동 세팅")]
    public static void SetupSkyFlightGame()
    {
        SkyLayeredSceneEditor.BuildFiveLayerSkyScene();

        GameObject root = GameObject.Find(RootName);
        if (root == null)
            return;

        ParallaxLayerController oldParallax = root.GetComponent<ParallaxLayerController>();
        if (oldParallax != null)
        {
            Undo.DestroyObjectImmediate(oldParallax);
        }

        InfiniteSkyLoop loop = root.GetComponent<InfiniteSkyLoop>();
        if (loop == null)
        {
            loop = Undo.AddComponent<InfiniteSkyLoop>(root);
        }

        Transform airplane = root.transform.Find("04_Playfield/Airplane");
        SkyPlayerInput playerInput = null;
        if (airplane != null)
        {
            playerInput = airplane.GetComponent<SkyPlayerInput>();
            if (playerInput == null)
            {
                playerInput = Undo.AddComponent<SkyPlayerInput>(airplane.gameObject);
            }

            if (airplane.GetComponent<SkyPlayerController>() == null)
            {
                Undo.AddComponent<SkyPlayerController>(airplane.gameObject);
            }

            loop.BindPlayerInput(playerInput);
            Selection.activeGameObject = airplane.gameObject;
        }

        SkyGameManager manager = root.GetComponent<SkyGameManager>();
        if (manager == null)
        {
            manager = Undo.AddComponent<SkyGameManager>(root);
        }

        Sprite starSprite = AssetDatabase.LoadAssetAtPath<Sprite>(DiamondPath);
        Sprite cloudSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CirclePath);
        manager.Configure(airplane, loop, starSprite, cloudSprite);

        EditorUtility.SetDirty(loop);
        EditorUtility.SetDirty(manager);
        EditorSceneManager.MarkSceneDirty(root.scene);
    }
}
