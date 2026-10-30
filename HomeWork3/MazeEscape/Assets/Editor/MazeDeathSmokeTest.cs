using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MazeEscape.EditorTools
{
    /// <summary>
    /// Headless play-mode check for the trap kill path: waits until the spike
    /// trap is raised, drops the player into it and expects a lost round.
    /// Run with -executeMethod MazeEscape.EditorTools.MazeDeathSmokeTest.Run (no -quit).
    /// </summary>
    public static class MazeDeathSmokeTest
    {
        private const string ScenePath = "Assets/Scenes/MazeEscape.unity";
        private const string SessionKey = "MazeEscape.DeathSmokeTestRunning";

        private static float startedAt = -1f;
        private static float insideAt = -1f;
        private static float waitingSince = -1f;
        private static int stage;

        [InitializeOnLoadMethod]
        private static void RestoreAfterDomainReload()
        {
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
                    Debug.Log("DEATH TEST FAILED: play mode never started.");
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

            if (stage == 0 && elapsed > 2.2f)
            {
                var trap = Object.FindFirstObjectByType<SpikeTrap>();
                Transform spikes = trap != null ? trap.transform.Find("Spikes") : null;
                if (trap != null && spikes != null && spikes.localPosition.y > -0.6f)
                {
                    stage = 1;
                    insideAt = elapsed;
                    TeleportInto(trap);
                }
            }
            else if (stage == 1 && elapsed > insideAt + 0.4f)
            {
                stage = 2;
                bool died = GameManager.Instance != null && GameManager.Instance.State == GameState.Lost;
                Debug.Log($"DEATH TEST: spike trap killed the player: {died}");
                Finish(died ? 0 : 1);
            }
            else if (elapsed > 20f)
            {
                Debug.Log("DEATH TEST: timed out");
                Finish(1);
            }
        }

        private static void TeleportInto(SpikeTrap trap)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
            {
                Debug.Log("DEATH TEST: player not found");
                return;
            }

            var body = player.GetComponent<Rigidbody>();
            Vector3 position = trap.transform.position + new Vector3(0f, 0.25f, 0f);
            body.position = position;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            Debug.Log($"DEATH TEST: player dropped into the spike trap at {position}");
        }

        private static void Finish(int exitCode)
        {
            SessionState.SetBool(SessionKey, false);
            EditorApplication.update -= Tick;
            EditorApplication.isPlaying = false;
            EditorApplication.Exit(exitCode);
        }
    }
}
