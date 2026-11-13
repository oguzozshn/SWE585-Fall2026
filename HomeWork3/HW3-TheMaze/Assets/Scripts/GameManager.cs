using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    // Raised once when the round ends; true means the player escaped
    public static event System.Action<bool> GameEnded;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text messageText;
    private bool isGameOver;
    private void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        gameOverPanel.SetActive(false);
    }
    public void Win()
    {
        EndGame("YOU ESCAPED!", "The key opened the door.", true);
    }
    public void Lose(string reason)
    {
        EndGame("YOU DIED", reason, false);
    }
    private void EndGame(string title, string message, bool won)
    {
        if (isGameOver) return;
        isGameOver = true;
        titleText.text = title;
        messageText.text = message + "\nPlay another round?";
        gameOverPanel.SetActive(true);
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        GameEnded?.Invoke(won);
    }
    public void PlayAgain()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
Application.Quit();
#endif
    }
}