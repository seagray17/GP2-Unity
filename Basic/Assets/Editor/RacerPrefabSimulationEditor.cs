using UnityEditor;
using UnityEngine;

public class RacerPrefabSimulationEditor : EditorWindow
{
    private const string DataFolder = "Assets/RacingData";
    private const string PrefabFolder = "Assets/RacingPrefabs";
    private const int RacerCount = 10;

    private RaceTrackData trackData;
    private RacerData[] racerDatas = new RacerData[RacerCount];

    private GameObject trackPrefab;
    private GameObject[] racerPrefabs = new GameObject[RacerCount];
    private bool useSplineTrack = true;
    private Vector2 scrollPos;

    [MenuItem("Tools/2D 레이싱 SO 및 프리팹 시뮬레이션 창")]
    public static void OpenWindow()
    {
        RacerPrefabSimulationEditor window = GetWindow<RacerPrefabSimulationEditor>("SO·프리팹 시뮬레이션");
        window.minSize = new Vector2(380f, 480f);
        window.LoadExistingAssets();
        window.Show();
    }

    [MenuItem("Tools/SO·프리팹 생성 후 바로 시뮬레이션 실행")]
    public static void BuildAndRunSimulation()
    {
        RacerPrefabSimulationEditor window = CreateInstance<RacerPrefabSimulationEditor>();
        window.CreateOrUpdateDataAssets();
        window.CreateOrUpdatePrefabs();
        window.SpawnTrackAndPrefabs();
        DestroyImmediate(window);

        if (!EditorApplication.isPlaying)
        {
            EditorApplication.isPlaying = true;
        }
    }

    private void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
        {
            return;
        }

