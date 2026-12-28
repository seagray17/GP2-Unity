#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public class SideViewGameSetupEditor : EditorWindow
{
    private const string DefaultControllerPath = "Assets/Animations/PlayerAnimatorController.controller";
    private const string DefaultClipsFolder = "Assets/Animations/GeneratedClips";
    private const string VisualChildName = "Visual";

    private GameObject targetPlayer;
    private string controllerAssetPath = DefaultControllerPath;
    private string clipsFolder = DefaultClipsFolder;
    private string swordChildName = "Sword";
    private AnimationClip idleClip;
    private AnimationClip walkClip;
    private AnimationClip attackClip;
    private AnimationClip hitClip;
    private AnimationClip deathClip;
    private AnimationClip guardClip;

    private float groundY = -1.5f;
    private float minX = -7.5f;
    private float maxX = 7.5f;
    private float enemyMaxHealth = 100f;
    private float enemyDamage = 20f;

    [MenuItem("Tools/SideView Game Setup")]
    public static void OpenWindow()
    {
        SideViewGameSetupEditor window = GetWindow<SideViewGameSetupEditor>("SideView Game Setup");
        window.minSize = new Vector2(380f, 480f);
        window.targetPlayer = FindExistingPlayer(null);
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Target Player", EditorStyles.boldLabel);
        targetPlayer = (GameObject)EditorGUILayout.ObjectField("Player Object", targetPlayer, typeof(GameObject), true);

        EditorGUILayout.Space(6f);
        EditorGUILayout.LabelField("Paths & Child Names", EditorStyles.boldLabel);
        controllerAssetPath = EditorGUILayout.TextField("Controller Path", controllerAssetPath);
        clipsFolder = EditorGUILayout.TextField("Generated Clips Folder", clipsFolder);
        swordChildName = EditorGUILayout.TextField("Sword Child Name", swordChildName);

        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField("Animation Clips (Empty = Auto Generate)", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Generated clips animate only Visual & Sword Rotation/Scale (no Position keys), so root movement is never overridden.",
            MessageType.Info
        );
        idleClip = (AnimationClip)EditorGUILayout.ObjectField("Idle", idleClip, typeof(AnimationClip), false);
        walkClip = (AnimationClip)EditorGUILayout.ObjectField("walk", walkClip, typeof(AnimationClip), false);
        attackClip = (AnimationClip)EditorGUILayout.ObjectField("Attack", attackClip, typeof(AnimationClip), false);
        hitClip = (AnimationClip)EditorGUILayout.ObjectField("Hit", hitClip, typeof(AnimationClip), false);
        deathClip = (AnimationClip)EditorGUILayout.ObjectField("Death", deathClip, typeof(AnimationClip), false);
        guardClip = (AnimationClip)EditorGUILayout.ObjectField("Guard", guardClip, typeof(AnimationClip), false);

        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField("SideView Stage & Enemy", EditorStyles.boldLabel);
        groundY = EditorGUILayout.FloatField("Ground Y", groundY);
        minX = EditorGUILayout.FloatField("Min X", minX);
        maxX = EditorGUILayout.FloatField("Max X", maxX);
        enemyMaxHealth = EditorGUILayout.FloatField("Enemy Max Health", enemyMaxHealth);
        enemyDamage = EditorGUILayout.FloatField("Enemy Damage", enemyDamage);

        EditorGUILayout.Space(12f);
        if (GUILayout.Button("Generate Clips & Build SideView Scene", GUILayout.Height(34f)))
        {
            BuildScene();
        }
    }

    private void BuildScene()
    {
        if (string.IsNullOrWhiteSpace(controllerAssetPath) || !controllerAssetPath.EndsWith(".controller"))
        {
            EditorUtility.DisplayDialog("Invalid Path", "Controller Path must end with .controller.", "OK");
            return;
        }

        EnsureFolder(Path.GetDirectoryName(controllerAssetPath));
        EnsureFolder(clipsFolder);

        GameObject playerObj = FindExistingPlayer(targetPlayer);
        if (playerObj == null)
        {
            playerObj = new GameObject("Player");
            Undo.RegisterCreatedObjectUndo(playerObj, "Create Player");
        }
        targetPlayer = playerObj;

        Animator animator = playerObj.GetComponent<Animator>();
        if (animator == null)
        {
            animator = Undo.AddComponent<Animator>(playerObj);
        }

        if (playerObj.GetComponent<PlayerAnimationController>() == null)
        {
            Undo.AddComponent<PlayerAnimationController>(playerObj);
        }

        EnsureVisualChild(playerObj);
        string swordPath = ResolveSwordRelativePath(playerObj.transform, swordChildName);

        if (idleClip == null) idleClip = CreateIdleClip(clipsFolder, swordPath);
        if (walkClip == null) walkClip = CreateWalkClip(clipsFolder, swordPath);
        if (attackClip == null) attackClip = CreateAttackClip(clipsFolder, swordPath);
        if (hitClip == null) hitClip = CreateHitClip(clipsFolder, swordPath);
        if (deathClip == null) deathClip = CreateDeathClip(clipsFolder, swordPath);
        if (guardClip == null) guardClip = CreateGuardClip(clipsFolder, swordPath);

        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerAssetPath);
        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(controllerAssetPath);
        }

        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
        AnimatorState idleState = EnsureState(stateMachine, "Idle", idleClip, new Vector3(260f, 0f, 0f));
        EnsureState(stateMachine, "walk", walkClip, new Vector3(260f, 60f, 0f));
        EnsureState(stateMachine, "Attack", attackClip, new Vector3(260f, 120f, 0f));
        EnsureState(stateMachine, "Hit", hitClip, new Vector3(260f, 180f, 0f));
        EnsureState(stateMachine, "Death", deathClip, new Vector3(260f, 240f, 0f));
        EnsureState(stateMachine, "Guard", guardClip, new Vector3(260f, 300f, 0f));
        stateMachine.defaultState = idleState;

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Undo.RecordObject(animator, "Configure Animator");
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;

        SideViewGame gameManager = Object.FindFirstObjectByType<SideViewGame>();
        GameObject managerObj;
        if (gameManager == null)
        {
            managerObj = new GameObject("SideViewGameManager");
            Undo.RegisterCreatedObjectUndo(managerObj, "Create SideViewGameManager");
            gameManager = Undo.AddComponent<SideViewGame>(managerObj);
        }
        else
        {
            managerObj = gameManager.gameObject;
        }

        SerializedObject serializedGame = new SerializedObject(gameManager);
        serializedGame.FindProperty("groundY").floatValue = groundY;
        serializedGame.FindProperty("minX").floatValue = minX;
        serializedGame.FindProperty("maxX").floatValue = maxX;
        serializedGame.FindProperty("enemyMaxHealth").floatValue = enemyMaxHealth;
        serializedGame.FindProperty("enemyDamage").floatValue = enemyDamage;
        serializedGame.ApplyModifiedProperties();

        Selection.activeGameObject = playerObj;
        EditorGUIUtility.PingObject(playerObj);
    }

    private static GameObject FindExistingPlayer(GameObject preferred)
    {
        if (preferred != null)
        {
            return preferred;
        }

        PlayerAnimationController byComponent = Object.FindFirstObjectByType<PlayerAnimationController>(FindObjectsInactive.Include);
        if (byComponent != null)
        {
            return byComponent.gameObject;
        }

        if (Selection.activeGameObject != null && Selection.activeGameObject.name == "Player")
        {
            return Selection.activeGameObject;
        }

        GameObject byName = GameObject.Find("Player");
        if (byName != null)
        {
            return byName;
        }

        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.parent == null && t.name == "Player")
            {
                return t.gameObject;
            }
        }

        return null;
    }

    private static string ResolveSwordRelativePath(Transform root, string preferredName)
    {
        if (!string.IsNullOrWhiteSpace(preferredName))
        {
            Transform exact = FindDescendantByName(root, preferredName.Trim());
            if (exact != null)
            {
                return AnimationUtility.CalculateTransformPath(exact, root);
            }
        }

        string[] fallbackNames = { "Sword", "sword", "Weapon", "weapon", "Blade", "blade", "칼" };
        foreach (string candidate in fallbackNames)
        {
            Transform found = FindDescendantByName(root, candidate);
            if (found != null)
            {
                return AnimationUtility.CalculateTransformPath(found, root);
            }
        }

        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            if (child != root && child.name != VisualChildName)
            {
                return AnimationUtility.CalculateTransformPath(child, root);
            }
        }

        return string.IsNullOrWhiteSpace(preferredName) ? "Sword" : preferredName.Trim();
    }

    private static Transform FindDescendantByName(Transform parent, string targetName)
    {
        foreach (Transform child in parent)
        {
            if (string.Equals(child.name, targetName, System.StringComparison.OrdinalIgnoreCase))
            {
                return child;
            }

            Transform nested = FindDescendantByName(child, targetName);
            if (nested != null)
            {
                return nested;
            }
        }

        return null;
    }

    private static void EnsureVisualChild(GameObject root)
    {
        Transform visual = root.transform.Find(VisualChildName);
        if (visual == null)
        {
            GameObject visualObj = new GameObject(VisualChildName);
            Undo.RegisterCreatedObjectUndo(visualObj, "Create Visual Child");
            visualObj.transform.SetParent(root.transform, false);
            visual = visualObj.transform;
        }

        SpriteRenderer rootRenderer = root.GetComponent<SpriteRenderer>();
        if (rootRenderer != null)
        {
            SpriteRenderer visualRenderer = visual.GetComponent<SpriteRenderer>();
            if (visualRenderer == null)
            {
                visualRenderer = Undo.AddComponent<SpriteRenderer>(visual.gameObject);
            }
            Undo.RecordObject(visualRenderer, "Move SpriteRenderer to Visual");
            if (rootRenderer.sprite != null && visualRenderer.sprite == null)
            {
                visualRenderer.sprite = rootRenderer.sprite;
            }
            visualRenderer.color = rootRenderer.color;
            Undo.DestroyObjectImmediate(rootRenderer);
        }
    }

    private static AnimationClip CreateIdleClip(string folder, string swordPath)
    {
        AnimationClip clip = new AnimationClip { name = "Idle" };
        SetLoop(clip, true);

        SetScaleCurves(
            clip,
            VisualChildName,
            new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.5f, 1.03f), new Keyframe(1f, 1f)),
            new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.5f, 0.96f), new Keyframe(1f, 1f)),
            ConstantCurve(1f, 1f)
        );
        SetEulerZCurve(clip, VisualChildName, ConstantCurve(0f, 1f));

        if (!string.IsNullOrEmpty(swordPath))
        {
            SetEulerZCurve(
                clip,
                swordPath,
                new AnimationCurve(
                    new Keyframe(0f, -15f),
                    new Keyframe(0.5f, -10f),
                    new Keyframe(1f, -15f)
                )
            );
        }

        return SaveClip(clip, folder, "Idle.anim");
    }

    private static AnimationClip CreateWalkClip(string folder, string swordPath)
    {
        AnimationClip clip = new AnimationClip { name = "walk" };
        SetLoop(clip, true);

        SetScaleCurves(
            clip,
            VisualChildName,
            new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(0.15f, 0.94f),
                new Keyframe(0.3f, 1.04f),
                new Keyframe(0.45f, 0.94f),
                new Keyframe(0.6f, 1f)
            ),
            new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(0.15f, 1.08f),
                new Keyframe(0.3f, 0.95f),
                new Keyframe(0.45f, 1.08f),
                new Keyframe(0.6f, 1f)
            ),
            ConstantCurve(1f, 0.6f)
        );
        SetEulerZCurve(
            clip,
            VisualChildName,
            new AnimationCurve(
                new Keyframe(0f, -8f),
                new Keyframe(0.3f, 8f),
                new Keyframe(0.6f, -8f)
            )
        );

        if (!string.IsNullOrEmpty(swordPath))
        {
            SetEulerZCurve(
                clip,
                swordPath,
                new AnimationCurve(
                    new Keyframe(0f, -24f),
                    new Keyframe(0.3f, 4f),
                    new Keyframe(0.6f, -24f)
                )
            );
        }

        return SaveClip(clip, folder, "walk.anim");
    }

    private static AnimationClip CreateAttackClip(string folder, string swordPath)
    {
        AnimationClip clip = new AnimationClip { name = "Attack" };
        SetLoop(clip, false);

        SetScaleCurves(
            clip,
            VisualChildName,
            new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(0.1f, 0.85f),
                new Keyframe(0.2f, 1.32f),
                new Keyframe(0.4f, 1f)
            ),
            new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(0.1f, 1.12f),
                new Keyframe(0.2f, 0.86f),
                new Keyframe(0.4f, 1f)
            ),
            ConstantCurve(1f, 0.4f)
        );
        SetEulerZCurve(
            clip,
            VisualChildName,
            new AnimationCurve(
                new Keyframe(0f, 0f),
                new Keyframe(0.1f, 16f),
                new Keyframe(0.2f, -24f),
                new Keyframe(0.4f, 0f)
            )
        );

        if (!string.IsNullOrEmpty(swordPath))
        {
            SetEulerZCurve(
                clip,
                swordPath,
                new AnimationCurve(
                    new Keyframe(0f, -15f),
                    new Keyframe(0.1f, 55f),
                    new Keyframe(0.2f, -95f),
                    new Keyframe(0.3f, -80f),
                    new Keyframe(0.4f, -15f)
                )
            );
        }

        return SaveClip(clip, folder, "Attack.anim");
    }

    private static AnimationClip CreateHitClip(string folder, string swordPath)
    {
        AnimationClip clip = new AnimationClip { name = "Hit" };
        SetLoop(clip, false);

        SetScaleCurves(
            clip,
            VisualChildName,
            new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(0.08f, 0.78f),
                new Keyframe(0.2f, 1.12f),
                new Keyframe(0.35f, 1f)
            ),
            new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(0.08f, 1.2f),
                new Keyframe(0.2f, 0.92f),
                new Keyframe(0.35f, 1f)
            ),
            ConstantCurve(1f, 0.35f)
        );
        SetEulerZCurve(
            clip,
            VisualChildName,
            new AnimationCurve(
                new Keyframe(0f, 0f),
                new Keyframe(0.08f, 22f),
                new Keyframe(0.2f, 10f),
                new Keyframe(0.35f, 0f)
            )
        );

        if (!string.IsNullOrEmpty(swordPath))
        {
            SetEulerZCurve(
                clip,
                swordPath,
                new AnimationCurve(
                    new Keyframe(0f, -15f),
                    new Keyframe(0.08f, 38f),
                    new Keyframe(0.35f, -15f)
                )
            );
        }

        return SaveClip(clip, folder, "Hit.anim");
    }

    private static AnimationClip CreateDeathClip(string folder, string swordPath)
    {
        AnimationClip clip = new AnimationClip { name = "Death" };
        SetLoop(clip, false);

        SetScaleCurves(
            clip,
            VisualChildName,
            new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.5f, 1.1f)),
            new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.5f, 0.72f)),
            ConstantCurve(1f, 0.5f)
        );
        SetEulerZCurve(
            clip,
            VisualChildName,
            new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.25f, 52f), new Keyframe(0.5f, 90f))
        );

        if (!string.IsNullOrEmpty(swordPath))
        {
            SetEulerZCurve(
                clip,
                swordPath,
                new AnimationCurve(new Keyframe(0f, -15f), new Keyframe(0.25f, 40f), new Keyframe(0.5f, 88f))
            );
        }

        return SaveClip(clip, folder, "Death.anim");
    }

    private static AnimationClip CreateGuardClip(string folder, string swordPath)
    {
        AnimationClip clip = new AnimationClip { name = "Guard" };
        SetLoop(clip, false);

        SetScaleCurves(
            clip,
            VisualChildName,
            new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(0.08f, 1.22f),
                new Keyframe(0.28f, 1.22f)
            ),
            new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(0.08f, 0.8f),
                new Keyframe(0.28f, 0.8f)
            ),
            ConstantCurve(1f, 0.28f)
        );
        SetEulerZCurve(
            clip,
            VisualChildName,
            new AnimationCurve(
                new Keyframe(0f, 0f),
                new Keyframe(0.08f, 8f),
                new Keyframe(0.28f, 8f)
            )
        );

        if (!string.IsNullOrEmpty(swordPath))
        {
            SetEulerZCurve(
                clip,
                swordPath,
                new AnimationCurve(
                    new Keyframe(0f, -15f),
                    new Keyframe(0.08f, 75f),
                    new Keyframe(0.28f, 75f)
                )
            );
        }

        return SaveClip(clip, folder, "Guard.anim");
    }

    private static void SetScaleCurves(
        AnimationClip clip,
        string relativePath,
        AnimationCurve x,
        AnimationCurve y,
        AnimationCurve z)
    {
        clip.SetCurve(relativePath, typeof(Transform), "m_LocalScale.x", x);
        clip.SetCurve(relativePath, typeof(Transform), "m_LocalScale.y", y);
        clip.SetCurve(relativePath, typeof(Transform), "m_LocalScale.z", z);
    }

    private static void SetEulerZCurve(AnimationClip clip, string relativePath, AnimationCurve z)
    {
        float duration = z.keys[z.length - 1].time;
        clip.SetCurve(relativePath, typeof(Transform), "localEulerAnglesRaw.x", ConstantCurve(0f, duration));
        clip.SetCurve(relativePath, typeof(Transform), "localEulerAnglesRaw.y", ConstantCurve(0f, duration));
        clip.SetCurve(relativePath, typeof(Transform), "localEulerAnglesRaw.z", z);
    }

    private static AnimationCurve ConstantCurve(float value, float duration)
    {
        return new AnimationCurve(new Keyframe(0f, value), new Keyframe(duration, value));
    }

    private static void SetLoop(AnimationClip clip, bool loop)
    {
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
    }

    private static AnimationClip SaveClip(AnimationClip clip, string folder, string fileName)
    {
        string assetPath = Path.Combine(folder, fileName).Replace("\\", "/");
        AnimationClip existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath);
        if (existing != null)
        {
            AssetDatabase.DeleteAsset(assetPath);
        }

        AssetDatabase.CreateAsset(clip, assetPath);
        return clip;
    }

    private static void EnsureFolder(string folderPath)
    {
        if (string.IsNullOrEmpty(folderPath) || Directory.Exists(folderPath))
        {
            return;
        }

        Directory.CreateDirectory(folderPath);
        AssetDatabase.Refresh();
    }

    private static AnimatorState EnsureState(AnimatorStateMachine stateMachine, string stateName, AnimationClip clip, Vector3 position)
    {
        foreach (ChildAnimatorState child in stateMachine.states)
        {
            if (child.state.name == stateName)
            {
                if (clip != null)
                {
                    child.state.motion = clip;
                }
                return child.state;
            }
        }

        AnimatorState state = stateMachine.AddState(stateName, position);
        state.motion = clip;
        return state;
    }
}
#endif
