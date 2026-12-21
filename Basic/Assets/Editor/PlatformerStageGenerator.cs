#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

public class PlatformerStageGenerator : EditorWindow
{
    private float stageLength = 100f;
    private int randomSeed = 42;
    private bool clearExistingGenerated = true;

    [MenuItem("Tools/2D Platformer/Generate 100m Trap Stage")]
    public static void ShowWindow()
    {
        GetWindow<PlatformerStageGenerator>("100m 함정 스테이지 생성기");
    }

    private void OnGUI()
    {
        GUILayout.Label("Unity 6 2D 고양이 마리오류 스테이지 자동 생성기", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        stageLength = EditorGUILayout.FloatField("스테이지 총 길이 (가로)", stageLength);
        randomSeed = EditorGUILayout.IntField("랜덤 시드 (지형 패턴)", randomSeed);
        clearExistingGenerated = EditorGUILayout.Toggle("기존 생성된 스테이지 삭제 후 재생성", clearExistingGenerated);

        EditorGUILayout.Space();
        EditorGUILayout.HelpBox(
            "실행 전 확인사항:\n" +
            "1. Assets/Scripts 폴더에 PlayerController, GoalFlag, FallingTrap, TrapTriggerZone, FakeGroundTrap, PlatformSnapCamera, GameManager 스크립트가 컴파일되어 있어야 합니다.\n" +
            "2. 'Ground' 태그가 없으면 이 에디터가 자동으로 등록합니다.",
            MessageType.Info
        );

        EditorGUILayout.Space();
        if (GUILayout.Button("스테이지 씬에 자동 생성하기", GUILayout.Height(40)))
        {
            GenerateStage();
        }
    }

    private void GenerateStage()
    {
        EnsureTagExists("Ground");

        if (clearExistingGenerated)
        {
            string[] oldNames = { "Player", "Level_Grounds", "GoalFlag", "Traps", "GameManager" };
            foreach (string objName in oldNames)
            {
                GameObject existing = GameObject.Find(objName);
                if (existing != null)
                {
                    Undo.DestroyObjectImmediate(existing);
                }
            }
        }

        Random.InitState(randomSeed);
        Sprite squareSprite = CreateSolidSquareSprite();

        // GameManager 생성
        GameObject gmObj = new GameObject("GameManager");
        Undo.RegisterCreatedObjectUndo(gmObj, "Create GameManager");
        GameManager gm = gmObj.AddComponent<GameManager>();
        SerializedObject gmSo = new SerializedObject(gm);
        if (gmSo.FindProperty("fallDeathY") != null)
            gmSo.FindProperty("fallDeathY").floatValue = -8f;
        gmSo.ApplyModifiedProperties();

        // Player 생성
        GameObject playerObj = CreateSpriteObject("Player", squareSprite, new Color(0.23f, 0.51f, 0.96f), new Vector3(0f, 1.5f, 0f), new Vector3(1f, 1f, 1f));
        playerObj.tag = "Player";
        Rigidbody2D playerRb = playerObj.AddComponent<Rigidbody2D>();
        playerRb.bodyType = RigidbodyType2D.Dynamic;
        playerRb.gravityScale = 2.5f;
        playerRb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        playerRb.interpolation = RigidbodyInterpolation2D.Interpolate;
        playerRb.constraints = RigidbodyConstraints2D.FreezeRotation;

        BoxCollider2D playerCol = playerObj.AddComponent<BoxCollider2D>();
        playerCol.size = Vector2.one;

        PlayerController pc = playerObj.AddComponent<PlayerController>();
        SerializedObject pcSo = new SerializedObject(pc);
        if (pcSo.FindProperty("moveSpeed") != null) pcSo.FindProperty("moveSpeed").floatValue = 6f;
        if (pcSo.FindProperty("jumpForce") != null) pcSo.FindProperty("jumpForce").floatValue = 11f;
        pcSo.ApplyModifiedProperties();

        // Main Camera 세팅 (Orthographic Size = 4.5, Offset Y = 1.5)
        float camSize = 4.5f;
        float camOffsetY = 1.5f;
        Camera mainCam = Camera.main;
        if (mainCam == null) mainCam = Object.FindFirstObjectByType<Camera>();
        if (mainCam != null)
        {
            mainCam.orthographic = true;
            mainCam.orthographicSize = camSize;
            mainCam.transform.position = new Vector3(0f, camOffsetY, -10f);

            PlatformSnapCamera snapCam = mainCam.GetComponent<PlatformSnapCamera>();
            if (snapCam == null) snapCam = mainCam.gameObject.AddComponent<PlatformSnapCamera>();

            SerializedObject camSo = new SerializedObject(snapCam);
            if (camSo.FindProperty("target") != null) camSo.FindProperty("target").objectReferenceValue = playerObj.transform;
            if (camSo.FindProperty("offset") != null) camSo.FindProperty("offset").vector2Value = new Vector2(0f, camOffsetY);
            if (camSo.FindProperty("smoothTimeX") != null) camSo.FindProperty("smoothTimeX").floatValue = 0.12f;
            if (camSo.FindProperty("smoothTimeY") != null) camSo.FindProperty("smoothTimeY").floatValue = 0.15f;
            if (camSo.FindProperty("snapOnlyWhenGrounded") != null) camSo.FindProperty("snapOnlyWhenGrounded").boolValue = true;
            if (camSo.FindProperty("minCameraY") != null) camSo.FindProperty("minCameraY").floatValue = -3f;
            camSo.ApplyModifiedProperties();
        }

        GameObject groundsParent = new GameObject("Level_Grounds");
        Undo.RegisterCreatedObjectUndo(groundsParent, "Create Level_Grounds");

        GameObject trapsParent = new GameObject("Traps");
        Undo.RegisterCreatedObjectUndo(trapsParent, "Create Traps");

        Color groundColor = new Color(0.55f, 0.65f, 0.75f);
        Color trapColor = new Color(0.95f, 0.25f, 0.25f);

        CreateGroundBlock("Ground_Start", squareSprite, groundColor, new Vector3(2f, -1f, 0f), new Vector3(10f, 1f, 1f), groundsParent.transform);

        float currentX = 7f;
        float currentY = -1f;
        int segmentIndex = 1;
        int potIndex = 1;
        int fakeIndex = 1;

        while (currentX < stageLength - 6f)
        {
            float progress = Mathf.Clamp01(currentX / stageLength);

            float gap = Random.Range(Mathf.Lerp(1.4f, 2.6f, progress), Mathf.Lerp(2.2f, 4.1f, progress));
            currentX += gap;

            float deltaY = Random.Range(Mathf.Lerp(-1.0f, -2.0f, progress), Mathf.Lerp(1.2f, 2.2f, progress));
            currentY = Mathf.Clamp(currentY + deltaY, -3.5f, 3.5f);

            float platformWidth = Random.Range(Mathf.Lerp(4.5f, 2.2f, progress), Mathf.Lerp(7.0f, 3.8f, progress));
            float centerX = currentX + platformWidth * 0.5f;

            float fakeChance = Mathf.Lerp(0.10f, 0.45f, progress);
            bool isFakeGround = (segmentIndex > 1) && (Random.value < fakeChance);

            if (isFakeGround)
            {
                GameObject fakeObj = CreateSpriteObject(
                    $"FakeGround_{fakeIndex:00}",
                    squareSprite,
                    groundColor,
                    new Vector3(centerX, currentY, 0f),
                    new Vector3(platformWidth, 1f, 1f),
                    trapsParent.transform
                );
                fakeObj.tag = "Ground";
                fakeObj.AddComponent<BoxCollider2D>();

                FakeGroundTrap fakeTrap = fakeObj.AddComponent<FakeGroundTrap>();
                SerializedObject fakeSo = new SerializedObject(fakeTrap);
                if (fakeSo.FindProperty("disappearDelay") != null)
                {
                    fakeSo.FindProperty("disappearDelay").floatValue = Mathf.Lerp(0.35f, 0.18f, progress);
                }
                if (fakeSo.FindProperty("blinkBeforeDisappear") != null)
                {
                    fakeSo.FindProperty("blinkBeforeDisappear").boolValue = true;
                }
                fakeSo.ApplyModifiedProperties();

                fakeIndex++;
                currentX += platformWidth * 0.7f;
                segmentIndex++;
                continue;
            }

            CreateGroundBlock(
                $"Ground_Platform_{segmentIndex:00}",
                squareSprite,
                groundColor,
                new Vector3(centerX, currentY, 0f),
                new Vector3(platformWidth, 1f, 1f),
                groundsParent.transform
            );

            float fallingTrapChance = Mathf.Lerp(0.25f, 0.85f, progress);
            if (Random.value < fallingTrapChance)
            {
                CreateFallingPotSet(
                    potIndex++,
                    squareSprite,
                    trapColor,
                    centerX,
                    currentY,
                    camSize,
                    camOffsetY,
                    progress,
                    trapsParent.transform
                );

                if (progress > 0.55f && platformWidth >= 3.2f && Random.value < 0.5f)
                {
                    CreateFallingPotSet(
                        potIndex++,
                        squareSprite,
                        trapColor,
                        centerX + 1.3f,
                        currentY,
                        camSize,
                        camOffsetY,
                        progress,
                        trapsParent.transform
                    );
                }
            }

            currentX += platformWidth;
            segmentIndex++;
        }

        float goalGroundX = stageLength;
        float goalGroundY = Mathf.Clamp(currentY, -2f, 2f);
        CreateGroundBlock("Ground_Goal", squareSprite, groundColor, new Vector3(goalGroundX, goalGroundY, 0f), new Vector3(8f, 1f, 1f), groundsParent.transform);

        CreateGoalFlag(squareSprite, new Vector3(goalGroundX + 1.5f, goalGroundY + 0.5f, 0f));

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene()
        );

        Debug.Log($"[스테이지 생성 완료] 총 길이 약 {goalGroundX}m, 일반 발판 {segmentIndex}개, 가짜 발판 {fakeIndex - 1}개, 낙하 함정 {potIndex - 1}개가 배치되었습니다.");
    }

