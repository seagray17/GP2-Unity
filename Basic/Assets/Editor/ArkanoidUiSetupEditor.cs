#if UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class ArkanoidUiSetupEditor
{
    private const string RootCanvasName = "Canvas";

    [MenuItem("Tools/Arkanoid UI/Build UI Mockup")]
    public static void BuildUiMockup()
    {
        EnsureEventSystem();

        GameObject existing = GameObject.Find(RootCanvasName);
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing);
        }

        GameObject canvasGo = new GameObject(
            RootCanvasName,
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster)
        );
        Undo.RegisterCreatedObjectUndo(canvasGo, "Create Arkanoid UI Canvas");

        Canvas canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(896f, 1024f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 1f;

        RectTransform safeFrame = CreateRect("SafeFrame", canvasGo.transform);
        SetAnchorAndPivot(safeFrame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        safeFrame.anchoredPosition = Vector2.zero;
        safeFrame.sizeDelta = new Vector2(896f, 1024f);

        AspectRatioFitter fitter = safeFrame.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fitter.aspectRatio = 224f / 256f;

        BuildTopBar(safeFrame);
        RectTransform playField = BuildPlayField(safeFrame);
        BuildBrickGrid(playField);
        BuildActors(playField);
        BuildLivesBar(playField);

        Selection.activeGameObject = canvasGo;
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("[Arkanoid UI] 896x1024 UI mockup created successfully.");
    }

    private static void BuildTopBar(RectTransform safeFrame)
    {
        RectTransform topBar = CreateRect("TopBar", safeFrame);
        SetAnchorAndPivot(topBar, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f));
        topBar.anchoredPosition = Vector2.zero;
        topBar.sizeDelta = new Vector2(0f, 96f);

        CreateTmpText(
            "Label1UP",
            topBar,
            "1UP",
            32f,
            HexColor("#E62020"),
            TextAlignmentOptions.Center,
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(64f, -12f),
            new Vector2(160f, 36f)
        );

        CreateTmpText(
            "ScoreText",
            topBar,
            "1610",
            32f,
            Color.white,
            TextAlignmentOptions.Right,
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(64f, -48f),
            new Vector2(160f, 36f)
        );

        CreateTmpText(
            "LabelHighScore",
            topBar,
            "HIGH SCORE",
            32f,
            HexColor("#E62020"),
            TextAlignmentOptions.Center,
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, -12f),
            new Vector2(320f, 36f)
        );

        CreateTmpText(
            "HighScoreText",
            topBar,
            "50000",
            32f,
            Color.white,
            TextAlignmentOptions.Center,
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, -48f),
            new Vector2(240f, 36f)
        );
    }

    private static RectTransform BuildPlayField(RectTransform safeFrame)
    {
        RectTransform playField = CreateImageRect("PlayField", safeFrame, HexColor("#00108C"));
        SetAnchorAndPivot(playField, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        playField.anchoredPosition = new Vector2(0f, -48f);
        playField.sizeDelta = new Vector2(832f, 896f);
        playField.gameObject.AddComponent<RectMask2D>();

        RectTransform borderFrame = CreateRect("BorderFrame", playField);
        SetAnchorAndPivot(borderFrame, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f));
        borderFrame.offsetMin = Vector2.zero;
        borderFrame.offsetMax = Vector2.zero;

        Color pipeColor = HexColor("#B8C4D0");
        RectTransform topPipe = CreateImageRect("TopPipe", borderFrame, pipeColor);
        SetAnchorAndPivot(topPipe, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f));
        topPipe.anchoredPosition = new Vector2(0f, 32f);
        topPipe.sizeDelta = new Vector2(64f, 32f);

        RectTransform leftPipe = CreateImageRect("LeftPipe", borderFrame, pipeColor);
        SetAnchorAndPivot(leftPipe, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 0.5f));
        leftPipe.anchoredPosition = Vector2.zero;
        leftPipe.sizeDelta = new Vector2(32f, 0f);

        RectTransform rightPipe = CreateImageRect("RightPipe", borderFrame, pipeColor);
        SetAnchorAndPivot(rightPipe, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f));
        rightPipe.anchoredPosition = Vector2.zero;
        rightPipe.sizeDelta = new Vector2(32f, 0f);

        return playField;
    }

    private static void BuildBrickGrid(RectTransform playField)
    {
        RectTransform brickGrid = CreateRect("BrickGrid", playField);
        SetAnchorAndPivot(brickGrid, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
        brickGrid.anchoredPosition = new Vector2(0f, -128f);
        brickGrid.sizeDelta = new Vector2(832f, 192f);

        GridLayoutGroup grid = brickGrid.gameObject.AddComponent<GridLayoutGroup>();
        grid.padding = new RectOffset(0, 0, 0, 0);
        grid.cellSize = new Vector2(64f, 32f);
        grid.spacing = Vector2.zero;
        grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
        grid.startAxis = GridLayoutGroup.Axis.Horizontal;
        grid.childAlignment = TextAnchor.UpperLeft;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 13;

        Color[] rowColors =
        {
            HexColor("#B8B8B8"),
            HexColor("#F01818"),
            HexColor("#F8E000"),
            HexColor("#1878F8"),
            HexColor("#F838F8"),
            HexColor("#20E820")
        };

        HashSet<int> brokenIndices = new HashSet<int>
        {
            3 * 13 + 3,
            4 * 13 + 3,
            5 * 13 + 3,
            5 * 13 + 8,
            5 * 13 + 9
        };

        const int rows = 6;
        const int cols = 13;
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                int index = r * cols + c;
                string name = $"Brick_{index:D2}";
                RectTransform brick = CreateImageRect(name, brickGrid, rowColors[r]);

                Outline outline = brick.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(0f, 0f, 0f, 0.75f);
                outline.effectDistance = new Vector2(2f, -2f);

                if (brokenIndices.Contains(index))
                {
                    brick.gameObject.SetActive(false);
                }
            }
        }
    }

    private static void BuildActors(RectTransform playField)
    {
        RectTransform capsuleLayer = CreateRect("CapsuleLayer", playField);
        SetAnchorAndPivot(capsuleLayer, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f));
        capsuleLayer.offsetMin = Vector2.zero;
        capsuleLayer.offsetMax = Vector2.zero;

        RectTransform capsuleE = CreateImageRect("Capsule_E", capsuleLayer, HexColor("#1040F0"));
        SetAnchorAndPivot(capsuleE, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        capsuleE.anchoredPosition = new Vector2(-180f, -110f);
        capsuleE.sizeDelta = new Vector2(64f, 32f);

        CreateTmpText(
            "CapsuleLabel",
            capsuleE,
            "E",
            22f,
            HexColor("#FFE840"),
            TextAlignmentOptions.Center,
            Vector2.zero,
            Vector2.one,
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            Vector2.zero
        );

        RectTransform ball = CreateImageRect("Ball", playField, Color.white);
        SetAnchorAndPivot(ball, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        ball.anchoredPosition = new Vector2(-160f, -210f);
        ball.sizeDelta = new Vector2(20f, 20f);

        RectTransform paddle = CreateImageRect("Paddle", playField, HexColor("#D8DCE0"));
        SetAnchorAndPivot(paddle, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        paddle.anchoredPosition = new Vector2(-32f, -372f);
        paddle.sizeDelta = new Vector2(128f, 32f);
    }

    private static void BuildLivesBar(RectTransform playField)
    {
        RectTransform livesBar = CreateRect("LivesBar", playField);
        SetAnchorAndPivot(livesBar, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f));
        livesBar.anchoredPosition = new Vector2(16f, 16f);
        livesBar.sizeDelta = new Vector2(200f, 24f);

        HorizontalLayoutGroup layout = livesBar.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 8f;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        for (int i = 1; i <= 2; i++)
        {
            RectTransform icon = CreateImageRect($"LifeIcon_{i}", livesBar, HexColor("#E05020"));
            icon.sizeDelta = new Vector2(64f, 16f);
        }
    }

    private static void EnsureEventSystem()
    {
        if (Object.FindObjectOfType<EventSystem>() != null)
            return;

        GameObject esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        Undo.RegisterCreatedObjectUndo(esGo, "Create EventSystem");
    }

    private static RectTransform CreateRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.localScale = Vector3.one;
        return rt;
    }

    private static RectTransform CreateImageRect(string name, Transform parent, Color color)
    {
        RectTransform rt = CreateRect(name, parent);
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return rt;
    }

    private static TextMeshProUGUI CreateTmpText(
        string name,
        Transform parent,
        string content,
        float fontSize,
        Color color,
        TextAlignmentOptions alignment,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 anchoredPosition,
        Vector2 sizeDelta)
    {
        RectTransform rt = CreateRect(name, parent);
        SetAnchorAndPivot(rt, anchorMin, anchorMax, pivot);
        rt.anchoredPosition = anchoredPosition;
        rt.sizeDelta = sizeDelta;

        TextMeshProUGUI tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static void SetAnchorAndPivot(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
    }

    private static Color HexColor(string hex)
    {
        return ColorUtility.TryParseHtmlString(hex, out Color color) ? color : Color.white;
    }
}
#endif
