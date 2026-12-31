#if UNITY_EDITOR
using System.IO;
using TMPro;
using TowerDefense;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TowerDefense.Editor
{
    public static class TowerDefenseSceneBuilderEditor
    {
        private const string SceneFolder = "Assets/Scenes/TowerDefense";

        [MenuItem("Tools/TowerDefense/Build All Bootstrap Scenes")]
        public static void BuildAllScenes()
        {
            Directory.CreateDirectory(SceneFolder);

            string bootstrapPath = $"{SceneFolder}/BootstrapScene.unity";
            string titlePath = $"{SceneFolder}/TitleScene.unity";
            string playPath = $"{SceneFolder}/PlayScene.unity";
            string resultPath = $"{SceneFolder}/ResultScene.unity";
            string upgradePath = $"{SceneFolder}/UpgradeScene.unity";

            TMP_FontAsset koreanFont = FindKoreanTmpFont();
            if (koreanFont == null)
            {
                Debug.LogWarning("[TowerDefense] 한글 TMP 폰트 에셋을 찾지 못했습니다. Window > TextMeshPro > Font Asset Creator에서 한글 폰트를 생성해 기본 폰트로 지정하세요.");
            }

            BuildBootstrapScene(bootstrapPath);
            BuildTitleScene(titlePath, koreanFont);
            BuildPlayScene(playPath, koreanFont);
            BuildResultScene(resultPath, koreanFont);
            BuildUpgradeScene(upgradePath, koreanFont);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(bootstrapPath, true),
                new EditorBuildSettingsScene(titlePath, true),
                new EditorBuildSettingsScene(playPath, true),
                new EditorBuildSettingsScene(resultPath, true),
                new EditorBuildSettingsScene(upgradePath, true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[TowerDefense] 한글 UI가 적용된 Bootstrap(0), Title(1), Play(2), Result(3), Upgrade(4) 씬을 생성했습니다.");
        }

        private static TMP_FontAsset FindKoreanTmpFont()
        {
            string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
            string[] preferredKeywords = { "Malgun", "Nanum", "NotoSansKR", "NotoSansCJK", "Pretendard", "Gothic", "KR", "Korean" };

            foreach (string keyword in preferredKeywords)
            {
                foreach (string guid in guids)
                {
                    string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                    if (assetPath.IndexOf(keyword, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
                        if (font != null)
                        {
                            return font;
                        }
                    }
                }
            }

            return TMP_Settings.defaultFontAsset;
        }

        private static Camera CreateMainCamera()
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera mainCam = camObj.AddComponent<Camera>();
            mainCam.orthographic = true;
            mainCam.orthographicSize = 5.5f;
            mainCam.backgroundColor = new Color(0.08f, 0.11f, 0.15f, 1.0f);
            camObj.transform.position = new Vector3(0f, 0f, -10f);
            return mainCam;
        }

        private static void CreateInputEventSystem()
        {
            GameObject eventSystemObj = new GameObject("EventSystem");
            eventSystemObj.AddComponent<EventSystem>();
            eventSystemObj.AddComponent<InputSystemUIInputModule>();
        }

        private static Canvas CreateCanvas()
        {
            GameObject canvasObj = new GameObject("Canvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasObj.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private static TMP_Text CreateTmpLabel(Transform parent, string name, string text, Vector2 anchoredPos, float fontSize, TMP_FontAsset fontAsset)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            TMP_Text tmp = go.AddComponent<TextMeshProUGUI>();
            if (fontAsset != null)
            {
                tmp.font = fontAsset;
            }
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            RectTransform rt = tmp.rectTransform;
            rt.sizeDelta = new Vector2(1300f, 90f);
            rt.anchoredPosition = anchoredPos;
            return tmp;
        }

        private static Button CreateTmpButton(Transform parent, string name, string label, Vector2 anchoredPos, Vector2 size, float fontSize, TMP_FontAsset fontAsset)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = new Color(0.16f, 0.36f, 0.62f, 1f);
            Button button = go.AddComponent<Button>();
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = size;
            rt.anchoredPosition = anchoredPos;

            TMP_Text tmp = CreateTmpLabel(go.transform, "Label", label, Vector2.zero, fontSize, fontAsset);
            tmp.rectTransform.sizeDelta = size;
            return button;
        }

        private static Button CreateTmpButton(Transform parent, string name, string label, Vector2 anchoredPos, TMP_FontAsset fontAsset)
        {
            return CreateTmpButton(parent, name, label, anchoredPos, new Vector2(360f, 76f), 28f, fontAsset);
        }

        private static void AssignPresenter(
            GameSceneId role,
            TowerDefensePlayController playController,
            TMP_Text primaryLabel,
            TMP_Text secondaryLabel,
            Button primaryButton,
            Button secondaryButton,
            Button tertiaryButton)
        {
            GameObject uiObj = new GameObject("SceneUIPresenter");
            SceneUIPresenter presenter = uiObj.AddComponent<SceneUIPresenter>();
            SerializedObject so = new SerializedObject(presenter);
            so.FindProperty("sceneRole").enumValueIndex = (int)role;
            so.FindProperty("playController").objectReferenceValue = playController;
            so.FindProperty("primaryLabel").objectReferenceValue = primaryLabel;
            so.FindProperty("secondaryLabel").objectReferenceValue = secondaryLabel;
            so.FindProperty("primaryButton").objectReferenceValue = primaryButton;
            so.FindProperty("secondaryButton").objectReferenceValue = secondaryButton;
            so.FindProperty("tertiaryButton").objectReferenceValue = tertiaryButton;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildBootstrapScene(string path)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateMainCamera();

            GameObject bootObj = new GameObject("GameBootstrap");
            bootObj.AddComponent<GameBootstrap>();

            EditorSceneManager.SaveScene(scene, path);
        }

        private static void BuildTitleScene(string path, TMP_FontAsset fontAsset)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateMainCamera();
            CreateInputEventSystem();
            Canvas canvas = CreateCanvas();

            TMP_Text primary = CreateTmpLabel(canvas.transform, "TitleText", "타워 디펜스", new Vector2(0f, 180f), 64f, fontAsset);
            TMP_Text secondary = CreateTmpLabel(canvas.transform, "MetaSummaryText", "보유 파편: 50", new Vector2(0f, 90f), 32f, fontAsset);
            Button startBtn = CreateTmpButton(canvas.transform, "StartPlayButton", "게임 시작", new Vector2(0f, -20f), fontAsset);
            Button upgradeBtn = CreateTmpButton(canvas.transform, "OpenUpgradeButton", "강화 공방", new Vector2(0f, -120f), fontAsset);

            AssignPresenter(GameSceneId.Title, null, primary, secondary, startBtn, upgradeBtn, null);
            EditorSceneManager.SaveScene(scene, path);
        }

        private static void BuildPlayScene(string path, TMP_FontAsset fontAsset)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera mainCam = CreateMainCamera();
            CreateInputEventSystem();
            Canvas canvas = CreateCanvas();

            GameObject inputObj = new GameObject("EmbeddedPlacementInput");
            EmbeddedPlacementInput input = inputObj.AddComponent<EmbeddedPlacementInput>();

            GameObject pathRoot = new GameObject("EnemyPath");
            Vector3[] coords =
            {
                new Vector3(-8f, 2f, 0f),
                new Vector3(-2f, 2f, 0f),
                new Vector3(-2f, -2f, 0f),
                new Vector3(4f, -2f, 0f),
                new Vector3(4f, 2f, 0f),
                new Vector3(8f, 2f, 0f)
            };
            Transform[] waypoints = new Transform[coords.Length];
            for (int i = 0; i < coords.Length; i++)
            {
                GameObject wp = new GameObject($"Waypoint_{i}");
                wp.transform.SetParent(pathRoot.transform);
                wp.transform.position = coords[i];
                waypoints[i] = wp.transform;
            }

            GameObject guideObj = new GameObject("BoardVisualGuide");
            BoardVisualGuide guide = guideObj.AddComponent<BoardVisualGuide>();
            SerializedObject guideSo = new SerializedObject(guide);
            SerializedProperty guideWpProp = guideSo.FindProperty("waypoints");
            guideWpProp.arraySize = waypoints.Length;
            for (int i = 0; i < waypoints.Length; i++)
            {
                guideWpProp.GetArrayElementAtIndex(i).objectReferenceValue = waypoints[i];
            }
            guideSo.ApplyModifiedPropertiesWithoutUndo();

            GameObject juiceObj = new GameObject("TowerDefenseJuice");
            TowerDefenseJuice juice = juiceObj.AddComponent<TowerDefenseJuice>();
            SerializedObject juiceSo = new SerializedObject(juice);
            juiceSo.FindProperty("targetCamera").objectReferenceValue = mainCam;
            juiceSo.ApplyModifiedPropertiesWithoutUndo();

            GameObject animFxObj = new GameObject("TowerDefenseAnimationEffects");
            TowerDefenseAnimationEffects animFx = animFxObj.AddComponent<TowerDefenseAnimationEffects>();

            GameObject abilityObj = new GameObject("TowerDefenseAbilities");
            TowerDefenseAbilities abilities = abilityObj.AddComponent<TowerDefenseAbilities>();

            GameObject gaugeObj = new GameObject("EnemyOverheadGauge");
            EnemyOverheadGauge gauge = gaugeObj.AddComponent<EnemyOverheadGauge>();

            Button frostBtn = CreateTmpButton(canvas.transform, "SelectFrostButton", "[1] 서리 파동", new Vector2(-330f, -475f), new Vector2(300f, 64f), 24f, fontAsset);
            Button chainBtn = CreateTmpButton(canvas.transform, "SelectChainButton", "[2] 연쇄 번개", new Vector2(0f, -475f), new Vector2(300f, 64f), 24f, fontAsset);
            Button shredBtn = CreateTmpButton(canvas.transform, "SelectShredButton", "[3] 방어 파쇄", new Vector2(330f, -475f), new Vector2(300f, 64f), 24f, fontAsset);
            TMP_Text selectorStatus = CreateTmpLabel(canvas.transform, "SelectorStatusText", "선택된 타워: [1] 서리 파동 (감속) (숫자 1 / 2 / 3)", new Vector2(0f, -415f), 22f, fontAsset);

            GameObject selectorObj = new GameObject("TowerAbilitySelector");
            TowerAbilitySelector selector = selectorObj.AddComponent<TowerAbilitySelector>();
            SerializedObject selSo = new SerializedObject(selector);
            selSo.FindProperty("frostButton").objectReferenceValue = frostBtn;
            selSo.FindProperty("chainButton").objectReferenceValue = chainBtn;
            selSo.FindProperty("shredButton").objectReferenceValue = shredBtn;
            selSo.FindProperty("statusLabel").objectReferenceValue = selectorStatus;
            selSo.ApplyModifiedPropertiesWithoutUndo();

            GameObject playObj = new GameObject("TowerDefensePlayController");
            TowerDefensePlayController playController = playObj.AddComponent<TowerDefensePlayController>();
            SerializedObject playSo = new SerializedObject(playController);
            playSo.FindProperty("targetCamera").objectReferenceValue = mainCam;
            playSo.FindProperty("placementInput").objectReferenceValue = input;
            playSo.FindProperty("boardVisualGuide").objectReferenceValue = guide;
            playSo.FindProperty("juice").objectReferenceValue = juice;
            playSo.FindProperty("animationEffects").objectReferenceValue = animFx;
            playSo.FindProperty("abilities").objectReferenceValue = abilities;
            playSo.FindProperty("abilitySelector").objectReferenceValue = selector;
            playSo.FindProperty("overheadGauge").objectReferenceValue = gauge;
            SerializedProperty wpProp = playSo.FindProperty("waypoints");
            wpProp.arraySize = waypoints.Length;
            for (int i = 0; i < waypoints.Length; i++)
            {
                wpProp.GetArrayElementAtIndex(i).objectReferenceValue = waypoints[i];
            }
            playSo.ApplyModifiedPropertiesWithoutUndo();

            TMP_Text hudTop = CreateTmpLabel(canvas.transform, "HudTopText", "웨이브 1/3 | 골드 120 | 생명력 10", new Vector2(0f, 470f), 32f, fontAsset);
            TMP_Text hudSub = CreateTmpLabel(canvas.transform, "HudHintText", "좌클릭: 타워 설치 (40골드) | 처치: 0", new Vector2(0f, 415f), 24f, fontAsset);
            Button endBtn = CreateTmpButton(canvas.transform, "FinishToResultButton", "결과 보기", new Vector2(720f, 450f), fontAsset);

            AssignPresenter(GameSceneId.Play, playController, hudTop, hudSub, endBtn, null, null);
            EditorSceneManager.SaveScene(scene, path);
        }

        private static void BuildResultScene(string path, TMP_FontAsset fontAsset)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateMainCamera();
            CreateInputEventSystem();
            Canvas canvas = CreateCanvas();

            TMP_Text primary = CreateTmpLabel(canvas.transform, "ResultHeaderText", "경기 결과", new Vector2(0f, 200f), 60f, fontAsset);
            TMP_Text secondary = CreateTmpLabel(canvas.transform, "ResultDetailText", "도달 웨이브 / 처치 / 획득 파편", new Vector2(0f, 110f), 30f, fontAsset);
            Button retryBtn = CreateTmpButton(canvas.transform, "RetryButton", "다시 플레이", new Vector2(0f, -10f), fontAsset);
            Button upgradeBtn = CreateTmpButton(canvas.transform, "GoUpgradeButton", "강화 공방", new Vector2(0f, -110f), fontAsset);
            Button titleBtn = CreateTmpButton(canvas.transform, "GoTitleButton", "타이틀로", new Vector2(0f, -210f), fontAsset);

            AssignPresenter(GameSceneId.Result, null, primary, secondary, retryBtn, upgradeBtn, titleBtn);
            EditorSceneManager.SaveScene(scene, path);
        }

        private static void BuildUpgradeScene(string path, TMP_FontAsset fontAsset)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateMainCamera();
            CreateInputEventSystem();
            Canvas canvas = CreateCanvas();

            TMP_Text primary = CreateTmpLabel(canvas.transform, "UpgradeHeaderText", "강화 공방", new Vector2(0f, 210f), 56f, fontAsset);
            TMP_Text secondary = CreateTmpLabel(canvas.transform, "UpgradeStatsText", "공격력 / 공격 주기", new Vector2(0f, 120f), 26f, fontAsset);
            Button dmgBtn = CreateTmpButton(canvas.transform, "UpgradeDamageButton", "공격력 강화", new Vector2(0f, 0f), fontAsset);
            Button rateBtn = CreateTmpButton(canvas.transform, "UpgradeFireRateButton", "공격 주기 강화", new Vector2(0f, -100f), fontAsset);
            Button backBtn = CreateTmpButton(canvas.transform, "BackToTitleButton", "타이틀로", new Vector2(0f, -200f), fontAsset);

            AssignPresenter(GameSceneId.Upgrade, null, primary, secondary, dmgBtn, rateBtn, backBtn);
            EditorSceneManager.SaveScene(scene, path);
        }
    }
}
#endif
