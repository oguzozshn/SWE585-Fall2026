using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Creates the Optimizations prefab (the four optimization components, switched off, plus the
/// switchboard with the experiment conditions), places it in SampleScene and rebuilds the
/// load scenes from there, so every load scene gets the same setup.
/// </summary>
public static class OptimizationsSetup
{
    private const string PrefabPath = "Assets/Prefabs/Optimizations.prefab";
    private const string SourceScene = "Assets/Scenes/SampleScene.unity";
    private const string ObjectName = "Optimizations";

    // The one-factor-at-a-time sweep runs only where the challenge shows (80 and 120 buildings).
    private const int SweepMinimumLoad = 80;

    // Optimization conditions run at every load; parameter conditions change one parameter from
    // the project value (Baseline is the middle level of each sweep). Names: letters and digits.
    private static OptimizationSwitchboard.Condition[] CreateConditions()
    {
        return new[]
        {
            Optimization("Baseline", false, false, false, false),
            Optimization("Settings", true, false, false, false),
            Optimization("WakeOnDemand", false, true, false, false),
            Optimization("DebrisFreezer", false, false, true, false),
            Optimization("BudgetGovernor", false, false, false, true),
            Optimization("All", true, true, true, true),

            Parameter("Step10ms", p => p.fixedTimestep = 0.01f),          // project 0.02
            Parameter("Step30ms", p => p.fixedTimestep = 0.03f),
            Parameter("Iter2", p => p.solverIterations = 2),              // project 6
            Parameter("Iter12", p => p.solverIterations = 12),
            Parameter("MaxStep100ms", p => p.maximumAllowedTimestep = 0.1f), // project 0.333
            Parameter("Sleep050", p => p.sleepThreshold = 0.05f),         // project 0.005
            Parameter("Break050", p => p.breakForceScale = 0.5f),         // project x1
            Parameter("Break200", p => p.breakForceScale = 2f),
            Parameter("Shake025", p => p.shakeAmplitude = 0.25f),         // scene 0.5 m
            Parameter("Shake100", p => p.shakeAmplitude = 1f),
        };
    }

    private static OptimizationSwitchboard.Condition Optimization(string name, bool settings, bool wake,
        bool freeze, bool governor)
    {
        return new OptimizationSwitchboard.Condition
        {
            name = name,
            physicsSettings = settings,
            wakeOnDemand = wake,
            debrisFreezer = freeze,
            budgetGovernor = governor,
        };
    }

    private static OptimizationSwitchboard.Condition Parameter(string name, System.Action<ParameterOverrides> set)
    {
        var condition = new OptimizationSwitchboard.Condition { name = name, minimumLoad = SweepMinimumLoad };
        set(condition.parameters);
        return condition;
    }

    [MenuItem("Tools/Earthquake/Set Up Optimizations")]
    public static void SetUp()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(SourceScene, OpenSceneMode.Single);
        GameObject prefab = CreatePrefab();

        // Replace an earlier copy, so running the menu again does not stack instances.
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == ObjectName)
            {
                Object.DestroyImmediate(root);
            }
        }

        PrefabUtility.InstantiatePrefab(prefab, scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"OptimizationsSetup: {PrefabPath} created and added to {SourceScene}.");

        LoadSceneBuilder.BuildAll();
    }

    private static GameObject CreatePrefab()
    {
        var temp = new GameObject(ObjectName);
        var settings = temp.AddComponent<PhysicsSettingsOverride>();
        var wake = temp.AddComponent<WakeOnDemand>();
        var freezer = temp.AddComponent<DebrisFreezer>();
        var governor = temp.AddComponent<PhysicsBudgetGovernor>();
        var board = temp.AddComponent<OptimizationSwitchboard>();

        // Off by default: the switchboard turns on the ones the current condition needs.
        settings.enabled = false;
        wake.enabled = false;
        freezer.enabled = false;
        governor.enabled = false;

        var boardSettings = new SerializedObject(board);
        boardSettings.FindProperty("physicsSettings").objectReferenceValue = settings;
        boardSettings.FindProperty("wakeOnDemand").objectReferenceValue = wake;
        boardSettings.FindProperty("debrisFreezer").objectReferenceValue = freezer;
        boardSettings.FindProperty("budgetGovernor").objectReferenceValue = governor;

        boardSettings.ApplyModifiedPropertiesWithoutUndo();
        board.SetConditions(CreateConditions());

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, PrefabPath);
        Object.DestroyImmediate(temp);
        return prefab;
    }
}
