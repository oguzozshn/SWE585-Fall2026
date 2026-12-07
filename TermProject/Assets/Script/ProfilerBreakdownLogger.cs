using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.Profiling;

// Profiling pass: records, for every frame of a run, the time of each physics profiler marker,
// a few top-level player loop markers and the memory counters, so the Profiler breakdown can be
// analysed for every scene and condition instead of reading it off screenshots.
//
// Only active when the player is started with "-profile" (TermProject.exe -profile). Then each
// scene and condition runs once, results go to Results/Profile/ (the normal measurement CSVs in
// Results/ are not touched), and the Baseline and All runs at 80 and 120 buildings also write a
// binary Profiler capture (.raw) that the Unity Profiler window can open.
//
// The recorders and the binary capture add overhead, so this pass explains where the time goes;
// the timings themselves come from the normal measurement runs.
public class ProfilerBreakdownLogger : MonoBehaviour
{
    public const string Argument = "-profile";
    private const string Folder = "Profile";

    // Markers outside the Physics category that frame the physics time in the player loop.
    private static readonly string[] ExtraMarkers =
    {
        "PlayerLoop",
        "FixedUpdate.PhysicsFixedUpdate",
        "FixedUpdate.ScriptRunBehaviourFixedUpdate",
        "FixedBehaviourUpdate",
        "Update.ScriptRunBehaviourUpdate",
        "BehaviourUpdate",
        "PreLateUpdate.ScriptRunBehaviourLateUpdate",
        "LateBehaviourUpdate",
        "PostLateUpdate.FinishFrameRendering",
        "Gfx.WaitForPresentOnGfxThread",
        "Gfx.WaitForRenderThread",
        "GC.Collect",
    };

    private static readonly string[] MemoryCounters =
    {
        "Total Used Memory",
        "Total Reserved Memory",
        "GC Used Memory",
        "GC Reserved Memory",
        "GC Allocated In Frame",
        "Gfx Used Memory",
        "System Used Memory",
    };

    public static bool Active { get; private set; }
    public static ProfilerBreakdownLogger Instance { get; private set; }

    // Prefix for the file names the experiment writes, so profiling CSVs go to their own folder.
    public static string FilePrefix => Active ? Folder + "/" : "";

