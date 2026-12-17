using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("게임 설정")]
    [SerializeField] private float timeLimit = 30f;

    [Header("UI 연결 (선택 사항)")]
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private TMP_Text resultText;

    private int score = 0;
    private int remainingCoins = 0;
    private float currentTime;
    private bool isGameOver = false;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        Time.timeScale = 1f;
        currentTime = timeLimit;
        
        // ItemSpawner의 Start()가 먼저 실행되어 코인이 생성된 뒤 개수를 세도록 한 프레임 지연
        Invoke(nameof(CountInitialCoins), 0.05f);

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }

        UpdateUI();
    }

    private void CountInitialCoins()
    {
        remainingCoins = FindObjectsByType<Coin>(FindObjectsSortMode.None).Length;
        UpdateUI();
    }

    public void RegisterCoin()
    {
        remainingCoins++;
        UpdateUI();
    }

    private void Update()
    {
        if (isGameOver) return;

        currentTime -= Time.deltaTime;
        if (currentTime <= 0f)
        {
            currentTime = 0f;
            EndGame("시간 초과! 게임 오버");
        }

        UpdateUI();
    }

    public void AddScore(int amount)
    {
        if (isGameOver) return;

        score += amount;
        remainingCoins--;
        UpdateUI();

        if (remainingCoins <= 0)
        {
            EndGame("모든 코인 획득! 클리어!");
        }
    }

    private void UpdateUI()
    {
        if (scoreText != null)
        {
            scoreText.text = $"Score: {score} (남은 코인: {remainingCoins})";
        }

        if (timerText != null)
        {
            timerText.text = $"Time: {currentTime:F1}s";
        }
    }

    private void EndGame(string message)
    {
        isGameOver = true;
        Time.timeScale = 0f;

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }

        if (resultText != null)
        {
            resultText.text = $"{message}\n최종 점수: {score}";
        }
        else
        {
            Debug.Log($"{message} | 최종 점수: {score}");
        }
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