    private void CreateGroundBlock(string name, Sprite sprite, Color color, Vector3 pos, Vector3 scale, Transform parent)
    {
        GameObject obj = CreateSpriteObject(name, sprite, color, pos, scale, parent);
        obj.tag = "Ground";
        obj.AddComponent<BoxCollider2D>();
    }

    private void CreateFallingPotSet(int index, Sprite sprite, Color color, float baseX, float groundY, float camSize, float camOffsetY, float progress, Transform parent)
    {
        GameObject setRoot = new GameObject($"Trap_FallingPot_{index:00}");
        setRoot.transform.SetParent(parent);
        setRoot.transform.position = new Vector3(baseX, groundY, 0f);
        Undo.RegisterCreatedObjectUndo(setRoot, "Create FallingPot Set");

        // 플레이어가 해당 발판에 서 있을 때의 카메라 상단 경계(groundY + 1.0 + camOffsetY + camSize)보다 완전히 위쪽 화면 밖에 배치
        float cameraTopRelativeToGround = 1.0f + camOffsetY + camSize;
        float potHeight = cameraTopRelativeToGround + Random.Range(1.2f, 2.2f);

        GameObject potObj = CreateSpriteObject(
            "FallingPot",
            sprite,
            color,
            new Vector3(baseX, groundY + potHeight, 0f),
            new Vector3(1.1f, 1.1f, 1f),
            setRoot.transform
        );

        Rigidbody2D potRb = potObj.AddComponent<Rigidbody2D>();
        potRb.bodyType = RigidbodyType2D.Kinematic;
        potRb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        potRb.constraints = RigidbodyConstraints2D.FreezeRotation;

        potObj.AddComponent<BoxCollider2D>();

        FallingTrap fallingTrap = potObj.AddComponent<FallingTrap>();
        SerializedObject trapSo = new SerializedObject(fallingTrap);
        // 높이가 높아진 만큼 낙하 속도가 답답하지 않도록 기본 중력 배율 상향 (4.5 -> 9.0)
        if (trapSo.FindProperty("fallGravityScale") != null)
            trapSo.FindProperty("fallGravityScale").floatValue = Mathf.Lerp(4.5f, 9.0f, progress);
        if (trapSo.FindProperty("destroyOnHit") != null)
            trapSo.FindProperty("destroyOnHit").boolValue = true;
        if (trapSo.FindProperty("destroyDelayAfterHit") != null)
            trapSo.FindProperty("destroyDelayAfterHit").floatValue = 0.05f;
        trapSo.ApplyModifiedProperties();

        // 높은 곳에서 떨어지는 시간을 고려해 플레이어가 조금 더 일찍 감지되도록 트리거 위치 조정
        float triggerLeadOffset = Mathf.Lerp(-0.9f, -1.6f, progress);
        GameObject triggerObj = new GameObject("TriggerZone");
        triggerObj.transform.SetParent(setRoot.transform);
        triggerObj.transform.position = new Vector3(baseX + triggerLeadOffset, groundY + 2.5f, 0f);

        BoxCollider2D triggerCol = triggerObj.AddComponent<BoxCollider2D>();
        triggerCol.isTrigger = true;
        triggerCol.size = new Vector2(1.4f, 5.5f);

        TrapTriggerZone triggerZone = triggerObj.AddComponent<TrapTriggerZone>();
        SerializedObject tzSo = new SerializedObject(triggerZone);
        if (tzSo.FindProperty("targetTrap") != null)
            tzSo.FindProperty("targetTrap").objectReferenceValue = fallingTrap;
        tzSo.ApplyModifiedProperties();
    }