    private readonly List<ProfilerRecorder> recorders = new List<ProfilerRecorder>();
    private readonly List<string> columns = new List<string>();
    private readonly List<double> scales = new List<double>();
    private readonly List<double[]> frames = new List<double[]>();
    private readonly List<string> phases = new List<string>();
    private GroundShaker shaker;
    private bool recording;
    private bool binaryLog;
    private float startTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        Active = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), Argument) >= 0;
        Instance = null;
        if (!Active)
        {
            return;
        }
        Directory.CreateDirectory(Path.Combine(ResultsFolder(), Folder));
        var host = new GameObject(nameof(ProfilerBreakdownLogger));
        DontDestroyOnLoad(host);
        Instance = host.AddComponent<ProfilerBreakdownLogger>();
        Debug.Log("ProfilerBreakdownLogger: profiling pass, one run per scene and condition.");
    }

    private static string ResultsFolder()
    {
        return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Results"));
    }

    public void Begin(string sceneName, string condition)
    {
        StopRecorders();
        frames.Clear();
        phases.Clear();
        shaker = FindAnyObjectByType<GroundShaker>();
        StartRecorders();

        // Binary captures only where the challenge shows, to keep the files few and small.
        binaryLog = (sceneName == "Load_080" || sceneName == "Load_120")
                    && (condition == "Baseline" || condition == "All");
        if (binaryLog)
        {
            Profiler.logFile = Path.Combine(ResultsFolder(), Folder, $"{sceneName}_{condition}");
            Profiler.enableBinaryLog = true;
            Profiler.enabled = true;
        }
        startTime = Time.unscaledTime;
        recording = true;
    }

    public void End(string runName)
    {
        recording = false;
        if (binaryLog)
        {
            Profiler.enabled = false;
            Profiler.enableBinaryLog = false;
            Profiler.logFile = "";
        }
        string path = Path.Combine(ResultsFolder(), Folder, runName + "_markers.csv");
        File.WriteAllText(path, BuildCsv());
        Debug.Log($"ProfilerBreakdownLogger: {frames.Count} frames, {columns.Count} columns written to {path}");
        StopRecorders();
    }

    private void StartRecorders()
    {
        var wanted = new HashSet<string>(ExtraMarkers);
        wanted.UnionWith(MemoryCounters);
        var handles = new List<ProfilerRecorderHandle>();
        ProfilerRecorderHandle.GetAvailable(handles);
        var seen = new HashSet<string>();
        foreach (ProfilerRecorderHandle handle in handles)
        {
            ProfilerRecorderDescription description = ProfilerRecorderHandle.GetDescription(handle);
            bool physics = description.Category == ProfilerCategory.Physics;
            if ((!physics && !wanted.Contains(description.Name)) || !seen.Add(description.Name))
            {
                continue;
            }
            var recorder = new ProfilerRecorder(handle, 1);
            recorder.Start();
            recorders.Add(recorder);
            switch (description.UnitType)
            {
                case ProfilerMarkerDataUnit.TimeNanoseconds:
                    columns.Add(Clean(description.Name) + " [ms]");
                    scales.Add(1e-6);
                    break;
                case ProfilerMarkerDataUnit.Bytes:
                    columns.Add(Clean(description.Name) + " [MB]");
                    scales.Add(1.0 / (1024 * 1024));
                    break;
                default:
                    columns.Add(Clean(description.Name));
                    scales.Add(1.0);
                    break;
            }
        }
    }

    private void StopRecorders()
    {
        foreach (ProfilerRecorder recorder in recorders)
        {
            recorder.Dispose();
        }
        recorders.Clear();
        columns.Clear();
        scales.Clear();
    }

    private static string Clean(string name)
    {
        return name.Replace(',', ';').Replace('"', '\'');
    }

    // Like PhysicsMetricsLogger, each row describes the previous completed frame.
    private void LateUpdate()
    {
        if (!recording)
        {
            return;
        }
        var values = new double[recorders.Count + 2];
        values[0] = Time.unscaledTime - startTime;
        values[1] = Time.unscaledDeltaTime * 1000.0;
        for (int i = 0; i < recorders.Count; i++)
        {
            values[i + 2] = recorders[i].LastValue * scales[i];
        }
        frames.Add(values);
        phases.Add(shaker == null ? "" : shaker.IsShaking ? "shake" : (shaker.HasShaken ? "after" : "intact"));
    }

    private string BuildCsv()
    {
        // Columns that stay 0 for the whole run (markers never hit) are left out.
        var keep = new List<int>();
        for (int c = 0; c < columns.Count; c++)
        {
            foreach (double[] row in frames)
            {
                if (row[c + 2] != 0)
                {
                    keep.Add(c);
                    break;
                }
            }
        }
        var csv = new StringBuilder("time,phase,frameMs");
        foreach (int c in keep)
        {
            csv.Append(',').Append(columns[c]);
        }
        csv.AppendLine();
        for (int r = 0; r < frames.Count; r++)
        {
            double[] row = frames[r];
            csv.Append(row[0].ToString("F3", CultureInfo.InvariantCulture)).Append(',').Append(phases[r]);
            csv.Append(',').Append(row[1].ToString("F3", CultureInfo.InvariantCulture));
            foreach (int c in keep)
            {
                csv.Append(',').Append(row[c + 2].ToString("0.####", CultureInfo.InvariantCulture));
            }
            csv.AppendLine();
        }
        return csv.ToString();
    }

    private void OnDestroy()
    {
        StopRecorders();
    }
}
