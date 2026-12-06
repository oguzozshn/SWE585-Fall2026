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

    // name, physics settings, wake on demand, debris freezer, budget governor
    private static readonly (string name, bool settings, bool wake, bool freeze, bool governor)[] Conditions =
    {
        ("Baseline", false, false, false, false),
        ("Settings", true, false, false, false),
        ("WakeOnDemand", false, true, false, false),
        ("DebrisFreezer", false, false, true, false),
        ("BudgetGovernor", false, false, false, true),
        ("All", true, true, true, true),
    };

    [MenuItem("Tools/Earthquake/Set Up Optimizations")]
    public static void SetUp()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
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

        SerializedProperty list = boardSettings.FindProperty("conditions");
        list.arraySize = Conditions.Length;
        for (int i = 0; i < Conditions.Length; i++)
        {
            SerializedProperty item = list.GetArrayElementAtIndex(i);
            item.FindPropertyRelative("name").stringValue = Conditions[i].name;
            item.FindPropertyRelative("physicsSettings").boolValue = Conditions[i].settings;
            item.FindPropertyRelative("wakeOnDemand").boolValue = Conditions[i].wake;
            item.FindPropertyRelative("debrisFreezer").boolValue = Conditions[i].freeze;
            item.FindPropertyRelative("budgetGovernor").boolValue = Conditions[i].governor;
        }
        boardSettings.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, PrefabPath);
        Object.DestroyImmediate(temp);
        return prefab;
    }
}
