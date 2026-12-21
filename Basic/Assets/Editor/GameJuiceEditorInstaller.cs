#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

public class GameJuiceEditorInstaller : EditorWindow
{
    private bool addPlayerSquashAndTrail = true;
    private bool addProceduralAudioAndParticles = true;
    private bool hookTrapsAndGoal = true;

    [MenuItem("Tools/2D Platformer/Apply Game Juice to Scene")]
    public static void ShowWindow()
    {
        GetWindow<GameJuiceEditorInstaller>("게임 주스(타격감/연출) 자동 적용기");
    }

    private void OnGUI()
    {
        GUILayout.Label("Unity 6 2D 게임 주스(Game Juice) 일괄 설치기", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        addProceduralAudioAndParticles = EditorGUILayout.Toggle("1. 8비트 효과음 + 파티클 + 화면 흔들림", addProceduralAudioAndTrailCheck(addProceduralAudioAndParticles));
        addPlayerSquashAndTrail = EditorGUILayout.Toggle("2. 플레이어 신축 탄성 + 기울기 + 잔상", addPlayerSquashAndTrail);
        hookTrapsAndGoal = EditorGUILayout.Toggle("3. 함정 충돌 파편 + 깃발 폭죽 연출 연결", hookTrapsAndGoal);

        EditorGUILayout.Space();
        EditorGUILayout.HelpBox(
            "이 버튼을 누르면 기존 코드를 수정하지 않고도 현재 씬의 Player, 함정(FallingPot, FakeGround), GoalFlag에 타격감·파티클·사운드 연출이 자동으로 부착됩니다.",
            MessageType.Info
        );

        EditorGUILayout.Space();
        if (GUILayout.Button("현재 씬에 게임 주스 자동 적용하기", GUILayout.Height(42)))
        {
            InstallGameJuice();
        }
    }

    private bool addProceduralAudioAndTrailCheck(bool val) => val;

    private void InstallGameJuice()
    {
        int appliedCount = 0;

        // 1. GameJuiceManager 생성 또는 갱신
        if (addProceduralAudioAndParticles)
        {
            GameJuiceManager existingManager = Object.FindFirstObjectByType<GameJuiceManager>();
            if (existingManager == null)
            {
                GameObject juiceObj = new GameObject("GameJuiceManager");
                Undo.RegisterCreatedObjectUndo(juiceObj, "Create GameJuiceManager");
                juiceObj.AddComponent<GameJuiceManager>();
                appliedCount++;
            }
        }

        // 2. Player에 PlayerJuice 부착 (스쿼시/스트레치 + 기울기 + 잔상 트레일)
        if (addPlayerSquashAndTrail)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                if (playerObj.GetComponent<PlayerJuice>() == null)
                {
                    Undo.AddComponent<PlayerJuice>(playerObj);
                    appliedCount++;
                }
            }
            else
            {
                Debug.LogWarning("[GameJuice] 씬에서 'Player' 태그가 붙은 오브젝트를 찾지 못했습니다.");
            }
        }

        // 3. 씬의 모든 함정 및 깃발에 TrapJuiceHook 자동 부착
        if (hookTrapsAndGoal)
        {
            FallingTrap[] fallingTraps = Object.FindObjectsByType<FallingTrap>(FindObjectsSortMode.None);
            foreach (var trap in fallingTraps)
            {
                TrapJuiceHook hook = GetOrAddHook(trap.gameObject);
                hook.hookType = TrapJuiceHook.HookType.FallingPot;
                appliedCount++;
            }

            TrapTriggerZone[] triggerZones = Object.FindObjectsByType<TrapTriggerZone>(FindObjectsSortMode.None);
            foreach (var tz in triggerZones)
            {
                TrapJuiceHook hook = GetOrAddHook(tz.gameObject);
                hook.hookType = TrapJuiceHook.HookType.TriggerZone;
                appliedCount++;
            }

            FakeGroundTrap[] fakeGrounds = Object.FindObjectsByType<FakeGroundTrap>(FindObjectsSortMode.None);
            foreach (var fg in fakeGrounds)
            {
                TrapJuiceHook hook = GetOrAddHook(fg.gameObject);
                hook.hookType = TrapJuiceHook.HookType.FakeGround;
                appliedCount++;
            }

            GoalFlag[] goalFlags = Object.FindObjectsByType<GoalFlag>(FindObjectsSortMode.None);
            foreach (var gf in goalFlags)
            {
                TrapJuiceHook hook = GetOrAddHook(gf.gameObject);
                hook.hookType = TrapJuiceHook.HookType.GoalFlag;
                appliedCount++;
            }
        }

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene()
        );

        Debug.Log($"[게임 주스 적용 완료] 총 {appliedCount}개 요소에 사운드·파티클·타격감 연출이 연결되었습니다!");
    }

    private TrapJuiceHook GetOrAddHook(GameObject target)
    {
        TrapJuiceHook hook = target.GetComponent<TrapJuiceHook>();
        if (hook == null)
        {
            hook = Undo.AddComponent<TrapJuiceHook>(target);
        }
        return hook;
    }
}
#endif
