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
    // The profiling pass needs one run per scene and condition.
    public int RunsPerScene => ProfilerBreakdownLogger.Active ? 1 : runsPerScene;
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
        if (DemoMode.Active)
        {
            yield return DemoRun();
            yield break;
        }
        switchboard = FindAnyObjectByType<OptimizationSwitchboard>();
        Scene scene = SceneManager.GetActiveScene();
        string conditionName = switchboard != null ? switchboard.CurrentName : "Baseline";
        metricsLogger.BeginRecording();
        // Profiling pass (player started with -profile): also record the profiler marker breakdown.
        ProfilerBreakdownLogger profiler = ProfilerBreakdownLogger.Instance;
        if (profiler != null)
        {
            profiler.Begin(scene.name, conditionName);
        }
        yield return new WaitForSeconds(intactTime);
        shaker.StartShake();
        yield return new WaitUntil(() => shaker.HasShaken);
        yield return new WaitForSeconds(afterShakeTime);
        string condition = switchboard != null ? "_" + switchboard.CurrentName : "";
        int runNumber = switchboard != null ? switchboard.CurrentRun : runIndex + 1;
        string runName = $"{scene.name}{condition}_run{runNumber}";
        metricsLogger.EndRecording($"{ProfilerBreakdownLogger.FilePrefix}{runName}.csv");
        if (profiler != null)
        {
            profiler.End(runName);
        }
        // With a switchboard, its shuffled schedule decides the next condition and run of this
        // scene; only after its last entry does the next scene start.
        if (switchboard != null)
        {
            if (switchboard.Advance())
            {
                SceneManager.LoadScene(scene.buildIndex);
                yield break;
            }
        }
        else
        {
            runIndex++;
            if (runIndex < RunsPerScene)
            {
                SceneManager.LoadScene(scene.buildIndex);
                yield break;
            }
            runIndex = 0;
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
    // Presentation recording (see DemoMode): one run of one condition in one scene, or one
    // screenshot of the intact scene. Nothing is logged.
    private IEnumerator DemoRun()
    {
        if (SceneManager.GetActiveScene().name != DemoMode.Scene)
        {
            SceneManager.LoadScene(DemoMode.Scene);
            yield break;
        }
        if (DemoMode.PhotoPath != null)
        {
            yield return new WaitForSeconds(1f);
            ScreenCapture.CaptureScreenshot(DemoMode.PhotoPath);
            yield return new WaitForSeconds(1f);
            Quit();
            yield break;
        }
        yield return new WaitForSeconds(intactTime);
        shaker.StartShake();
        yield return new WaitUntil(() => shaker.HasShaken);
        yield return new WaitForSeconds(afterShakeTime);
        Quit();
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