using System;
using UnityEngine;

// Turns the optimization components on and off for the current experiment condition.
// ExperimentRunner moves to the next condition after its runs; the index is static so it
// survives the scene reload. Global time and physics settings are put back to the project
// values before every scene, so one condition never leaks into the next.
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
    }

    [SerializeField] private Condition[] conditions = { new Condition() };
    [SerializeField] private PhysicsSettingsOverride physicsSettings;
    [SerializeField] private WakeOnDemand wakeOnDemand;
    [SerializeField] private DebrisFreezer debrisFreezer;
    [SerializeField] private PhysicsBudgetGovernor budgetGovernor;

    private static int conditionIndex;
    private static bool defaultsSaved;
    private static float defaultFixedTimestep;
    private static float defaultMaximumTimestep;
    private static int defaultSolverIterations;
    private static float defaultSleepThreshold;

    public string CurrentName => conditions[conditionIndex].name;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        conditionIndex = 0;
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

        Condition condition = conditions[conditionIndex];
        physicsSettings.enabled = condition.physicsSettings;
        wakeOnDemand.enabled = condition.wakeOnDemand;
        debrisFreezer.enabled = condition.debrisFreezer;
        budgetGovernor.enabled = condition.budgetGovernor;
        Debug.Log($"OptimizationSwitchboard: condition '{condition.name}'");
    }

    // Moves to the next condition. Returns false after the last one and starts over.
    public bool NextCondition()
    {
        conditionIndex++;
        if (conditionIndex < conditions.Length)
        {
            return true;
        }

        conditionIndex = 0;
        return false;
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
}
