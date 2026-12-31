#if UNITY_EDITOR
using System.IO;
using MiningClicker;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MiningClicker.Editor
{
    public static class MiningMultiSceneBuilder
    {
        private const string ScenesFolder = "Assets/Scenes";
        private const string TitleScenePath = "Assets/Scenes/TitleScene.unity";
        private const string GameScenePath = "Assets/Scenes/GameScene.unity";
        private const string ResultScenePath = "Assets/Scenes/ResultScene.unity";
        private const string ShopScenePath = "Assets/Scenes/ShopScene.unity";

        [MenuItem("Tools/Mining Game/Build 4 Separate Scenes")]
        public static void BuildAllScenes()
        {
            Directory.CreateDirectory(ScenesFolder);

            BuildTitleScene();
            BuildGameScene();
            BuildResultScene();
            BuildShopScene();

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(TitleScenePath, true),
                new EditorBuildSettingsScene(GameScenePath, true),
                new EditorBuildSettingsScene(ResultScenePath, true),
                new EditorBuildSettingsScene(ShopScenePath, true),
            };

            EditorSceneManager.OpenScene(TitleScenePath, OpenSceneMode.Single);
            AssetDatabase.Refresh();
            Debug.Log("[MiningMultiSceneBuilder] 4개 씬 생성 및 Build Settings 등록 완료.");
        }

        private static void BuildTitleScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCameraAndLight();
            CreateInputEventSystem();

            GameSettings settings = CreatePersistentObject<GameSettings>("GameSettings");
            CreatePersistentObject<PlayerEconomy>("PlayerEconomy");

            TitleScenePresenter presenter = new GameObject("TitleScenePresenter").AddComponent<TitleScenePresenter>();
            GameObject canvasGo = CreateCanvas();

            GameObject titlePanel = CreatePanel("TitlePanel", canvasGo.transform, new Color(0.08f, 0.1f, 0.14f, 0.92f));
            CreateTMPText("TitleText", titlePanel.transform, "광석 채굴 클리커", 46, new Vector2(0f, 120f), new Vector2(600f, 80f));
            Button startBtn = CreateTMPButton("StartButton", titlePanel.transform, "Start", new Vector2(0f, 10f), new Vector2(260f, 64f));
            Button openSettingsBtn = CreateTMPButton("SettingsButton", titlePanel.transform, "설정", new Vector2(0f, -75f), new Vector2(260f, 60f));

            GameObject settingsPanel = CreatePanel("SettingsPanel", canvasGo.transform, new Color(0.12f, 0.15f, 0.22f, 0.96f));
            CreateTMPText("SettingsHeader", settingsPanel.transform, "설정", 36, new Vector2(0f, 150f), new Vector2(400f, 60f));
            Slider volumeSlider = CreateSlider("VolumeSlider", settingsPanel.transform, new Vector2(0f, 55f), new Vector2(320f, 30f));
            TMP_Text volumeValueText = CreateTMPText("VolumeValueText", settingsPanel.transform, "80%", 24, new Vector2(210f, 55f), new Vector2(100f, 40f));
            Toggle hitFlashToggle = CreateToggle("HitFlashToggle", settingsPanel.transform, "타격 번쩍임 효과", new Vector2(0f, -15f), new Vector2(300f, 40f));
            Button closeSettingsBtn = CreateTMPButton("CloseSettingsButton", settingsPanel.transform, "닫기", new Vector2(0f, -110f), new Vector2(200f, 54f));
            settingsPanel.SetActive(false);

            SerializedObject so = new SerializedObject(presenter);
            so.FindProperty("settings").objectReferenceValue = settings;
            so.FindProperty("startButton").objectReferenceValue = startBtn;
            so.FindProperty("openSettingsButton").objectReferenceValue = openSettingsBtn;
            so.FindProperty("settingsPanel").objectReferenceValue = settingsPanel;
            so.FindProperty("volumeSlider").objectReferenceValue = volumeSlider;
            so.FindProperty("volumeValueText").objectReferenceValue = volumeValueText;
            so.FindProperty("hitFlashToggle").objectReferenceValue = hitFlashToggle;
            so.FindProperty("closeSettingsButton").objectReferenceValue = closeSettingsBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, TitleScenePath);
        }

        private static void BuildGameScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera cam = CreateCameraAndLight();
            CreateInputEventSystem();

            GameSettings settings = CreatePersistentObject<GameSettings>("GameSettings");
            PlayerEconomy economy = CreatePersistentObject<PlayerEconomy>("PlayerEconomy");
            MiningInputReader inputReader = new GameObject("MiningInputReader").AddComponent<MiningInputReader>();
            OreSpawner oreSpawner = new GameObject("OreSpawner").AddComponent<OreSpawner>();
            GameSceneController controller = new GameObject("GameSceneController").AddComponent<GameSceneController>();

            GameObject indicatorGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            indicatorGo.name = "PickaxeRangeIndicator";
            indicatorGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            Object.DestroyImmediate(indicatorGo.GetComponent<Collider>());
            Renderer indRenderer = indicatorGo.GetComponent<Renderer>();
            Material indMat = new Material(Shader.Find("Standard"));
            indMat.color = new Color(1f, 0.85f, 0.25f, 0.35f);
            indRenderer.sharedMaterial = indMat;
            indicatorGo.SetActive(false);

            GameObject canvasGo = CreateCanvas();
            GameObject hudPanel = CreatePanel("HudPanel", canvasGo.transform, new Color(0f, 0f, 0f, 0f));
            TMP_Text timerText = CreateTMPText("TimerText", hudPanel.transform, "남은 시간: 20.0초", 28, new Vector2(0f, 315f), new Vector2(360f, 50f));
            TMP_Text roundText = CreateTMPText("RoundOreText", hudPanel.transform, "이번 획득: 0", 24, new Vector2(-420f, 315f), new Vector2(300f, 45f));
            TMP_Text totalText = CreateTMPText("TotalOreText", hudPanel.transform, "보유 자원: 0", 24, new Vector2(420f, 315f), new Vector2(300f, 45f));

            SerializedObject so = new SerializedObject(controller);
            so.FindProperty("targetCamera").objectReferenceValue = cam;
            so.FindProperty("inputReader").objectReferenceValue = inputReader;
            so.FindProperty("oreSpawner").objectReferenceValue = oreSpawner;
            so.FindProperty("economy").objectReferenceValue = economy;
            so.FindProperty("settings").objectReferenceValue = settings;
            so.FindProperty("rangeIndicator").objectReferenceValue = indicatorGo.transform;
            so.FindProperty("timerText").objectReferenceValue = timerText;
            so.FindProperty("roundOreText").objectReferenceValue = roundText;
            so.FindProperty("totalOreText").objectReferenceValue = totalText;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, GameScenePath);
        }

        private static void BuildResultScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCameraAndLight();
            CreateInputEventSystem();

            PlayerEconomy economy = CreatePersistentObject<PlayerEconomy>("PlayerEconomy");
            ResultScenePresenter presenter = new GameObject("ResultScenePresenter").AddComponent<ResultScenePresenter>();
            GameObject canvasGo = CreateCanvas();

            GameObject resultPanel = CreatePanel("ResultPanel", canvasGo.transform, new Color(0.08f, 0.1f, 0.14f, 0.94f));
            CreateTMPText("ResultHeader", resultPanel.transform, "채굴 결과", 42, new Vector2(0f, 150f), new Vector2(500f, 70f));
            TMP_Text earnedText = CreateTMPText("EarnedOreText", resultPanel.transform, "획득한 광석 자원: +0", 30, new Vector2(0f, 65f), new Vector2(520f, 55f));
            TMP_Text totalText = CreateTMPText("TotalOreText", resultPanel.transform, "총 보유 자원: 0", 26, new Vector2(0f, 10f), new Vector2(520f, 50f));
            Button shopBtn = CreateTMPButton("ToShopButton", resultPanel.transform, "상점 이동", new Vector2(0f, -75f), new Vector2(260f, 58f));
            Button retryBtn = CreateTMPButton("RetryButton", resultPanel.transform, "다시 채굴", new Vector2(0f, -148f), new Vector2(260f, 54f));
            Button titleBtn = CreateTMPButton("TitleButton", resultPanel.transform, "타이틀", new Vector2(0f, -215f), new Vector2(220f, 48f));

            SerializedObject so = new SerializedObject(presenter);
            so.FindProperty("economy").objectReferenceValue = economy;
            so.FindProperty("earnedOreText").objectReferenceValue = earnedText;
            so.FindProperty("totalOreText").objectReferenceValue = totalText;
            so.FindProperty("toShopButton").objectReferenceValue = shopBtn;
            so.FindProperty("retryButton").objectReferenceValue = retryBtn;
            so.FindProperty("titleButton").objectReferenceValue = titleBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ResultScenePath);
        }

        private static void BuildShopScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCameraAndLight();
            CreateInputEventSystem();

            PlayerEconomy economy = CreatePersistentObject<PlayerEconomy>("PlayerEconomy");
            ShopScenePresenter presenter = new GameObject("ShopScenePresenter").AddComponent<ShopScenePresenter>();
            GameObject canvasGo = CreateCanvas();

            GameObject shopPanel = CreatePanel("ShopPanel", canvasGo.transform, new Color(0.09f, 0.11f, 0.16f, 0.94f));
            CreateTMPText("ShopHeader", shopPanel.transform, "업그레이드 상점", 40, new Vector2(0f, 225f), new Vector2(520f, 65f));
            TMP_Text totalText = CreateTMPText("TotalOreText", shopPanel.transform, "보유 자원: 0", 26, new Vector2(0f, 165f), new Vector2(400f, 45f));

            TMP_Text durationInfo = CreateTMPText("DurationInfoText", shopPanel.transform, "광질 시간 +5초", 22, new Vector2(-120f, 80f), new Vector2(560f, 48f));
            Button buyDuration = CreateTMPButton("BuyDurationButton", shopPanel.transform, "강화", new Vector2(280f, 80f), new Vector2(150f, 48f));

            TMP_Text damageInfo = CreateTMPText("DamageInfoText", shopPanel.transform, "곡괭이 공격력 +6", 22, new Vector2(-120f, 5f), new Vector2(560f, 48f));
            Button buyDamage = CreateTMPButton("BuyDamageButton", shopPanel.transform, "강화", new Vector2(280f, 5f), new Vector2(150f, 48f));

            TMP_Text radiusInfo = CreateTMPText("RadiusInfoText", shopPanel.transform, "곡괭이 범위 +0.45", 22, new Vector2(-120f, -70f), new Vector2(560f, 48f));
            Button buyRadius = CreateTMPButton("BuyRadiusButton", shopPanel.transform, "강화", new Vector2(280f, -70f), new Vector2(150f, 48f));

            Button startRound = CreateTMPButton("StartRoundButton", shopPanel.transform, "다음 채굴 시작", new Vector2(-115f, -175f), new Vector2(230f, 56f));
            Button titleBtn = CreateTMPButton("TitleButton", shopPanel.transform, "타이틀", new Vector2(135f, -175f), new Vector2(180f, 56f));

            SerializedObject so = new SerializedObject(presenter);
            so.FindProperty("economy").objectReferenceValue = economy;
            so.FindProperty("totalOreText").objectReferenceValue = totalText;
            so.FindProperty("durationInfoText").objectReferenceValue = durationInfo;
            so.FindProperty("damageInfoText").objectReferenceValue = damageInfo;
            so.FindProperty("radiusInfoText").objectReferenceValue = radiusInfo;
            so.FindProperty("buyDurationButton").objectReferenceValue = buyDuration;
            so.FindProperty("buyDamageButton").objectReferenceValue = buyDamage;
            so.FindProperty("buyRadiusButton").objectReferenceValue = buyRadius;
            so.FindProperty("startRoundButton").objectReferenceValue = startRound;
            so.FindProperty("titleButton").objectReferenceValue = titleBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ShopScenePath);
        }

        private static T CreatePersistentObject<T>(string name) where T : MonoBehaviour
        {
            GameObject go = new GameObject(name);
            return go.AddComponent<T>();
        }

        private static Camera CreateCameraAndLight()
        {
            GameObject cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            Camera cam = cameraGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.backgroundColor = new Color(0.11f, 0.13f, 0.18f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);
            cameraGo.AddComponent<AudioListener>();

            GameObject lightGo = new GameObject("Directional Light");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            lightGo.transform.rotation = Quaternion.Euler(38f, -28f, 0f);
            return cam;
        }

        private static void CreateInputEventSystem()
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        private static GameObject CreateCanvas()
        {
            GameObject canvasGo = new GameObject("Canvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            canvasGo.AddComponent<GraphicRaycaster>();
            return canvasGo;
        }

        private static GameObject CreatePanel(string name, Transform parent, Color bgColor)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Image img = go.AddComponent<Image>();
            img.color = bgColor;
            img.raycastTarget = bgColor.a > 0.01f;
            return go;
        }

        private static TMP_Text CreateTMPText(string name, Transform parent, string text, float fontSize, Vector2 anchoredPos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            return tmp;
        }

        private static Button CreateTMPButton(string name, Transform parent, string label, Vector2 anchoredPos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.color = new Color(0.22f, 0.45f, 0.78f, 1f);
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            TMP_Text tmp = CreateTMPText("Label", go.transform, label, 24, Vector2.zero, size);
            tmp.raycastTarget = false;
            return btn;
        }

        private static Slider CreateSlider(string name, Transform parent, Vector2 anchoredPos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Image bg = go.AddComponent<Image>();
            bg.color = new Color(0.25f, 0.28f, 0.35f, 1f);

            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(go.transform, false);
            RectTransform fillAreaRt = fillArea.AddComponent<RectTransform>();
            fillAreaRt.anchorMin = Vector2.zero;
            fillAreaRt.anchorMax = Vector2.one;
            fillAreaRt.offsetMin = Vector2.zero;
            fillAreaRt.offsetMax = Vector2.zero;

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            RectTransform fillRt = fill.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            Image fillImg = fill.AddComponent<Image>();
            fillImg.color = new Color(0.32f, 0.72f, 0.95f, 1f);

            Slider slider = go.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.8f;
            slider.fillRect = fillRt;
            return slider;
        }

        private static Toggle CreateToggle(string name, Transform parent, string label, Vector2 anchoredPos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            GameObject box = new GameObject("Background");
            box.transform.SetParent(go.transform, false);
            RectTransform boxRt = box.AddComponent<RectTransform>();
            boxRt.anchoredPosition = new Vector2(-115f, 0f);
            boxRt.sizeDelta = new Vector2(28f, 28f);
            Image boxImg = box.AddComponent<Image>();
            boxImg.color = new Color(0.25f, 0.28f, 0.35f, 1f);

            GameObject check = new GameObject("Checkmark");
            check.transform.SetParent(box.transform, false);
            RectTransform checkRt = check.AddComponent<RectTransform>();
            checkRt.anchorMin = new Vector2(0.18f, 0.18f);
            checkRt.anchorMax = new Vector2(0.82f, 0.82f);
            checkRt.offsetMin = Vector2.zero;
            checkRt.offsetMax = Vector2.zero;
            Image checkImg = check.AddComponent<Image>();
            checkImg.color = new Color(0.35f, 0.88f, 0.55f, 1f);

            CreateTMPText("Label", go.transform, label, 22, new Vector2(22f, 0f), new Vector2(230f, 38f));

            Toggle toggle = go.AddComponent<Toggle>();
            toggle.targetGraphic = boxImg;
            toggle.graphic = checkImg;
            toggle.isOn = true;
            return toggle;
        }
    }
}
#endif