        string[] parts = path.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(current, parts[i]);
            }
            current = next;
        }
    }

    private void LoadExistingAssets()
    {
        trackData = AssetDatabase.LoadAssetAtPath<RaceTrackData>(DataFolder + "/RaceTrackData.asset");
        trackPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "/RaceTrack2D.prefab");

        for (int i = 0; i < RacerCount; i++)
        {
            string num = (i + 1).ToString("00");
            racerDatas[i] = AssetDatabase.LoadAssetAtPath<RacerData>(DataFolder + "/RacerData_" + num + ".asset");
            racerPrefabs[i] = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "/RacerCar_" + num + ".prefab");
        }
    }

    private T CreateOrLoadAsset<T>(string assetPath, System.Action<T> initializer) where T : ScriptableObject
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(assetPath);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<T>();
            initializer(asset);
            AssetDatabase.CreateAsset(asset, assetPath);
        }
        else
        {
            initializer(asset);
            EditorUtility.SetDirty(asset);
        }
        return asset;
    }

    private void CreateOrUpdateDataAssets()
    {
        EnsureFolder(DataFolder);

        trackData = CreateOrLoadAsset<RaceTrackData>(DataFolder + "/RaceTrackData.asset", t =>
        {
            t.outerRadiusX = 28f;
            t.outerRadiusY = 18f;
            t.innerRadiusX = 18f;
            t.innerRadiusY = 10f;
            t.asphaltColor = new Color(0.22f, 0.24f, 0.27f, 1f);
            t.grassColor = new Color(0.18f, 0.45f, 0.22f, 1f);
            t.startLineColor = Color.white;
            t.trackCenter = Vector2.zero;
            t.textureSize = 256;
            t.startLinePulseSpeed = 2.5f;
        });

        Color[] palette = new Color[]
        {
            new Color(1.00f, 0.90f, 0.12f, 1f),
            new Color(0.20f, 0.60f, 0.95f, 1f),
            new Color(0.25f, 0.85f, 0.40f, 1f),
            new Color(0.95f, 0.25f, 0.25f, 1f),
            new Color(0.72f, 0.35f, 0.95f, 1f),
            new Color(0.98f, 0.48f, 0.18f, 1f),
            new Color(0.18f, 0.88f, 0.85f, 1f),
            new Color(0.95f, 0.35f, 0.68f, 1f),
            new Color(0.62f, 0.90f, 0.22f, 1f),
            new Color(0.92f, 0.92f, 0.95f, 1f)
        };

        for (int i = 0; i < RacerCount; i++)
        {
            int index = i;
            bool isPlayer = (index == 0);
            string num = (index + 1).ToString("00");
            RacerShapeType shape = isPlayer ? RacerShapeType.Triangle : (RacerShapeType)(index % 3);
            Vector2 scale = shape == RacerShapeType.Rectangle
                ? new Vector2(0.95f, 1.45f)
                : (shape == RacerShapeType.Circle ? new Vector2(0.9f, 1.05f) : new Vector2(1.05f, 1.35f));
            float lane = -2.7f + index * 0.6f;
            float startOffset = (RacerCount - 1 - index) * 0.65f;

            racerDatas[index] = CreateOrLoadAsset<RacerData>(DataFolder + "/RacerData_" + num + ".asset", d =>
            {
                d.carName = isPlayer ? "Player-01" : ("Racer-" + num);
                d.isPlayerControlled = isPlayer;
                d.shapeType = shape;
                d.bodyColor = palette[index];
                d.bodyScale = scale;
                d.startLineOffset = startOffset;
                d.laneOffset = lane;
                d.collisionRadius = 0.72f;
                d.baseTurnSpeed = isPlayer ? 135f : (88f + index * 4f);
                d.turnSpeedRandomOffset = new Vector2(-6f, 6f);
                d.baseDriftAbility = Mathf.Clamp(0.65f + (index % 4) * 0.09f, 0.2f, 0.98f);
                d.driftAbilityRandomOffset = new Vector2(-0.06f, 0.06f);
                d.driftAbilityClamp = new Vector2(0.2f, 1.0f);
                d.baseMaxSpeed = isPlayer ? 33f : (27.5f + (index % 5) * 1.2f);
                d.maxSpeedRandomOffset = new Vector2(-2.0f, 2.5f);
                d.maxFuelRandomRange = new Vector2(95f + index * 2f, 120f + index * 2f);
                d.startSpeedRandomRange = new Vector2(2f, 7f);
                d.acceleration = isPlayer ? 14f : (9.5f + (index % 4) * 1.1f);
                d.driftCurvatureThreshold = 0.62f;
                d.driftSpeedRatio = 0.55f;
                d.baseFuelBurn = 1.25f + (index % 3) * 0.15f;
                d.speedFuelBurnFactor = 1.9f + (index % 3) * 0.2f;
                d.driftFuelBurnMultiplier = 1.2f;
                d.emptyFuelDeceleration = 7.2f;
            });
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private void CreateOrUpdatePrefabs()
    {
        EnsureFolder(PrefabFolder);

        if (trackData == null || racerDatas[0] == null)
        {
            CreateOrUpdateDataAssets();
        }

        GameObject tempTrack = new GameObject("RaceTrack2D");
        RaceTrack2D trackComp = tempTrack.AddComponent<RaceTrack2D>();
        trackComp.data = trackData;
        trackPrefab = PrefabUtility.SaveAsPrefabAsset(tempTrack, PrefabFolder + "/RaceTrack2D.prefab");
        DestroyImmediate(tempTrack);

        for (int i = 0; i < RacerCount; i++)
        {
            string num = (i + 1).ToString("00");
            GameObject tempCar = new GameObject("RacerCar_" + num);
            RacerCar carComp = tempCar.AddComponent<RacerCar>();
            carComp.data = racerDatas[i];
            racerPrefabs[i] = PrefabUtility.SaveAsPrefabAsset(tempCar, PrefabFolder + "/RacerCar_" + num + ".prefab");
            DestroyImmediate(tempCar);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private void SpawnTrackAndPrefabs()
    {
        if (trackPrefab == null || racerPrefabs[0] == null)
        {
            CreateOrUpdatePrefabs();
        }

        string[] legacyNames = { "RaceTrack2D", "SplineTrack2D", "Player-01", "Alpha-01", "Beta-02", "Gamma-03", "RacerAlpha", "RacerBeta", "RacerGamma" };
        for (int i = 0; i < legacyNames.Length; i++)
        {
            GameObject existing = GameObject.Find(legacyNames[i]);
            if (existing != null)
            {
                Undo.DestroyObjectImmediate(existing);
            }
        }

        for (int i = 0; i < RacerCount; i++)
        {
            string num = (i + 1).ToString("00");
            GameObject existingRacer = GameObject.Find("Racer-" + num);
            if (existingRacer != null)
            {
                Undo.DestroyObjectImmediate(existingRacer);
            }
            GameObject existingPrefabObj = GameObject.Find("RacerCar_" + num);
            if (existingPrefabObj != null)
            {
                Undo.DestroyObjectImmediate(existingPrefabObj);
            }
        }

        if (useSplineTrack)
        {
            GameObject splineObj = new GameObject("SplineTrack2D");
            Undo.RegisterCreatedObjectUndo(splineObj, "Spawn SplineTrack2D");
            SplineTrack2D spline = splineObj.AddComponent<SplineTrack2D>();
            spline.randomizeOnRKey = true;
            spline.RebuildTrack();
        }
        else
        {
            GameObject trackInstance = (GameObject)PrefabUtility.InstantiatePrefab(trackPrefab);
            Undo.RegisterCreatedObjectUndo(trackInstance, "Spawn RaceTrack2D Prefab");
            trackInstance.name = "RaceTrack2D";
            trackInstance.transform.position = Vector3.zero;
        }

        GameObject firstCar = null;
        for (int i = 0; i < RacerCount; i++)
        {
            GameObject carInstance = (GameObject)PrefabUtility.InstantiatePrefab(racerPrefabs[i]);
            Undo.RegisterCreatedObjectUndo(carInstance, "Spawn RacerCar Prefab");
            carInstance.name = racerDatas[i] != null ? racerDatas[i].carName : ("Racer-" + (i + 1).ToString("00"));
            if (i == 0)
            {
                firstCar = carInstance;
            }
        }

        Camera cam = Camera.main;
        if (cam != null)
        {
            Undo.RecordObject(cam, "Configure 2D Camera");
            Undo.RecordObject(cam.transform, "Move 2D Camera");
            cam.orthographic = true;
            cam.orthographicSize = 22f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
        }

        if (firstCar != null)
        {
            Selection.activeGameObject = firstCar;
        }
    }

    void OnGUI()
    {
        bool runData = false;
        bool runPrefabs = false;
        bool runSpawn = false;
        bool runAll = false;

        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);
        try
        {
            EditorGUILayout.LabelField("단일 RacerCar ScriptableObject & 프리팹 (플레이어 1 + AI 9)", EditorStyles.boldLabel);
            EditorGUILayout.Space(6);

            useSplineTrack = EditorGUILayout.Toggle("스플라인 트랙 사용 (R키 재생성)", useSplineTrack);
            trackData = (RaceTrackData)EditorGUILayout.ObjectField("Track SO", trackData, typeof(RaceTrackData), false);
            trackPrefab = (GameObject)EditorGUILayout.ObjectField("Track 프리팹", trackPrefab, typeof(GameObject), false);

            EditorGUILayout.Space(6);

            for (int i = 0; i < RacerCount; i++)
            {
                string num = (i + 1).ToString("00");
                string label = i == 0 ? "Player 01" : ("Racer " + num);
                racerDatas[i] = (RacerData)EditorGUILayout.ObjectField(label + " SO", racerDatas[i], typeof(RacerData), false);
                racerPrefabs[i] = (GameObject)EditorGUILayout.ObjectField(label + " 프리팹", racerPrefabs[i], typeof(GameObject), false);
            }

            EditorGUILayout.Space(10);

            if (GUILayout.Button("1. ScriptableObject 에셋 생성/갱신 (트랙 + 10대)", GUILayout.Height(28)))
            {
                runData = true;
            }

            if (GUILayout.Button("2. SO 연결된 프리팹 생성/갱신 (트랙 + 10대)", GUILayout.Height(28)))
            {
                runPrefabs = true;
            }

            if (GUILayout.Button("3. 트랙(0,0,0) + 차량 10대 씬 배치", GUILayout.Height(28)))
            {
                runSpawn = true;
            }

            EditorGUILayout.Space(6);

            if (GUILayout.Button("전체 자동 실행 (SO + 프리팹 + 배치 + Play)", GUILayout.Height(34)))
            {
                runAll = true;
            }
        }
        finally
        {
            EditorGUILayout.EndScrollView();
        }

        if (runData)
        {
            CreateOrUpdateDataAssets();
            GUIUtility.ExitGUI();
        }
        else if (runPrefabs)
        {
            CreateOrUpdatePrefabs();
            GUIUtility.ExitGUI();
        }
        else if (runSpawn)
        {
            SpawnTrackAndPrefabs();
            GUIUtility.ExitGUI();
        }
        else if (runAll)
        {
            CreateOrUpdateDataAssets();
            CreateOrUpdatePrefabs();
            SpawnTrackAndPrefabs();
            if (!EditorApplication.isPlaying)
            {
                EditorApplication.isPlaying = true;
            }
            GUIUtility.ExitGUI();
        }
    }
}
