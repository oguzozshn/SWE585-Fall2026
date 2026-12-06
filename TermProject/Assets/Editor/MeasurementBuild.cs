using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Builds the Windows player used for the measurements, always to the same folder and with
/// the scenes of the build list, so every measurement build is made the same way.
/// </summary>
public static class MeasurementBuild
{
    private const string OutputPath = "Builds/TermProject.exe";  // relative to the project folder

    [MenuItem("Tools/Earthquake/Build Measurement Player")]
    public static void Build()
    {
        string[] scenes = EditorBuildSettings.scenes
            .Where(scene => scene.enabled)
            .Select(scene => scene.path)
            .ToArray();

        if (scenes.Length == 0)
        {
            Debug.LogError("MeasurementBuild: the build list has no enabled scenes.");
            return;
        }

        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = OutputPath,
            target = BuildTarget.StandaloneWindows64,
            // A release player does not record the Physics.Simulate profiler marker (physicsMs
            // came out as -1), so a development build is used, without script debugging or a
            // profiler connection to keep its overhead small.
            options = BuildOptions.Development,
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result == BuildResult.Succeeded)
        {
            Debug.Log($"MeasurementBuild: {Path.GetFullPath(OutputPath)} built with {scenes.Length} scenes " +
                      $"in {report.summary.totalTime.TotalSeconds:0} s.");
        }
        else
        {
            Debug.LogError($"MeasurementBuild: build {report.summary.result}, {report.summary.totalErrors} errors.");
        }
    }
}
