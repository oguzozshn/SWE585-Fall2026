using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
public class ExperimentRunner : MonoBehaviour
{
    [SerializeField] private GroundShaker shaker;
    [SerializeField] private PhysicsMetricsLogger metricsLogger;
    [SerializeField] private bool autoRun = true;
    [SerializeField] private int runsPerScene = 5;
    [SerializeField] private float intactTime = 2f;
    [SerializeField] private float afterShakeTime = 10f;
    private static int runIndex;
    // Optional: when the scene has one, every run is repeated for each optimization condition.
    private OptimizationSwitchboard switchboard;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRunIndex()
    {
        runIndex = 0;
    }
    private IEnumerator Start()
    {
        if (!autoRun)
        {
            yield break;
        }
        switchboard = FindAnyObjectByType<OptimizationSwitchboard>();
        metricsLogger.BeginRecording();
        yield return new WaitForSeconds(intactTime);
        shaker.StartShake();
        yield return new WaitUntil(() => shaker.HasShaken);
        yield return new WaitForSeconds(afterShakeTime);
        Scene scene = SceneManager.GetActiveScene();
        string condition = switchboard != null ? "_" + switchboard.CurrentName : "";
        metricsLogger.EndRecording($"{scene.name}{condition}_run{runIndex + 1}.csv");
        runIndex++;
        if (runIndex < runsPerScene)
        {
            SceneManager.LoadScene(scene.buildIndex);
            yield break;
        }
        runIndex = 0;
        // Order: scene -> condition -> run. Only after the last condition does the next scene start.
        if (switchboard != null && switchboard.NextCondition())
        {
            SceneManager.LoadScene(scene.buildIndex);
            yield break;
        }
        int next = scene.buildIndex + 1;
        if (next < SceneManager.sceneCountInBuildSettings)
        {
            SceneManager.LoadScene(next);
        }
        else
        {
            Quit();
        }
    }
    private static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
Application.Quit();
#endif
    }
}