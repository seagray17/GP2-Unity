using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class ArkanoidUiGameManager : MonoBehaviour
{
    [Header("Field Bounds (PlayField Local Space)")]
    [SerializeField] private float minX = -416f;
    [SerializeField] private float maxX = 416f;
    [SerializeField] private float minY = -448f;
    [SerializeField] private float maxY = 448f;

    [Header("UI References (Auto-bound if empty)")]
    [SerializeField] private RectTransform playField;
    [SerializeField] private RectTransform brickGrid;
    [SerializeField] private RectTransform ball;
    [SerializeField] private RectTransform paddle;
    [SerializeField] private RectTransform capsuleE;
    [SerializeField] private RectTransform livesBar;
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private TextMeshProUGUI highScoreText;

    [Header("Gameplay Settings")]
    [SerializeField] private float paddleSpeed = 560f;
    [SerializeField] private float ballSpeed = 460f;
    [SerializeField] private float capsuleFallSpeed = 160f;
    [SerializeField] private float normalPaddleWidth = 128f;
    [SerializeField] private float expandedPaddleWidth = 192f;
    [SerializeField] private int initialScore = 1610;
    [SerializeField] private int initialHighScore = 50000;

    private struct BrickData
    {
        public GameObject gameObject;
        public Image image;
        public Rect rect;
        public int hp;
        public int scoreValue;
        public bool alive;
    }

    private readonly List<BrickData> bricks = new List<BrickData>();
    private readonly List<GameObject> lifeIcons = new List<GameObject>();

    private Vector2 ballVelocity;
    private int score;
    private int highScore;
    private int lives;
    private bool isGameOver;
    private bool isStageCleared;

    private void Awake()
    {
        AutoBindReferences();
    }

    private void Start()
    {
        score = initialScore;
        highScore = initialHighScore;
        UpdateScoreUi();

        CacheBricksAndDisableGrid();
        CacheLifeIcons();
        lives = lifeIcons.Count;

        ResetBallVelocity(new Vector2(0.55f, 0.835f));
    }

    private void Update()
    {
        if (isGameOver || isStageCleared)
        {
            if (WasRestartPressedThisFrame())
            {
                RestartGame();
            }
            return;
        }

        float dt = Time.deltaTime;
        UpdatePaddle(dt);
        UpdateBall(dt);
        UpdateCapsule(dt);
    }

    private static float ReadHorizontalInput()
    {
        float input = 0f;
#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) input -= 1f;
            if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) input += 1f;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        input = Input.GetAxisRaw("Horizontal");
#endif
        return input;
    }

    private static bool WasRestartPressedThisFrame()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        return kb != null && kb.rKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.R);
#else
        return false;
