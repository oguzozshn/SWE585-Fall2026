using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MazeEscape
{
    public enum GameState
    {
        Playing,
        Won,
        Lost
    }

    /// <summary>
    /// Owns the round flow: win on key/door collision, death on traps and guards,
    /// and the end-of-round panel with the two bonus buttons.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Scene references")]
        [SerializeField] private PlayerController player;
        [SerializeField] private GameObject endPanel;
        [SerializeField] private Text endTitle;
        [SerializeField] private Text endMessage;
        [SerializeField] private Button playAgainButton;
        [SerializeField] private Button quitButton;

        [Header("Flow")]
        [SerializeField] private float endRevealDelay = 1.4f;

        private float roundStartTime;
        private float frozenElapsedTime;

        public GameState State { get; private set; } = GameState.Playing;
        public bool IsPlaying => State == GameState.Playing;
        public float ElapsedTime => IsPlaying ? Time.time - roundStartTime : frozenElapsedTime;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            Time.timeScale = 1f;
        }

        private void Start()
        {
            roundStartTime = Time.time;
            if (endPanel != null)
            {
                endPanel.SetActive(false);
            }

            if (playAgainButton != null)
            {
                playAgainButton.onClick.AddListener(PlayAgain);
            }

            if (quitButton != null)
            {
                quitButton.onClick.AddListener(QuitGame);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void Win()
        {
            if (!IsPlaying)
            {
                return;
            }

            State = GameState.Won;
            frozenElapsedTime = Time.time - roundStartTime;
            if (player != null)
            {
                player.DisableInput();
            }

            StartCoroutine(ShowEndRoutine(true, null));
        }

        public void KillPlayer(string cause)
        {
            if (!IsPlaying)
            {
                return;
            }

            State = GameState.Lost;
            frozenElapsedTime = Time.time - roundStartTime;
            if (player != null)
            {
                player.Die();
            }

            StartCoroutine(ShowEndRoutine(false, cause));
        }

        private IEnumerator ShowEndRoutine(bool won, string cause)
        {
            yield return new WaitForSeconds(endRevealDelay);

            if (endPanel != null)
            {
                endPanel.SetActive(true);
            }

            if (endTitle != null)
            {
                endTitle.text = won ? "YOU ESCAPED!" : "YOU DIED";
                endTitle.color = won ? new Color(1f, 0.85f, 0.25f) : new Color(0.95f, 0.3f, 0.3f);
            }

            if (endMessage != null)
            {
                endMessage.text = won
                    ? $"The golden key opened the exit door in {frozenElapsedTime:0.0} seconds."
                    : $"Caught by {cause}. The maze claims another wanderer.";
            }

            Time.timeScale = 0f;
        }

        private void PlayAgain()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void QuitGame()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
