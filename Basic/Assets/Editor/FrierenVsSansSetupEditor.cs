using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class FrierenVsSansSetupEditor
{
    private const string PrefabRoot = "Assets/Prefabs/FrierenVsSans";
    private const string MatRoot = "Assets/Materials/FrierenVsSans";

    [MenuItem("Tools/Frieren vs Sans/Build Complete 1v1 Scene & Prefabs")]
    public static void BuildAll()
    {
        EnsureFolder("Assets/Prefabs");
        EnsureFolder(PrefabRoot);
        EnsureFolder("Assets/Materials");
        EnsureFolder(MatRoot);
        EnsureTag("Enemy");

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (particleShader == null)
        {
            particleShader = Shader.Find("Particles/Standard Unlit");
        }
        if (particleShader == null)
        {
            particleShader = shader;
        }

        Material matGround = CreateMaterial("Mat_ArenaGround", shader, new Color(0.08f, 0.09f, 0.13f), Color.black, true);
        Material matPlayer = CreateMaterial("Mat_FrierenPlayer", shader, new Color(0.92f, 0.96f, 1f), new Color(0.25f, 0.65f, 1.0f) * 1.4f, true);
        Material matBoss = CreateMaterial("Mat_SansBoss", shader, new Color(0.9f, 0.92f, 0.98f), new Color(0.0f, 0.55f, 0.95f) * 1.1f, true);
        Material matZoltraak = CreateMaterial("Mat_VfxZoltraak", shader, Color.white, new Color(0.45f, 0.92f, 1.0f) * 2.5f, true);
        Material matDefense = CreateMaterial("Mat_VfxDefenseHex", shader, new Color(0.4f, 0.88f, 1f, 0.55f), new Color(0.35f, 0.85f, 1f) * 1.8f, true);
        Material matCircle = CreateMaterial("Mat_VfxJudradjimCircle", shader, new Color(0.55f, 0.36f, 1f), new Color(0.55f, 0.36f, 1f) * 2.2f, true);
        Material matBolt = CreateMaterial("Mat_VfxJudradjimBolt", shader, new Color(0.75f, 0.9f, 1f), new Color(0.3f, 0.9f, 1f) * 3.0f, true);
        Material matTrail = CreateMaterial("Mat_VfxFlightTrail", shader, new Color(0.7f, 0.95f, 1f), new Color(0.4f, 0.85f, 1f) * 2.0f, true);
        Material matWhiteBone = CreateMaterial("Mat_VfxBoneWhite", shader, new Color(0.96f, 0.97f, 0.98f), new Color(0.85f, 0.9f, 1f) * 0.9f, true);
        Material matBlueBone = CreateMaterial("Mat_VfxBoneBlue", shader, new Color(0f, 0.9f, 1f), new Color(0f, 0.9f, 1f) * 2.2f, true);
        Material matBlaster = CreateMaterial("Mat_VfxGasterBlaster", shader, new Color(0.92f, 0.94f, 0.98f), new Color(0f, 0.82f, 1f) * 1.6f, true);
        Material matEyeFlash = CreateMaterial("Mat_VfxEyeFlash", shader, new Color(0f, 0.95f, 1f), new Color(0f, 0.95f, 1f) * 3.0f, true);
        Material matParticle = CreateMaterial("Mat_VfxParticle", particleShader, Color.white, Color.white, true);

        GameObject zoltraakPrefab = CreateProjectilePrefab("Vfx_Zoltraak", PrimitiveType.Capsule, new Vector3(0.28f, 0.9f, 0.28f), new Vector3(90f, 0f, 0f), matZoltraak, matParticle, 24f, 14f, 2.5f, false, true);
        GameObject defensePrefab = CreateSimpleVfxPrefab("Vfx_DefenseHex", PrimitiveType.Cylinder, new Vector3(2.2f, 0.08f, 2.2f), new Vector3(90f, 0f, 0f), matDefense, matParticle, true);
        GameObject circlePrefab = CreateSimpleVfxPrefab("Vfx_JudradjimCircle", PrimitiveType.Cylinder, new Vector3(6.4f, 0.04f, 6.4f), Vector3.zero, matCircle, matParticle, true);
        GameObject boltPrefab = CreateSimpleVfxPrefab("Vfx_JudradjimBolt", PrimitiveType.Cylinder, new Vector3(0.95f, 5.5f, 0.95f), Vector3.zero, matBolt, matParticle, true);
        GameObject trailPrefab = CreateSimpleVfxPrefab("Vfx_FlightTrail", PrimitiveType.Sphere, new Vector3(0.6f, 0.6f, 1.4f), Vector3.zero, matTrail, matParticle, true);

        GameObject whiteBonePrefab = CreateProjectilePrefab("Vfx_BoneWhite", PrimitiveType.Capsule, new Vector3(0.26f, 0.7f, 0.26f), new Vector3(90f, 0f, 0f), matWhiteBone, matParticle, 14f, 10f, 3.5f, false, false);
        GameObject blueBonePrefab = CreateProjectilePrefab("Vfx_BoneBlue", PrimitiveType.Capsule, new Vector3(0.28f, 0.8f, 0.28f), new Vector3(90f, 0f, 0f), matBlueBone, matParticle, 12f, 15f, 3.8f, true, true);
        GameObject blasterPrefab = CreateGasterBlasterPrefab("Vfx_GasterBlaster", matBlaster, matBlueBone, matParticle);
        GameObject eyeFlashPrefab = CreateSimpleVfxPrefab("Vfx_EyeFlash", PrimitiveType.Sphere, new Vector3(0.65f, 0.65f, 0.65f), Vector3.zero, matEyeFlash, matParticle, true);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        Camera cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.04f, 0.05f, 0.08f);
        camObj.transform.position = new Vector3(0f, 20f, -12f);
        camObj.transform.rotation = Quaternion.Euler(58f, 0f, 0f);

        GameObject lightObj = new GameObject("Directional Light");
        Light dirLight = lightObj.AddComponent<Light>();
        dirLight.type = LightType.Directional;
        dirLight.intensity = 1.15f;
        lightObj.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ground.name = "ArenaGround";
        ground.transform.position = new Vector3(0f, -0.25f, 0f);
        ground.transform.localScale = new Vector3(26f, 0.25f, 26f);
        ground.GetComponent<Renderer>().sharedMaterial = matGround;

        GameObject playerObj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        playerObj.name = "Player_Frieren";
        playerObj.tag = "Player";
        playerObj.transform.position = new Vector3(0f, 1f, -6f);
        playerObj.GetComponent<Renderer>().sharedMaterial = matPlayer;
        Object.DestroyImmediate(playerObj.GetComponent<Collider>());
        CharacterController cc = playerObj.AddComponent<CharacterController>();
        cc.center = Vector3.zero;
        cc.height = 2f;
        cc.radius = 0.5f;
        playerObj.AddComponent<CombatStats>();
        PlayerController playerCtrl = playerObj.AddComponent<PlayerController>();

        GameObject castPoint = new GameObject("CastPoint");
        castPoint.transform.SetParent(playerObj.transform, false);
        castPoint.transform.localPosition = new Vector3(0f, 0.2f, 1.0f);

        SerializedObject playerSo = new SerializedObject(playerCtrl);
        playerSo.FindProperty("castPoint").objectReferenceValue = castPoint.transform;
        playerSo.FindProperty("zoltraakPrefab").objectReferenceValue = zoltraakPrefab;
        playerSo.FindProperty("defenseHexPrefab").objectReferenceValue = defensePrefab;
        playerSo.FindProperty("judradjimCirclePrefab").objectReferenceValue = circlePrefab;
        playerSo.FindProperty("judradjimBoltPrefab").objectReferenceValue = boltPrefab;
        playerSo.FindProperty("flightTrailPrefab").objectReferenceValue = trailPrefab;
        playerSo.ApplyModifiedPropertiesWithoutUndo();

        GameObject bossObj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        bossObj.name = "Boss_Sans";
        bossObj.tag = "Enemy";
        bossObj.transform.position = new Vector3(0f, 1f, 6f);
        bossObj.GetComponent<Renderer>().sharedMaterial = matBoss;
        bossObj.AddComponent<CombatStats>();
        SansBossAI bossAi = bossObj.AddComponent<SansBossAI>();

        SerializedObject bossSo = new SerializedObject(bossAi);
        bossSo.FindProperty("player").objectReferenceValue = playerObj.transform;
        bossSo.FindProperty("whiteBonePrefab").objectReferenceValue = whiteBonePrefab;
        bossSo.FindProperty("blueBonePrefab").objectReferenceValue = blueBonePrefab;
        bossSo.FindProperty("gasterBlasterPrefab").objectReferenceValue = blasterPrefab;
        bossSo.FindProperty("eyeFlashVfxPrefab").objectReferenceValue = eyeFlashPrefab;
        bossSo.ApplyModifiedPropertiesWithoutUndo();

        string scenePath = "Assets/FrierenVsSans_TopDown.unity";
        EditorSceneManager.SaveScene(scene, scenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[FrierenVsSans] 씬 및 VFX 프리팹 재생성 완료: " + scenePath);
    }

    private static GameObject CreateProjectilePrefab(
        string name,
        PrimitiveType type,
        Vector3 scale,
        Vector3 localEuler,
        Material mat,
        Material particleMat,
        float speed,
        float damage,
        float lifeTime,
        bool isBlueAttack,
        bool addParticles)
    {
        GameObject root = new GameObject(name);
        BoxCollider col = root.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(0.6f, 0.6f, 1.4f);

        GameObject visual = GameObject.CreatePrimitive(type);
        visual.name = "Visual";
        Object.DestroyImmediate(visual.GetComponent<Collider>());
        visual.transform.SetParent(root.transform, false);
        visual.transform.localScale = scale;
        visual.transform.localEulerAngles = localEuler;
        visual.GetComponent<Renderer>().sharedMaterial = mat;

        if (addParticles)
        {
            AttachSimpleParticles(root, mat.GetColor("_EmissionColor"), particleMat);
        }

        VfxProjectile proj = root.AddComponent<VfxProjectile>();
        SerializedObject so = new SerializedObject(proj);
        so.FindProperty("speed").floatValue = speed;
        so.FindProperty("damage").floatValue = damage;
        so.FindProperty("lifeTime").floatValue = lifeTime;
        so.FindProperty("isBlueAttack").boolValue = isBlueAttack;
        so.ApplyModifiedPropertiesWithoutUndo();

        string path = Path.Combine(PrefabRoot, name + ".prefab").Replace("\\", "/");
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreateSimpleVfxPrefab(
        string name,
        PrimitiveType type,
        Vector3 scale,
        Vector3 localEuler,
        Material mat,
        Material particleMat,
        bool addParticles)
    {
        GameObject root = new GameObject(name);
        GameObject visual = GameObject.CreatePrimitive(type);
        visual.name = "Visual";
        Object.DestroyImmediate(visual.GetComponent<Collider>());
        visual.transform.SetParent(root.transform, false);
        visual.transform.localScale = scale;
        visual.transform.localEulerAngles = localEuler;
        visual.GetComponent<Renderer>().sharedMaterial = mat;

        if (addParticles)
        {
            AttachSimpleParticles(root, mat.GetColor("_EmissionColor"), particleMat);
        }

        string path = Path.Combine(PrefabRoot, name + ".prefab").Replace("\\", "/");
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreateGasterBlasterPrefab(string name, Material skullMat, Material beamMat, Material particleMat)
    {
        GameObject root = new GameObject(name);

        GameObject skull = GameObject.CreatePrimitive(PrimitiveType.Cube);
        skull.name = "SkullHead";
        Object.DestroyImmediate(skull.GetComponent<Collider>());
        skull.transform.SetParent(root.transform, false);
        skull.transform.localScale = new Vector3(1.25f, 1.0f, 1.65f);
        skull.GetComponent<Renderer>().sharedMaterial = skullMat;

        LineRenderer lr = root.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.positionCount = 2;
        lr.SetPosition(0, new Vector3(0f, 0f, 0.8f));
        lr.SetPosition(1, new Vector3(0f, 0f, 18f));
        lr.startWidth = 0.14f;
        lr.endWidth = 0.14f;
        lr.sharedMaterial = beamMat;

        AttachSimpleParticles(root, new Color(0f, 0.9f, 1f), particleMat);
        root.AddComponent<GasterBlasterVfx>();

        string path = Path.Combine(PrefabRoot, name + ".prefab").Replace("\\", "/");
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static void AttachSimpleParticles(GameObject target, Color color, Material particleMat)
    {
        ParticleSystem ps = target.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startColor = color;
        main.startSize = 0.18f;
        main.startLifetime = 0.35f;
        main.startSpeed = 1.6f;
        var emission = ps.emission;
        emission.rateOverTime = 24f;

        ParticleSystemRenderer psr = target.GetComponent<ParticleSystemRenderer>();
        if (psr != null && particleMat != null)
        {
            psr.sharedMaterial = particleMat;
        }
    }

    private static Material CreateMaterial(string name, Shader shader, Color baseColor, Color emissionColor, bool overwrite)
    {
        string path = Path.Combine(MatRoot, name + ".mat").Replace("\\", "/");
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null && !overwrite) return existing;

        Material mat = existing != null ? existing : new Material(shader);
        mat.shader = shader;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);
        mat.EnableKeyword("_EMISSION");
        if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emissionColor);

        if (existing == null)
        {
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            EditorUtility.SetDirty(mat);
        }
        return mat;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace("\\", "/");
        string folderName = Path.GetFileName(path);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, folderName);
    }

    private static void EnsureTag(string tagName)
    {
        SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty tagsProp = tagManager.FindProperty("tags");
        for (int i = 0; i < tagsProp.arraySize; i++)
        {
            if (tagsProp.GetArrayElementAtIndex(i).stringValue == tagName) return;
        }
        tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
        tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = tagName;
        tagManager.ApplyModifiedProperties();
    }
}
