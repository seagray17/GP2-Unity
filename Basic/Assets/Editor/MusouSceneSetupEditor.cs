using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MusouSceneSetupEditor : EditorWindow
{
    private const string DefaultPrefabsFolder = "Assets/Prefabs";

    private string prefabsFolderPath = DefaultPrefabsFolder;
    private float hordeSpawnInterval = 0.45f;
    private int hordeInitialCount = 18;
    private int hordeMaxAliveCount = 60;
    private float minSpawnRadius = 5.5f;
    private float maxSpawnRadius = 7.8f;

    [MenuItem("Tools/2D Monster/Setup Musou Scene")]
    public static void OpenWindow()
    {
        MusouSceneSetupEditor window = GetWindow<MusouSceneSetupEditor>("Musou Scene Setup");
        window.minSize = new Vector2(390f, 250f);
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("무쌍류 씬 자동 구성", EditorStyles.boldLabel);
        prefabsFolderPath = EditorGUILayout.TextField("Prefabs 폴더 경로", prefabsFolderPath);

        EditorGUILayout.Space(6f);
        EditorGUILayout.LabelField("대군 스폰 수치 (MonsterSpawner2D)", EditorStyles.boldLabel);
        hordeSpawnInterval = EditorGUILayout.FloatField("스폰 간격 (초)", hordeSpawnInterval);
        hordeInitialCount = EditorGUILayout.IntField("초기 등장 수", hordeInitialCount);
        hordeMaxAliveCount = EditorGUILayout.IntField("최대 동시 유지 수", hordeMaxAliveCount);
        minSpawnRadius = EditorGUILayout.FloatField("최소 스폰 반경", minSpawnRadius);
        maxSpawnRadius = EditorGUILayout.FloatField("최대 스폰 반경", maxSpawnRadius);

        EditorGUILayout.Space(10f);
        if (GUILayout.Button("프리팹 체력 추가 + 플레이어 프리팹 배치 + 스포너 배치", GUILayout.Height(34f)))
        {
            SetupMusouScene(
                prefabsFolderPath,
                hordeSpawnInterval,
                hordeInitialCount,
                hordeMaxAliveCount,
                minSpawnRadius,
                maxSpawnRadius
            );
        }
    }

    private static void SetupMusouScene(
        string folderPath,
        float spawnInterval,
        int initialCount,
        int maxAliveCount,
        float minRadius,
        float maxRadius
    )
    {
        List<GameObject> monsterPrefabs = FindAndUpgradeMonsterPrefabs(folderPath);
        GameObject playerObj = EnsurePlayerWithMusou(folderPath);

        GameObject spawnerObj = GameObject.Find("MonsterSpawner");
        if (spawnerObj == null)
        {
            spawnerObj = new GameObject("MonsterSpawner");
            Undo.RegisterCreatedObjectUndo(spawnerObj, "Create Musou MonsterSpawner");
        }

        MonsterSpawner2D spawner = spawnerObj.GetComponent<MonsterSpawner2D>();
        if (spawner == null)
        {
            spawner = Undo.AddComponent<MonsterSpawner2D>(spawnerObj);
        }

        SerializedObject serializedSpawner = new SerializedObject(spawner);

        SerializedProperty prefabsProp = serializedSpawner.FindProperty("monsterPrefabs");
        if (prefabsProp != null)
        {
            prefabsProp.arraySize = monsterPrefabs.Count;
            for (int i = 0; i < monsterPrefabs.Count; i++)
            {
                prefabsProp.GetArrayElementAtIndex(i).objectReferenceValue = monsterPrefabs[i];
            }
        }

        SerializedProperty targetProp = serializedSpawner.FindProperty("target");
        if (targetProp != null && playerObj != null)
        {
            targetProp.objectReferenceValue = playerObj.transform;
        }

        SetFloat(serializedSpawner, "spawnInterval", spawnInterval);
        SetInt(serializedSpawner, "initialSpawnCount", initialCount);
        SetInt(serializedSpawner, "maxAliveCount", maxAliveCount);
        SetFloat(serializedSpawner, "minSpawnRadius", minRadius);
        SetFloat(serializedSpawner, "maxSpawnRadius", maxRadius);
        serializedSpawner.ApplyModifiedProperties();

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.IsValid())
        {
            EditorSceneManager.MarkSceneDirty(activeScene);
        }

        Selection.activeGameObject = playerObj != null ? playerObj : spawnerObj;
        Debug.Log($"[MusouSceneSetup] 몬스터 프리팹 {monsterPrefabs.Count}종 등록 및 Player 프리팹 배치 완료.");
    }

    private static List<GameObject> FindAndUpgradeMonsterPrefabs(string folderPath)
    {
        List<GameObject> result = new List<GameObject>();
        if (string.IsNullOrWhiteSpace(folderPath) || !AssetDatabase.IsValidFolder(folderPath))
        {
            return result;
        }

        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { folderPath });
        for (int i = 0; i < guids.Length; i++)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
            GameObject prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefabAsset == null)
            {
                continue;
            }

            bool isPlayerPrefab = prefabAsset.CompareTag("Player")
                || prefabAsset.name == "Player"
                || prefabAsset.GetComponent<PlayerController2D>() != null;
            if (isPlayerPrefab)
            {
                continue;
            }

            bool isMonsterPrefab = prefabAsset.GetComponent<MonsterChase2D>() != null
                || prefabAsset.name.StartsWith("Monster");
            if (!isMonsterPrefab)
            {
                continue;
            }

            if (prefabAsset.GetComponent<MonsterChase2D>() == null || prefabAsset.GetComponent<MonsterHealth2D>() == null)
            {
                GameObject contents = PrefabUtility.LoadPrefabContents(assetPath);
                if (contents.GetComponent<MonsterChase2D>() == null)
                {
                    contents.AddComponent<MonsterChase2D>();
                }
                if (contents.GetComponent<MonsterHealth2D>() == null)
                {
                    contents.AddComponent<MonsterHealth2D>();
                }
                PrefabUtility.SaveAsPrefabAsset(contents, assetPath);
                PrefabUtility.UnloadPrefabContents(contents);
            }

            result.Add(AssetDatabase.LoadAssetAtPath<GameObject>(assetPath));
        }

        return result;
    }

    private static GameObject FindPlayerPrefab(string folderPath)
    {
        if (string.IsNullOrWhiteSpace(folderPath) || !AssetDatabase.IsValidFolder(folderPath))
        {
            return null;
        }

        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { folderPath });
        for (int i = 0; i < guids.Length; i++)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
            GameObject prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefabAsset == null)
            {
                continue;
            }

            if (prefabAsset.name == "Player"
                || prefabAsset.GetComponent<PlayerController2D>() != null
                || prefabAsset.CompareTag("Player"))
            {
                return prefabAsset;
            }
        }

        return null;
    }

    private static GameObject EnsurePlayerWithMusou(string folderPath)
    {
        GameObject playerObj = null;
        try
        {
            playerObj = GameObject.FindGameObjectWithTag("Player");
        }
        catch (UnityException)
        {
            playerObj = null;
        }

        if (playerObj == null)
        {
            PlayerController2D controller = Object.FindFirstObjectByType<PlayerController2D>();
            if (controller != null)
            {
                playerObj = controller.gameObject;
            }
        }

        if (playerObj == null)
        {
            playerObj = GameObject.Find("Player");
        }

        GameObject playerPrefab = FindPlayerPrefab(folderPath);
        if (playerObj != null && playerPrefab != null)
        {
            SpriteRenderer existingRenderer = playerObj.GetComponent<SpriteRenderer>();
            if (existingRenderer == null || existingRenderer.sprite == null || PrefabUtility.GetCorrespondingObjectFromSource(playerObj) == null)
            {
                Vector3 prevPos = playerObj.transform.position;
                Undo.DestroyObjectImmediate(playerObj);
                playerObj = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
                Undo.RegisterCreatedObjectUndo(playerObj, "Instantiate Player Prefab");
                playerObj.transform.position = prevPos;
            }
        }
        else if (playerObj == null && playerPrefab != null)
        {
            playerObj = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            Undo.RegisterCreatedObjectUndo(playerObj, "Instantiate Player Prefab");
            playerObj.transform.position = Vector3.zero;
        }
        else if (playerObj == null)
        {
            playerObj = new GameObject("Player");
            Undo.RegisterCreatedObjectUndo(playerObj, "Create Musou Player");
            playerObj.transform.position = Vector3.zero;
        }

        playerObj.tag = "Player";

        if (playerObj.GetComponent<PlayerController2D>() == null)
        {
            Undo.AddComponent<PlayerController2D>(playerObj);
        }

        SpriteRenderer renderer = playerObj.GetComponent<SpriteRenderer>();
        if (renderer != null && renderer.sortingOrder < 10)
        {
            renderer.sortingOrder = 10;
        }

        if (playerObj.GetComponent<Collider2D>() == null)
        {
            BoxCollider2D collider = Undo.AddComponent<BoxCollider2D>(playerObj);
            collider.size = Vector2.one;
        }

        if (playerObj.GetComponent<PlayerMusouAttack2D>() == null)
        {
            Undo.AddComponent<PlayerMusouAttack2D>(playerObj);
        }

        return playerObj;
    }

    private static void SetFloat(SerializedObject so, string propName, float value)
    {
        SerializedProperty prop = so.FindProperty(propName);
        if (prop != null)
        {
            prop.floatValue = value;
        }
    }

    private static void SetInt(SerializedObject so, string propName, int value)
    {
        SerializedProperty prop = so.FindProperty(propName);
        if (prop != null)
        {
            prop.intValue = value;
        }
    }
}
