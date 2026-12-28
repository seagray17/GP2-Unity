#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class PrimitiveSwordsmanBuilder : EditorWindow
{
    private const string VisualName = "Visual";
    private const string SwordName = "Sword";

    private GameObject targetPlayer;
    private Material armorMat;
    private Material trimMat;
    private Material cloakMat;
    private Material eyeMat;
    private Material bladeMat;
    private Material gripMat;

    [MenuItem("Tools/Build 100-Primitive Swordsman")]
    public static void OpenWindow()
    {
        PrimitiveSwordsmanBuilder window = GetWindow<PrimitiveSwordsmanBuilder>("100-Primitive Swordsman");
        window.minSize = new Vector2(360f, 300f);
        if (Selection.activeGameObject != null)
        {
            window.targetPlayer = Selection.activeGameObject;
        }
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Target Player Root", EditorStyles.boldLabel);
        targetPlayer = (GameObject)EditorGUILayout.ObjectField("Player Object", targetPlayer, typeof(GameObject), true);

        EditorGUILayout.Space(6f);
        EditorGUILayout.LabelField("Optional Materials (Empty = Auto Color)", EditorStyles.boldLabel);
        armorMat = (Material)EditorGUILayout.ObjectField("Armor", armorMat, typeof(Material), false);
        trimMat = (Material)EditorGUILayout.ObjectField("Trim / Joint", trimMat, typeof(Material), false);
        cloakMat = (Material)EditorGUILayout.ObjectField("Cloak / Plume", cloakMat, typeof(Material), false);
        eyeMat = (Material)EditorGUILayout.ObjectField("Eye Glow", eyeMat, typeof(Material), false);
        bladeMat = (Material)EditorGUILayout.ObjectField("Sword Blade", bladeMat, typeof(Material), false);
        gripMat = (Material)EditorGUILayout.ObjectField("Sword Grip", gripMat, typeof(Material), false);

        EditorGUILayout.Space(12f);
        if (GUILayout.Button("Build 100 Primitives on Player", GUILayout.Height(36f)))
        {
            Build();
        }
    }

    private void Build()
    {
        GameObject root = targetPlayer;
        if (root == null)
        {
            PlayerAnimationController existing = Object.FindFirstObjectByType<PlayerAnimationController>();
            if (existing != null)
            {
                root = existing.gameObject;
            }
            else
            {
                root = new GameObject("Player");
                Undo.RegisterCreatedObjectUndo(root, "Create Player");
            }
            targetPlayer = root;
        }

        SpriteRenderer rootSprite = root.GetComponent<SpriteRenderer>();
        if (rootSprite != null)
        {
            Undo.DestroyObjectImmediate(rootSprite);
        }

        Transform oldVisual = root.transform.Find(VisualName);
        if (oldVisual != null)
        {
            Undo.DestroyObjectImmediate(oldVisual.gameObject);
        }

        Transform oldSword = root.transform.Find(SwordName);
        if (oldSword != null)
        {
            Undo.DestroyObjectImmediate(oldSword.gameObject);
        }

        Material mArmor = armorMat != null ? armorMat : CreateRuntimeMaterial(new Color(0.76f, 0.80f, 0.86f));
        Material mTrim = trimMat != null ? trimMat : CreateRuntimeMaterial(new Color(0.25f, 0.29f, 0.36f));
        Material mCloak = cloakMat != null ? cloakMat : CreateRuntimeMaterial(new Color(0.68f, 0.16f, 0.20f));
        Material mEye = eyeMat != null ? eyeMat : CreateRuntimeMaterial(new Color(0.25f, 0.92f, 1.00f));
        Material mBlade = bladeMat != null ? bladeMat : CreateRuntimeMaterial(new Color(0.90f, 0.94f, 0.99f));
        Material mGrip = gripMat != null ? gripMat : CreateRuntimeMaterial(new Color(0.32f, 0.20f, 0.12f));

        Transform visual = CreatePivot(root.transform, VisualName, Vector3.zero);
        Transform head = CreatePivot(visual, "Head", new Vector3(0f, 0.62f, 0f));
        Transform torso = CreatePivot(visual, "Torso", new Vector3(0f, 0.10f, 0f));
        Transform leftArm = CreatePivot(visual, "LeftArm", new Vector3(-0.08f, 0.30f, -0.24f));
        Transform rightArm = CreatePivot(visual, "RightArm", new Vector3(0.08f, 0.30f, 0.24f));
        Transform legs = CreatePivot(visual, "Legs", new Vector3(0f, -0.28f, 0f));
        Transform sword = CreatePivot(root.transform, SwordName, new Vector3(0.26f, 0.04f, 0.30f));

        int count = 0;

        // 1. Head & Helmet: 18 (Sphere 4, Cube 10, Cylinder 4)
        count += AddPart(head, PrimitiveType.Sphere, "Skull", new Vector3(0f, 0.04f, 0f), Vector3.zero, new Vector3(0.34f, 0.36f, 0.34f), mArmor);
        for (int i = 0; i < 3; i++)
        {
            count += AddPart(
                head,
                PrimitiveType.Sphere,
                $"Plume_{i + 1}",
                new Vector3(-0.08f - i * 0.09f, 0.25f - i * 0.04f, 0f),
                new Vector3(0f, 0f, 18f + i * 14f),
                new Vector3(0.14f - i * 0.02f, 0.10f, 0.10f - i * 0.015f),
                mCloak
            );
        }
        Vector3[] headCubePos =
        {
            new Vector3(0.16f, 0.05f, 0f),
            new Vector3(0.14f, -0.06f, 0f),
            new Vector3(0.06f, 0.19f, 0f),
            new Vector3(-0.06f, 0.18f, 0f),
            new Vector3(0.02f, 0.12f, 0.16f),
            new Vector3(0.02f, 0.12f, -0.16f),
            new Vector3(-0.14f, -0.02f, 0.11f),
            new Vector3(-0.14f, -0.02f, -0.11f)
        };
        Vector3[] headCubeScale =
        {
            new Vector3(0.08f, 0.09f, 0.28f),
            new Vector3(0.10f, 0.09f, 0.24f),
            new Vector3(0.18f, 0.06f, 0.06f),
            new Vector3(0.16f, 0.06f, 0.06f),
            new Vector3(0.22f, 0.05f, 0.04f),
            new Vector3(0.22f, 0.05f, 0.04f),
            new Vector3(0.08f, 0.16f, 0.07f),
            new Vector3(0.08f, 0.16f, 0.07f)
        };
        for (int i = 0; i < headCubePos.Length; i++)
        {
            count += AddPart(head, PrimitiveType.Cube, $"HelmPlate_{i + 1}", headCubePos[i], Vector3.zero, headCubeScale[i], mTrim);
        }
        count += AddPart(head, PrimitiveType.Cube, "Eye_R", new Vector3(0.205f, 0.05f, 0.07f), Vector3.zero, new Vector3(0.03f, 0.03f, 0.06f), mEye);
        count += AddPart(head, PrimitiveType.Cube, "Eye_L", new Vector3(0.205f, 0.05f, -0.07f), Vector3.zero, new Vector3(0.03f, 0.03f, 0.06f), mEye);
        for (int i = 0; i < 4; i++)
        {
            float side = i < 2 ? 1f : -1f;
            float yOff = (i % 2 == 0) ? 0.03f : -0.05f;
            count += AddPart(head, PrimitiveType.Cylinder, $"EarRivet_{i + 1}", new Vector3(-0.02f, yOff, side * 0.175f), new Vector3(90f, 0f, 0f), new Vector3(0.07f, 0.025f, 0.07f), mTrim);
        }

        // 2. Torso, Cuirass & Cloak: 26 (Cube 16, Cylinder 6, Sphere 4)
        for (int i = 0; i < 10; i++)
        {
            float y = 0.24f - i * 0.06f;
            float w = i < 5 ? 0.34f - i * 0.01f : 0.27f + (i - 5) * 0.008f;
            float d = i < 5 ? 0.38f - i * 0.015f : 0.30f;
            Material mat = i == 7 ? mTrim : mArmor;
            count += AddPart(torso, PrimitiveType.Cube, $"TorsoSeg_{i + 1}", new Vector3(0f, y, 0f), Vector3.zero, new Vector3(w, 0.055f, d), mat);
        }
        count += AddPart(torso, PrimitiveType.Cube, "BeltBuckle", new Vector3(0.15f, -0.18f, 0f), Vector3.zero, new Vector3(0.05f, 0.08f, 0.11f), mEye);
        for (int i = 0; i < 5; i++)
        {
            count += AddPart(
                torso,
                PrimitiveType.Cube,
                $"Cloak_{i + 1}",
                new Vector3(-0.20f - i * 0.05f, 0.20f - i * 0.13f, 0f),
                new Vector3(0f, 0f, -18f - i * 3f),
                new Vector3(0.045f, 0.15f, 0.34f + i * 0.025f),
                mCloak
            );
        }
        for (int i = 0; i < 6; i++)
        {
            float y = 0.20f - i * 0.08f;
            count += AddPart(torso, PrimitiveType.Cylinder, $"SpinePipe_{i + 1}", new Vector3(-0.15f, y, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.06f, 0.11f, 0.06f), mTrim);
        }
        Vector3[] torsoSpheres =
        {
            new Vector3(0f, 0.26f, 0.17f),
            new Vector3(0f, 0.26f, -0.17f),
            new Vector3(0f, -0.28f, 0.11f),
            new Vector3(0f, -0.28f, -0.11f)
        };
        for (int i = 0; i < torsoSpheres.Length; i++)
        {
            count += AddPart(torso, PrimitiveType.Sphere, $"TorsoJoint_{i + 1}", torsoSpheres[i], Vector3.zero, new Vector3(0.11f, 0.11f, 0.11f), mTrim);
        }

        // 3. Left Arm & Pauldron: 10 (Sphere 3, Capsule 4, Cube 3)
        count += AddPart(leftArm, PrimitiveType.Sphere, "L_PauldronA", new Vector3(0f, 0.04f, -0.02f), Vector3.zero, new Vector3(0.17f, 0.15f, 0.17f), mArmor);
        count += AddPart(leftArm, PrimitiveType.Sphere, "L_PauldronB", new Vector3(-0.02f, -0.01f, -0.05f), Vector3.zero, new Vector3(0.13f, 0.11f, 0.13f), mTrim);
        count += AddPart(leftArm, PrimitiveType.Sphere, "L_Elbow", new Vector3(0.02f, -0.20f, -0.02f), Vector3.zero, new Vector3(0.10f, 0.10f, 0.10f), mTrim);
        for (int i = 0; i < 4; i++)
        {
            float y = -0.06f - i * 0.095f;
            count += AddPart(leftArm, PrimitiveType.Capsule, $"L_ArmSeg_{i + 1}", new Vector3(0.02f + i * 0.015f, y, -0.02f), new Vector3(0f, 0f, 10f), new Vector3(0.095f, 0.065f, 0.095f), i < 2 ? mArmor : mTrim);
        }
        count += AddPart(leftArm, PrimitiveType.Cube, "L_PauldronTrim", new Vector3(0f, 0.09f, -0.04f), new Vector3(0f, 0f, 12f), new Vector3(0.14f, 0.04f, 0.14f), mCloak);
        count += AddPart(leftArm, PrimitiveType.Cube, "L_Gauntlet", new Vector3(0.07f, -0.34f, -0.02f), new Vector3(0f, 0f, 12f), new Vector3(0.11f, 0.10f, 0.11f), mArmor);
        count += AddPart(leftArm, PrimitiveType.Cube, "L_Fist", new Vector3(0.09f, -0.43f, -0.02f), Vector3.zero, new Vector3(0.10f, 0.09f, 0.10f), mTrim);

        // 4. Right Arm & Sword Hand: 12 (Sphere 3, Capsule 4, Cube 5)
        count += AddPart(rightArm, PrimitiveType.Sphere, "R_PauldronA", new Vector3(0f, 0.04f, 0.02f), Vector3.zero, new Vector3(0.18f, 0.16f, 0.18f), mArmor);
        count += AddPart(rightArm, PrimitiveType.Sphere, "R_PauldronB", new Vector3(0.02f, -0.01f, 0.05f), Vector3.zero, new Vector3(0.14f, 0.12f, 0.14f), mTrim);
        count += AddPart(rightArm, PrimitiveType.Sphere, "R_Elbow", new Vector3(0.08f, -0.17f, 0.04f), Vector3.zero, new Vector3(0.10f, 0.10f, 0.10f), mTrim);
        for (int i = 0; i < 4; i++)
        {
            float x = 0.02f + i * 0.05f;
            float y = -0.06f - i * 0.065f;
            count += AddPart(rightArm, PrimitiveType.Capsule, $"R_ArmSeg_{i + 1}", new Vector3(x, y, 0.04f), new Vector3(0f, 0f, 32f), new Vector3(0.095f, 0.065f, 0.095f), i < 2 ? mArmor : mTrim);
        }
        count += AddPart(rightArm, PrimitiveType.Cube, "R_PauldronTrim", new Vector3(0f, 0.09f, 0.04f), new Vector3(0f, 0f, -12f), new Vector3(0.15f, 0.04f, 0.15f), mCloak);
        count += AddPart(rightArm, PrimitiveType.Cube, "R_Gauntlet", new Vector3(0.16f, -0.24f, 0.05f), new Vector3(0f, 0f, 35f), new Vector3(0.11f, 0.10f, 0.11f), mArmor);
        count += AddPart(rightArm, PrimitiveType.Cube, "R_HandBack", new Vector3(0.20f, -0.27f, 0.06f), Vector3.zero, new Vector3(0.10f, 0.08f, 0.10f), mTrim);
        count += AddPart(rightArm, PrimitiveType.Cube, "R_FingerUpper", new Vector3(0.24f, -0.24f, 0.06f), Vector3.zero, new Vector3(0.05f, 0.045f, 0.095f), mArmor);
        count += AddPart(rightArm, PrimitiveType.Cube, "R_FingerLower", new Vector3(0.24f, -0.29f, 0.06f), Vector3.zero, new Vector3(0.05f, 0.045f, 0.095f), mArmor);

        // 5. Legs & Boots (Left & Right): 18 (Sphere 4, Capsule 6, Cube 8)
        for (int s = 0; s < 2; s++)
        {
            float z = s == 0 ? 0.11f : -0.11f;
            float xBias = s == 0 ? 0.06f : -0.06f;
            string sideTag = s == 0 ? "R" : "L";

            count += AddPart(legs, PrimitiveType.Sphere, $"{sideTag}_Hip", new Vector3(xBias * 0.5f, 0f, z), Vector3.zero, new Vector3(0.12f, 0.12f, 0.12f), mTrim);
            count += AddPart(legs, PrimitiveType.Sphere, $"{sideTag}_Knee", new Vector3(xBias, -0.28f, z), Vector3.zero, new Vector3(0.11f, 0.11f, 0.11f), mArmor);
            count += AddPart(legs, PrimitiveType.Capsule, $"{sideTag}_Thigh", new Vector3(xBias * 0.75f, -0.14f, z), Vector3.zero, new Vector3(0.115f, 0.11f, 0.115f), mArmor);
            count += AddPart(legs, PrimitiveType.Capsule, $"{sideTag}_Shin", new Vector3(xBias, -0.43f, z), Vector3.zero, new Vector3(0.105f, 0.11f, 0.105f), mTrim);
            count += AddPart(legs, PrimitiveType.Capsule, $"{sideTag}_Ankle", new Vector3(xBias, -0.55f, z), Vector3.zero, new Vector3(0.09f, 0.05f, 0.09f), mArmor);
            count += AddPart(legs, PrimitiveType.Cube, $"{sideTag}_Greave", new Vector3(xBias + 0.045f, -0.42f, z), Vector3.zero, new Vector3(0.05f, 0.22f, 0.11f), mArmor);
            count += AddPart(legs, PrimitiveType.Cube, $"{sideTag}_BootBody", new Vector3(xBias + 0.04f, -0.59f, z), Vector3.zero, new Vector3(0.22f, 0.08f, 0.12f), mTrim);
            count += AddPart(legs, PrimitiveType.Cube, $"{sideTag}_BootToe", new Vector3(xBias + 0.16f, -0.60f, z), Vector3.zero, new Vector3(0.09f, 0.06f, 0.11f), mArmor);
            count += AddPart(legs, PrimitiveType.Cube, $"{sideTag}_BootHeel", new Vector3(xBias - 0.04f, -0.625f, z), Vector3.zero, new Vector3(0.09f, 0.04f, 0.12f), mTrim);
        }

        // 6. Sword (pivot at grip center, blade along +Y): 16 (Cube 11, Cylinder 3, Sphere 2)
        count += AddPart(sword, PrimitiveType.Sphere, "PommelCore", new Vector3(0f, -0.18f, 0f), Vector3.zero, new Vector3(0.085f, 0.085f, 0.085f), mTrim);
        count += AddPart(sword, PrimitiveType.Sphere, "PommelGem", new Vector3(0f, -0.225f, 0f), Vector3.zero, new Vector3(0.048f, 0.048f, 0.048f), mEye);
        count += AddPart(sword, PrimitiveType.Cylinder, "GripCore", new Vector3(0f, -0.02f, 0f), Vector3.zero, new Vector3(0.048f, 0.14f, 0.048f), mGrip);
        count += AddPart(sword, PrimitiveType.Cylinder, "GripRingLow", new Vector3(0f, -0.08f, 0f), Vector3.zero, new Vector3(0.062f, 0.015f, 0.062f), mTrim);
        count += AddPart(sword, PrimitiveType.Cylinder, "GripRingHigh", new Vector3(0f, 0.05f, 0f), Vector3.zero, new Vector3(0.062f, 0.015f, 0.062f), mTrim);
        count += AddPart(sword, PrimitiveType.Cube, "GuardCenter", new Vector3(0f, 0.13f, 0f), Vector3.zero, new Vector3(0.11f, 0.06f, 0.12f), mTrim);
        count += AddPart(sword, PrimitiveType.Cube, "GuardWingFront", new Vector3(0.11f, 0.145f, 0f), new Vector3(0f, 0f, 12f), new Vector3(0.14f, 0.04f, 0.075f), mTrim);
        count += AddPart(sword, PrimitiveType.Cube, "GuardWingBack", new Vector3(-0.11f, 0.145f, 0f), new Vector3(0f, 0f, -12f), new Vector3(0.14f, 0.04f, 0.075f), mTrim);
        count += AddPart(sword, PrimitiveType.Cube, "GuardGem", new Vector3(0f, 0.13f, 0.065f), new Vector3(0f, 0f, 45f), new Vector3(0.045f, 0.045f, 0.02f), mEye);
        for (int i = 0; i < 6; i++)
        {
            float y = 0.25f + i * 0.16f;
            float width = 0.11f - i * 0.008f;
            count += AddPart(sword, PrimitiveType.Cube, $"BladeSeg_{i + 1}", new Vector3(0f, y, 0f), Vector3.zero, new Vector3(width, 0.165f, 0.032f), mBlade);
        }
        count += AddPart(sword, PrimitiveType.Cube, "BladeTip", new Vector3(0f, 1.18f, 0f), new Vector3(0f, 0f, 45f), new Vector3(0.056f, 0.056f, 0.028f), mBlade);

        Selection.activeGameObject = root;
        EditorGUIUtility.PingObject(root);
        Debug.Log($"[PrimitiveSwordsmanBuilder] Created {count} primitive shapes under '{root.name}'.");
    }

    private static Transform CreatePivot(Transform parent, string name, Vector3 localPos)
    {
        GameObject go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        return go.transform;
    }

    private static int AddPart(
        Transform parent,
        PrimitiveType type,
        string name,
        Vector3 localPos,
        Vector3 localEuler,
        Vector3 localScale,
        Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localEulerAngles = localEuler;
        go.transform.localScale = localScale;

        Collider col = go.GetComponent<Collider>();
        if (col != null)
        {
            Object.DestroyImmediate(col);
        }

        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        if (mr != null && mat != null)
        {
            mr.sharedMaterial = mat;
        }

        return 1;
    }

    private static Material CreateRuntimeMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }
        Material mat = new Material(shader);
        mat.color = color;
        return mat;
    }
}
#endif