    private void CreateGoalFlag(Sprite sprite, Vector3 basePos)
    {
        GameObject goalRoot = new GameObject("GoalFlag");
        goalRoot.transform.position = basePos;
        Undo.RegisterCreatedObjectUndo(goalRoot, "Create GoalFlag");

        GameObject bongObj = CreateSpriteObject(
            "bong",
            sprite,
            new Color(0.95f, 0.95f, 0.95f),
            basePos + new Vector3(0f, 1.5f, 0f),
            new Vector3(0.2f, 3f, 1f),
            goalRoot.transform
        );

        BoxCollider2D bongCol = bongObj.AddComponent<BoxCollider2D>();
        bongCol.isTrigger = true;

        GoalFlag gf = bongObj.AddComponent<GoalFlag>();
        SerializedObject gfSo = new SerializedObject(gf);
        if (gfSo.FindProperty("restartDelay") != null)
            gfSo.FindProperty("restartDelay").floatValue = 1.5f;
        gfSo.ApplyModifiedProperties();

        CreateSpriteObject(
            "Flag",
            sprite,
            new Color(0.98f, 0.8f, 0.08f),
            basePos + new Vector3(0.55f, 2.5f, 0f),
            new Vector3(1.0f, 0.7f, 1f),
            goalRoot.transform
        );
    }

