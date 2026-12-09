using System;
using System.Collections.Generic;
using UnityEngine;

// Sets up the current experiment condition: turns the optimization components on and off and
// applies the condition's parameter levels (the one-factor-at-a-time sweep).
//
// Every scene gets a schedule of (condition, run) pairs in a shuffled order, so no condition
// always runs early or late in the session (runs get slower as the machine heats up).
// ExperimentRunner reloads the scene for every entry; the schedule is static so it survives
// the reload. Global time and physics settings, and the per-body solver and sleep values, are
// put back to the project values before every run, so one condition never leaks into the next.
public class OptimizationSwitchboard : MonoBehaviour
{
    [Serializable]
    public class Condition
    {
        public string name = "Baseline";   // used in the CSV file name: letters and digits only
        public bool physicsSettings;
        public bool wakeOnDemand;
        public bool debrisFreezer;
        public bool budgetGovernor;
        // Runs only in scenes with at least this many buildings (the sweep runs at 80 and 120).
        public int minimumLoad;
        public ParameterOverrides parameters = new ParameterOverrides();
    }

    private const int ShuffleSeed = 585;  // fixed, so the order can be repeated

    [SerializeField] private Condition[] conditions = { new Condition() };
    [SerializeField] private PhysicsSettingsOverride physicsSettings;
    [SerializeField] private WakeOnDemand wakeOnDemand;
    [SerializeField] private DebrisFreezer debrisFreezer;
    [SerializeField] private PhysicsBudgetGovernor budgetGovernor;

    private static readonly List<(int condition, int run)> schedule = new List<(int condition, int run)>();
    private static int schedulePosition;
    private static int scheduledScene;
    private static bool defaultsSaved;
    private static float defaultFixedTimestep;
    private static float defaultMaximumTimestep;
    private static int defaultSolverIterations;
    private static float defaultSleepThreshold;

    public string CurrentName => conditions[schedule[schedulePosition].condition].name;
    public int CurrentRun => schedule[schedulePosition].run;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        schedule.Clear();
        schedulePosition = 0;
        scheduledScene = -1;
        defaultsSaved = false;
    }

    private void Awake()
    {
        if (!defaultsSaved)
        {
            defaultFixedTimestep = Time.fixedDeltaTime;
            defaultMaximumTimestep = Time.maximumDeltaTime;
            defaultSolverIterations = Physics.defaultSolverIterations;
            defaultSleepThreshold = Physics.sleepThreshold;
            defaultsSaved = true;
        }

        RestoreDefaults();
        RestoreBodies();

        if (scheduledScene != gameObject.scene.buildIndex)
        {
            BuildSchedule();
        }

        Condition condition = conditions[schedule[schedulePosition].condition];
        physicsSettings.enabled = condition.physicsSettings;
        wakeOnDemand.enabled = condition.wakeOnDemand;
        debrisFreezer.enabled = condition.debrisFreezer;
        budgetGovernor.enabled = condition.budgetGovernor;
        condition.parameters.Apply();
        Debug.Log($"OptimizationSwitchboard: {gameObject.scene.name} condition '{condition.name}' " +
                  $"run {CurrentRun} ({schedulePosition + 1}/{schedule.Count}), {condition.parameters}");
    }

    // Moves to the next scheduled run of this scene. Returns false after the last one.
    public bool Advance()
    {
        schedulePosition++;
        if (schedulePosition < schedule.Count)
        {
            return true;
        }

        schedulePosition = 0;
        scheduledScene = -1;
        return false;
    }

    // Every condition that applies to this scene's load, runsPerScene times, in a shuffled order.
    private void BuildSchedule()
    {
        int load = SceneLoad(gameObject.scene.name);
        var runner = FindAnyObjectByType<ExperimentRunner>();
        int runs = runner != null ? runner.RunsPerScene : 1;

        schedule.Clear();
        if (DemoMode.Active)
        {
            // One run of the condition named on the command line, whatever the load.
            int index = Array.FindIndex(conditions, c => c.name == DemoMode.Condition);
            if (index < 0)
            {
                Debug.LogError($"OptimizationSwitchboard: no condition '{DemoMode.Condition}', using '{conditions[0].name}'.");
                index = 0;
            }
            schedule.Add((index, 1));
            schedulePosition = 0;
            scheduledScene = gameObject.scene.buildIndex;
            return;
        }
        for (int i = 0; i < conditions.Length; i++)
        {
            if (conditions[i].minimumLoad > load)
            {
                continue;
            }
            for (int run = 1; run <= runs; run++)
            {
                schedule.Add((i, run));
            }
        }

        // Fisher-Yates shuffle with a fixed seed per scene.
        var random = new System.Random(ShuffleSeed + gameObject.scene.buildIndex);
        for (int i = schedule.Count - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            (schedule[i], schedule[j]) = (schedule[j], schedule[i]);
        }

        schedulePosition = 0;
        scheduledScene = gameObject.scene.buildIndex;
    }

    // "Load_080" -> 80. Other scenes (e.g. SampleScene in the editor) run every condition.
    private static int SceneLoad(string sceneName)
    {
        int separator = sceneName.LastIndexOf('_');
        return separator >= 0 && int.TryParse(sceneName.Substring(separator + 1), out int load)
            ? load
            : int.MaxValue;
    }

    // In the editor, runtime changes to these settings could otherwise outlive Play mode.
    private void OnApplicationQuit()
    {
        RestoreDefaults();
    }

    private static void RestoreDefaults()
    {
        Time.fixedDeltaTime = defaultFixedTimestep;
        Time.maximumDeltaTime = defaultMaximumTimestep;
        Physics.defaultSolverIterations = defaultSolverIterations;
        Physics.sleepThreshold = defaultSleepThreshold;
    }

    // Bodies may have been created while the previous condition's solver and sleep values were
    // still the defaults, so they are set back one by one. The log line shows whether that
    // happened.
    private static void RestoreBodies()
    {
        int changed = 0;
        foreach (Rigidbody body in FindObjectsByType<Rigidbody>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (body.solverIterations != defaultSolverIterations ||
                !Mathf.Approximately(body.sleepThreshold, defaultSleepThreshold))
            {
                changed++;
            }
            body.solverIterations = defaultSolverIterations;
            body.sleepThreshold = defaultSleepThreshold;
        }
        if (changed > 0)
        {
            Debug.Log($"OptimizationSwitchboard: {changed} bodies had another condition's solver or sleep values.");
        }
    }

#if UNITY_EDITOR
    // Used by OptimizationsSetup when it creates the prefab.
    public void SetConditions(Condition[] list)
    {
        conditions = list;
    }
#endif
}
