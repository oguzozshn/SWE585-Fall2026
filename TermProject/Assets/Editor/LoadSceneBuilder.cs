using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds the load-level scenes of the experiment from SampleScene in one step: each level
/// gets the same number of every building type, is saved as its own scene, and the build
/// list is set to these scenes from the smallest load to the largest. SampleScene itself is
/// left unchanged, so the scenes can be rebuilt at any time (for example after a prefab change).
/// </summary>
public static class LoadSceneBuilder
{
    private const string SourceScene = "Assets/Scenes/SampleScene.unity";
    private const string SceneFolder = "Assets/Scenes";
    private const int RunsPerScene = 5;

    // Buildings per type for each load level; the scene name carries the total.
    private static readonly int[] PerTypeCounts = { 1, 5, 10, 20, 30 };

    [MenuItem("Tools/Earthquake/Build Load Scenes")]
    public static void BuildAll()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        var buildScenes = new List<EditorBuildSettingsScene>();
        foreach (int perType in PerTypeCounts)
        {
            string path = $"{SceneFolder}/Load_{perType * 4:000}.unity";
            Scene scene = EditorSceneManager.OpenScene(SourceScene, OpenSceneMode.Single);

            GenerateBuildings(perType);
            SetRunsPerScene(RunsPerScene);

            EditorSceneManager.SaveScene(scene, path, true);
            buildScenes.Add(new EditorBuildSettingsScene(path, true));
            Debug.Log($"LoadSceneBuilder: {path} saved ({perType} of each type).");
        }

        EditorBuildSettings.scenes = buildScenes.ToArray();
        EditorSceneManager.OpenScene(buildScenes[0].path, OpenSceneMode.Single);
        Debug.Log($"LoadSceneBuilder: build list set to {buildScenes.Count} load scenes.");
    }

    // Reuses the Building Generator window logic so the layout and ground joints are
    // exactly the same as when the scenes are made by hand.
    private static void GenerateBuildings(int perType)
    {
        var generator = ScriptableObject.CreateInstance<FrameBuildingSpawner>();
        try
        {
            var settings = new SerializedObject(generator);
            settings.FindProperty("low3Count").intValue = perType;
            settings.FindProperty("low5Count").intValue = perType;
            settings.FindProperty("low7Count").intValue = perType;
            settings.FindProperty("low10Count").intValue = perType;
            settings.FindProperty("clearExisting").boolValue = true;
            settings.ApplyModifiedPropertiesWithoutUndo();

            MethodInfo generate = typeof(FrameBuildingSpawner).GetMethod(
                "Generate", BindingFlags.Instance | BindingFlags.NonPublic);
            generate.Invoke(generator, null);
        }
        finally
        {
            Object.DestroyImmediate(generator);
        }
    }

    private static void SetRunsPerScene(int runs)
    {
        var runner = Object.FindAnyObjectByType<ExperimentRunner>();
        if (runner == null)
        {
            Debug.LogWarning("LoadSceneBuilder: no ExperimentRunner in the scene.");
            return;
        }

        var settings = new SerializedObject(runner);
        settings.FindProperty("runsPerScene").intValue = runs;
        settings.ApplyModifiedPropertiesWithoutUndo();
    }
}
