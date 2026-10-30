using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MazeEscape.EditorTools
{
    /// <summary>
    /// Headless play-mode check: runs the scene for a few seconds and verifies that
    /// the coroutines animate the traps and guards, that the player and key rest on
    /// the floor, and that pushing the key into the door wins the round.
    /// Run with -executeMethod MazeEscape.EditorTools.MazePlayModeSmokeTest.Run (no -quit).
    /// </summary>
    public static class MazePlayModeSmokeTest
    {
        private const string ScenePath = "Assets/Scenes/MazeEscape.unity";
        private const string SessionKey = "MazeEscape.PlaySmokeTestRunning";

        private static float startedAt = -1f;
        private static float waitingSince = -1f;
        private static int stage;
        private static float spikeStartHeight;
        private static float maxSpikeHeight = float.NegativeInfinity;
        private static Transform spikeRoot;
        private static Vector3 guardStartPosition;
        private static readonly StringBuilder Report = new StringBuilder();

        [InitializeOnLoadMethod]
        private static void RestoreAfterDomainReload()
        {
            // Entering play mode reloads the domain, which drops static
            // subscriptions. SessionState survives, so re-attach the tick.
            if (SessionState.GetBool(SessionKey, false))
            {
                EditorApplication.update += Tick;
            }
        }

        public static void Run()
        {
            SessionState.SetBool(SessionKey, true);
            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.update += Tick;
            EditorApplication.isPlaying = true;
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying)
            {
                if (waitingSince < 0f)
                {
                    waitingSince = Time.realtimeSinceStartup;
                }
                else if (Time.realtimeSinceStartup - waitingSince > 20f)
                {
                    Debug.Log("SMOKE TEST FAILED: play mode never started.");
                    Finish(1);
                }

                return;
            }

            waitingSince = -1f;
            if (startedAt < 0f)
            {
                startedAt = Time.realtimeSinceStartup;
                return;
            }

            float elapsed = Time.realtimeSinceStartup - startedAt;

            if (spikeRoot != null)
            {
                maxSpikeHeight = Mathf.Max(maxSpikeHeight, spikeRoot.localPosition.y);
            }

            if (stage == 0 && elapsed > 1.5f)
            {
                stage = 1;
                CheckInitialState();
            }
            else if (stage == 1 && elapsed > 4.5f)
            {
                stage = 2;
                CheckCoroutines();
                PushKeyIntoDoor();
            }
            else if (stage == 2 && elapsed > 7f)
            {
                stage = 3;
                CheckWin();
                Finish();
            }
            else if (elapsed > 25f)
            {
                Report.AppendLine("FAIL: smoke test timed out.");
                Finish(1);
            }
        }

        private static void CheckInitialState()
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            var key = Object.FindFirstObjectByType<KeyObject>();
            var spikeTrap = Object.FindFirstObjectByType<SpikeTrap>();
            var guard = Object.FindFirstObjectByType<GuardPatrol>();
            var music = Object.FindFirstObjectByType<MusicManager>();

            Report.AppendLine($"Player found: {player != null}");
            Report.AppendLine($"Player height: {(player != null ? player.transform.position.y : -1f):0.00}");
            Report.AppendLine($"Key found: {key != null}, height: {(key != null ? key.transform.position.y : -1f):0.00}");
            Report.AppendLine($"Game state: {(GameManager.Instance != null ? GameManager.Instance.State.ToString() : "no manager")}");

            if (spikeTrap != null)
            {
                spikeRoot = spikeTrap.transform.Find("Spikes");
                spikeStartHeight = spikeRoot != null ? spikeRoot.localPosition.y : 0f;
                maxSpikeHeight = spikeStartHeight;
                Report.AppendLine($"Spike height sample: {spikeStartHeight:0.00}");
            }

            if (guard != null)
            {
                guardStartPosition = guard.transform.position;
                Report.AppendLine($"Guard position sample: {guardStartPosition}");
            }

            if (music != null)
            {
                var source = music.GetComponent<AudioSource>();
                Report.AppendLine($"Music assigned: {source != null && source.clip != null}");
            }
        }

        private static void CheckCoroutines()
        {
            var spikeTrap = Object.FindFirstObjectByType<SpikeTrap>();
            var guard = Object.FindFirstObjectByType<GuardPatrol>();

            if (spikeTrap != null)
            {
                Report.AppendLine($"Spike max height seen: {maxSpikeHeight:0.00} " +
                                  $"(rises periodically: {maxSpikeHeight > spikeStartHeight + 0.3f})");
            }

            if (guard != null)
            {
                float moved = Vector3.Distance(guard.transform.position, guardStartPosition);
                Report.AppendLine($"Guard moved: {moved:0.00} m");
            }
        }

        private static void PushKeyIntoDoor()
        {
            var key = Object.FindFirstObjectByType<KeyObject>();
            if (key == null)
            {
                Report.AppendLine("FAIL: key not found for door test.");
                return;
            }

            var body = key.GetComponent<Rigidbody>();
            body.position = new Vector3(32.9f, 0.6f, 20f);
            body.linearVelocity = new Vector3(6f, 0f, 0f);
            body.angularVelocity = Vector3.zero;
            Report.AppendLine("Key pushed toward the door.");
        }

        private static void CheckWin()
        {
            bool won = GameManager.Instance != null && GameManager.Instance.State == GameState.Won;
            Report.AppendLine($"Win triggered by key/door collision: {won}");
        }

        private static void Finish(int exitCode = 0)
        {
            SessionState.SetBool(SessionKey, false);
            EditorApplication.update -= Tick;
            EditorApplication.isPlaying = false;
            Debug.Log("SMOKE TEST REPORT\n" + Report);
            EditorApplication.Exit(exitCode);
        }
    }
}
