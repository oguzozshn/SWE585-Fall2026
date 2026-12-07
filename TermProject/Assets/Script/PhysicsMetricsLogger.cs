using System.Globalization;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;
// Records one CSV row per frame while recording: frame, CPU, GPU and physics times, physics
// steps, and the live counts from StructureCounter. Rows stay in memory and are written once
// at the end, so no disk I/O happens during the measured frames.
// All timing columns describe the previous completed frame (profiler and frame timing data
// are only final once a frame has ended).
public class PhysicsMetricsLogger : MonoBehaviour
{
    [SerializeField] private GroundShaker shaker;
    [SerializeField] private StructureCounter counter;
    [SerializeField] private string physicsMarker = "Physics.Simulate";
    private const string Header =
    "time,frame,phase,frameMs,cpuMs,gpuMs,physicsMs,physicsSteps,awakeBodies,intactJoints,memoryMB,governorLevel";
    private readonly StringBuilder rows = new StringBuilder();
    private readonly FrameTiming[] timings = new FrameTiming[1];
    private ProfilerRecorder physicsRecorder;
    private ProfilerRecorder memoryRecorder;   // Profiler counter "Total Used Memory"
    private PhysicsBudgetGovernor governor;    // optional; its level is 0 when it is off
    private int stepsThisFrame;
    private int stepsLastFrame;
    private bool recording;
    private float recordStartTime;
    private int frameIndex;
    public bool IsRecording => recording;
    private void OnEnable()
    {
        physicsRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Physics, physicsMarker);
        memoryRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
    }
    private void OnDisable()
    {
        physicsRecorder.Dispose();
        memoryRecorder.Dispose();
    }
    public void BeginRecording()
    {
        rows.Clear();
        rows.AppendLine(Header);
        recordStartTime = Time.unscaledTime;
        frameIndex = 0;
        stepsThisFrame = 0;
        stepsLastFrame = 0;
        governor = FindAnyObjectByType<PhysicsBudgetGovernor>();
        recording = true;
        if (!physicsRecorder.Valid)
        {
            Debug.LogWarning($"PhysicsMetricsLogger: profiler marker '{physicsMarker}' not found, physicsMs will be - 1.");
        }
    }
    // Stops recording and writes the CSV to <project or build folder>/Results/<fileName>.
    public string EndRecording(string fileName)
    {
        recording = false;
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Results"));
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, fileName);
        File.WriteAllText(path, rows.ToString());
        Debug.Log($"PhysicsMetricsLogger: {frameIndex} frames written to {path}");
        return path;
    }
    private void FixedUpdate()
    {
        stepsThisFrame++;
    }
    private void LateUpdate()
    {
        FrameTimingManager.CaptureFrameTimings();
        if (recording)
        {
            WriteRow();
        }
        stepsLastFrame = stepsThisFrame;
        stepsThisFrame = 0;
    }
    private void WriteRow()
    {
        uint count = FrameTimingManager.GetLatestTimings(1, timings);
        double cpuMs = count > 0 ? timings[0].cpuFrameTime : -1;
        double gpuMs = count > 0 ? timings[0].gpuFrameTime : -1;
        double physicsMs = physicsRecorder.Valid ? physicsRecorder.LastValue / 1e6 : -1; // ns -> ms
        double memoryMB = memoryRecorder.Valid ? memoryRecorder.LastValue / (1024.0 * 1024.0) : -1;
        int governorLevel = governor != null && governor.isActiveAndEnabled ? governor.Level : 0;
        string phase = shaker.IsShaking ? "shake" : (shaker.HasShaken ? "after" : "intact");
        // InvariantCulture: a Turkish system would otherwise write "16,7" and break the CSV.
        rows.AppendLine(string.Format(CultureInfo.InvariantCulture,
        "{0:F3},{1},{2},{3:F3},{4:F3},{5:F3},{6:F3},{7},{8},{9},{10:F1},{11}",
        Time.unscaledTime - recordStartTime,
        frameIndex,
        phase,
        Time.unscaledDeltaTime * 1000f,
        cpuMs,
        gpuMs,
        physicsMs,
        stepsLastFrame,
        counter.AwakeBodies,
        counter.IntactJoints,
        memoryMB,
        governorLevel));
        frameIndex++;
    }
}