    private GameObject CreateSpriteObject(string name, Sprite sprite, Color color, Vector3 pos, Vector3 scale, Transform parent = null)
    {
        GameObject obj = new GameObject(name);
        if (parent != null) obj.transform.SetParent(parent);
        obj.transform.position = pos;
        obj.transform.localScale = scale;

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;

        Undo.RegisterCreatedObjectUndo(obj, $"Create {name}");
        return obj;
    }

    private Sprite CreateSolidSquareSprite()
    {
        string folderPath = "Assets/GeneratedSprites";
        if (!AssetDatabase.IsValidFolder(folderPath))
        {
            AssetDatabase.CreateFolder("Assets", "GeneratedSprites");
        }

        string assetPath = $"{folderPath}/SolidSquare.png";
        Texture2D existingTex = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        if (existingTex == null)
        {
            Texture2D tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            Color[] cols = new Color[32 * 32];
            for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
            tex.SetPixels(cols);
            tex.Apply();

            byte[] pngData = tex.EncodeToPNG();
            System.IO.File.WriteAllBytes(assetPath, pngData);
            AssetDatabase.ImportAsset(assetPath);

            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spritePixelsPerUnit = 32f;
                importer.filterMode = FilterMode.Point;
                importer.SaveAndReimport();
            }
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private void EnsureTagExists(string tagName)
    {
        SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty tagsProp = tagManager.FindProperty("tags");

        for (int i = 0; i < tagsProp.arraySize; i++)
        {
            if (tagsProp.GetArrayElementAtIndex(i).stringValue.Equals(tagName))
                return;
        }

        tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
        tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = tagName;
        tagManager.ApplyModifiedProperties();
    }
}
#endif