#endif
    }

    private void AutoBindReferences()
    {
        if (playField == null)
        {
            GameObject pf = GameObject.Find("PlayField");
            if (pf != null) playField = pf.GetComponent<RectTransform>();
        }

        if (playField != null)
        {
            if (brickGrid == null) brickGrid = FindChildRect(playField, "BrickGrid");
            if (ball == null) ball = FindChildRect(playField, "Ball");
            if (paddle == null) paddle = FindChildRect(playField, "Paddle");
            if (capsuleE == null) capsuleE = FindChildRect(playField, "CapsuleLayer/Capsule_E");
            if (livesBar == null) livesBar = FindChildRect(playField, "LivesBar");
        }

        if (scoreText == null)
        {
            GameObject st = GameObject.Find("ScoreText");
            if (st != null) scoreText = st.GetComponent<TextMeshProUGUI>();
        }

        if (highScoreText == null)
        {
            GameObject hst = GameObject.Find("HighScoreText");
            if (hst != null) highScoreText = hst.GetComponent<TextMeshProUGUI>();
        }
    }

    private static RectTransform FindChildRect(Transform root, string path)
    {
        Transform t = root.Find(path);
        return t != null ? t.GetComponent<RectTransform>() : null;
    }

    private void CacheBricksAndDisableGrid()
    {
        bricks.Clear();
        if (brickGrid == null || playField == null)
            return;

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(brickGrid);

        GridLayoutGroup grid = brickGrid.GetComponent<GridLayoutGroup>();
        if (grid != null)
        {
            grid.enabled = false;
        }

        int[] rowScores = { 100, 90, 120, 100, 110, 80 };
        const int cols = 13;

        for (int i = 0; i < brickGrid.childCount; i++)
        {
            RectTransform child = brickGrid.GetChild(i) as RectTransform;
            if (child == null)
                continue;

            int row = i / cols;
            int clampedRow = Mathf.Clamp(row, 0, rowScores.Length - 1);
            int hp = row == 0 ? 2 : 1;

            Rect localRect = GetRectInPlayField(child);
            bricks.Add(new BrickData
            {
                gameObject = child.gameObject,
                image = child.GetComponent<Image>(),
                rect = localRect,
                hp = hp,
                scoreValue = rowScores[clampedRow],
                alive = child.gameObject.activeSelf
            });
        }
    }

    private void CacheLifeIcons()
    {
        lifeIcons.Clear();
        if (livesBar == null)
            return;

        for (int i = 0; i < livesBar.childCount; i++)
        {
            GameObject icon = livesBar.GetChild(i).gameObject;
            if (icon.activeSelf)
            {
                lifeIcons.Add(icon);
            }
        }
    }

    private void UpdatePaddle(float dt)
    {
        if (paddle == null)
            return;

        float input = ReadHorizontalInput();
        Vector2 pos = paddle.anchoredPosition;
        pos.x += input * paddleSpeed * dt;

        float halfWidth = paddle.sizeDelta.x * 0.5f;
        pos.x = Mathf.Clamp(pos.x, minX + halfWidth, maxX - halfWidth);
        paddle.anchoredPosition = pos;
    }

    private void UpdateBall(float dt)
    {
        if (ball == null)
            return;

        Vector2 pos = ball.anchoredPosition + ballVelocity * dt;
        float halfW = ball.sizeDelta.x * 0.5f;
        float halfH = ball.sizeDelta.y * 0.5f;

        if (pos.x - halfW < minX)
        {
            pos.x = minX + halfW;
            ballVelocity.x = Mathf.Abs(ballVelocity.x);
        }
        else if (pos.x + halfW > maxX)
        {
            pos.x = maxX - halfW;
            ballVelocity.x = -Mathf.Abs(ballVelocity.x);
        }

        if (pos.y + halfH > maxY)
        {
            pos.y = maxY - halfH;
            ballVelocity.y = -Mathf.Abs(ballVelocity.y);
        }

        ball.anchoredPosition = pos;

        if (pos.y - halfH < minY)
        {
            HandleBallLost();
            return;
        }

        Rect ballRect = GetLocalRect(ball);

        if (paddle != null && ballVelocity.y < 0f)
        {
            Rect paddleRect = GetLocalRect(paddle);
            if (ballRect.Overlaps(paddleRect))
            {
                float paddleHalfW = Mathf.Max(1f, paddle.sizeDelta.x * 0.5f);
                float hitRatio = Mathf.Clamp((ball.anchoredPosition.x - paddle.anchoredPosition.x) / paddleHalfW, -0.9f, 0.9f);
                Vector2 dir = new Vector2(hitRatio, 1f).normalized;
                ballVelocity = dir * ballSpeed;

                Vector2 corrected = ball.anchoredPosition;
                corrected.y = paddleRect.yMax + halfH + 0.5f;
                ball.anchoredPosition = corrected;
                ballRect = GetLocalRect(ball);
            }
        }

        int aliveCount = 0;
        bool bouncedThisFrame = false;

        for (int i = 0; i < bricks.Count; i++)
        {
            BrickData b = bricks[i];
            if (!b.alive)
                continue;

            aliveCount++;

            if (!bouncedThisFrame && ballRect.Overlaps(b.rect))
            {
                bouncedThisFrame = true;
                ResolveAxisBounce(ballRect, b.rect, ref ballVelocity);

                b.hp -= 1;
                if (b.hp <= 0)
                {
                    b.alive = false;
                    b.gameObject.SetActive(false);
                    aliveCount--;
                    AddScore(b.scoreValue);
                }
                else if (b.image != null)
                {
                    b.image.color = new Color(0.85f, 0.85f, 0.9f, 1f);
                }

                bricks[i] = b;
            }
        }

        if (aliveCount <= 0)
        {
            isStageCleared = true;
        }
    }

    private void UpdateCapsule(float dt)
    {
        if (capsuleE == null || !capsuleE.gameObject.activeSelf)
            return;

        Vector2 pos = capsuleE.anchoredPosition;
        pos.y -= capsuleFallSpeed * dt;
        capsuleE.anchoredPosition = pos;

        if (paddle != null)
        {
            Rect capRect = GetRectInPlayField(capsuleE);
            Rect paddleRect = GetLocalRect(paddle);
            if (capRect.Overlaps(paddleRect))
            {
                Vector2 size = paddle.sizeDelta;
                size.x = expandedPaddleWidth;
                paddle.sizeDelta = size;

                float halfWidth = paddle.sizeDelta.x * 0.5f;
                Vector2 pPos = paddle.anchoredPosition;
                pPos.x = Mathf.Clamp(pPos.x, minX + halfWidth, maxX - halfWidth);
                paddle.anchoredPosition = pPos;

                capsuleE.gameObject.SetActive(false);
                AddScore(1000);
                return;
            }
        }

        if (pos.y < minY - 32f)
        {
            capsuleE.gameObject.SetActive(false);
        }
    }

    private void HandleBallLost()
    {
        if (lives > 0)
        {
            lives--;
            if (lives < lifeIcons.Count && lifeIcons[lives] != null)
            {
                lifeIcons[lives].SetActive(false);
            }

            if (paddle != null)
            {
                Vector2 size = paddle.sizeDelta;
                size.x = normalPaddleWidth;
                paddle.sizeDelta = size;
                paddle.anchoredPosition = new Vector2(-32f, -372f);
            }

            if (ball != null)
            {
                ball.anchoredPosition = new Vector2(-32f, -330f);
            }

            ResetBallVelocity(new Vector2(0.55f, 0.835f));
        }
        else
        {
            isGameOver = true;
        }
    }

    private void RestartGame()
    {
        isGameOver = false;
        isStageCleared = false;
        score = 0;
        UpdateScoreUi();

        for (int i = 0; i < lifeIcons.Count; i++)
        {
            if (lifeIcons[i] != null)
            {
                lifeIcons[i].SetActive(true);
            }
        }
        lives = lifeIcons.Count;

        for (int i = 0; i < bricks.Count; i++)
        {
            BrickData b = bricks[i];
            int row = i / 13;
            b.hp = row == 0 ? 2 : 1;
            b.alive = true;
            b.gameObject.SetActive(true);
            if (b.image != null && row == 0)
            {
                b.image.color = new Color(0.72f, 0.72f, 0.72f, 1f);
            }
            bricks[i] = b;
        }

        if (paddle != null)
        {
            paddle.sizeDelta = new Vector2(normalPaddleWidth, 32f);
            paddle.anchoredPosition = new Vector2(-32f, -372f);
        }

        if (ball != null)
        {
            ball.anchoredPosition = new Vector2(-160f, -210f);
        }

        if (capsuleE != null)
        {
            capsuleE.anchoredPosition = new Vector2(-180f, -110f);
            capsuleE.gameObject.SetActive(true);
        }

        ResetBallVelocity(new Vector2(0.55f, 0.835f));
    }

    private void ResetBallVelocity(Vector2 direction)
    {
        ballVelocity = direction.normalized * ballSpeed;
    }

    private void AddScore(int amount)
    {
        score += amount;
        if (score > highScore)
        {
            highScore = score;
        }
        UpdateScoreUi();
    }

    private void UpdateScoreUi()
    {
        if (scoreText != null) scoreText.text = score.ToString();
        if (highScoreText != null) highScoreText.text = highScore.ToString();
    }

    private static Rect GetLocalRect(RectTransform rt)
    {
        Vector2 size = rt.rect.size;
        Vector2 pos = rt.anchoredPosition - Vector2.Scale(size, rt.pivot);
        return new Rect(pos, size);
    }

    private Rect GetRectInPlayField(RectTransform target)
    {
        Vector3[] corners = new Vector3[4];
        target.GetWorldCorners(corners);
        Vector2 bl = playField.InverseTransformPoint(corners[0]);
        Vector2 tr = playField.InverseTransformPoint(corners[2]);
        return Rect.MinMaxRect(bl.x, bl.y, tr.x, tr.y);
    }

    private static void ResolveAxisBounce(Rect ballRect, Rect targetRect, ref Vector2 velocity)
    {
        float overlapX = Mathf.Min(ballRect.xMax, targetRect.xMax) - Mathf.Max(ballRect.xMin, targetRect.xMin);
        float overlapY = Mathf.Min(ballRect.yMax, targetRect.yMax) - Mathf.Max(ballRect.yMin, targetRect.yMin);

        if (overlapX < overlapY)
        {
            velocity.x = -velocity.x;
        }
        else
        {
            velocity.y = -velocity.y;
        }
    }
}
