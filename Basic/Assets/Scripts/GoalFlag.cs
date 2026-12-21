using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GoalFlag : MonoBehaviour
{
    [Header("클리어 후 재시작 대기 시간(초)")]
    [SerializeField] private float restartDelay = 1.5f;

    private bool isCleared = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isCleared && other.CompareTag("Player"))
        {
            isCleared = true;
            Debug.Log("클리어!");
            StartCoroutine(RestartAfterDelay());
        }
    }

    private IEnumerator RestartAfterDelay()
    {
        yield return new WaitForSeconds(restartDelay);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.RestartStage();
        }
        else
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
