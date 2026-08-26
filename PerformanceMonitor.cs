using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;
using TMPro;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Displays and records runtime performance metrics (FPS, frame time, memory,
/// and Editor-only draw call / triangle counts).
///
/// USAGE
///  1. Create an empty GameObject named "PerformanceMonitor" and add this script.
///  2. (Optional) Assign a TextMeshPro text object so the stats are visible inside the headset.
///  3. Press F1 in the Editor (or call LogSnapshot from a UnityEvent) to save a
///     labelled snapshot. Snapshots are written to a CSV in Application.persistentDataPath.
///  4. Take one snapshot labelled "Before" and one labelled "After" for your
///     comparative analysis in the Game Design Document.
/// </summary>
public class PerformanceMonitor : MonoBehaviour
{
    [Header("Display")]
    [Tooltip("Optional world-space TextMeshPro label. Required to see stats inside the Quest headset.")]
    [SerializeField] private TMP_Text displayText;

    [Tooltip("Draw an on-screen overlay in the Editor Game view.")]
    [SerializeField] private bool showEditorOverlay = true;

    [Tooltip("How often the on-screen readout refreshes, in seconds.")]
    [SerializeField, Range(0.05f, 2f)] private float refreshInterval = 0.5f;

    [Header("Sampling")]
    [Tooltip("Number of recent frames used to compute average / min / max FPS.")]
    [SerializeField, Range(30, 600)] private int sampleWindow = 180;

    [Tooltip("Target framerate for the headset. Quest 3 runs at 72, 90 or 120 Hz.")]
    [SerializeField] private float targetFps = 72f;

    [Header("Snapshot Logging")]
    [Tooltip("File name written to Application.persistentDataPath.")]
    [SerializeField] private string csvFileName = "performance_log.csv";

    [Tooltip("Label used for the next snapshot. Change to 'After' once optimizations are applied.")]
    [SerializeField] private string snapshotLabel = "Before";

    // --- runtime state -------------------------------------------------
    private readonly Queue<float> frameTimes = new Queue<float>();
    private float refreshTimer;
    private string cachedReadout = "";

    private float CurrentFps => Time.unscaledDeltaTime > 0f ? 1f / Time.unscaledDeltaTime : 0f;

    private void Update()
    {
        // Record this frame's duration in the rolling window.
        frameTimes.Enqueue(Time.unscaledDeltaTime);
        while (frameTimes.Count > sampleWindow)
            frameTimes.Dequeue();

        refreshTimer += Time.unscaledDeltaTime;
        if (refreshTimer >= refreshInterval)
        {
            refreshTimer = 0f;
            cachedReadout = BuildReadout();
            if (displayText != null)
                displayText.text = cachedReadout;
        }

        if (SnapshotKeyPressed())
            LogSnapshot(snapshotLabel);
    }

    private bool SnapshotKeyPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.F1);
#endif
    }

    /// <summary>Computes average, minimum and maximum FPS across the sample window.</summary>
    private void GetFpsStats(out float avg, out float min, out float max)
    {
        avg = min = max = 0f;
        if (frameTimes.Count == 0) return;

        float total = 0f;
        float shortest = float.MaxValue;
        float longest = 0f;

        foreach (float dt in frameTimes)
        {
            total += dt;
            if (dt < shortest) shortest = dt;
            if (dt > longest) longest = dt;
        }

        avg = frameTimes.Count / total;      // frames divided by elapsed time
        max = shortest > 0f ? 1f / shortest : 0f;
        min = longest > 0f ? 1f / longest : 0f;
    }

    private string BuildReadout()
    {
        GetFpsStats(out float avg, out float min, out float max);

        var sb = new StringBuilder();
        sb.AppendLine($"FPS  {CurrentFps:F0}   (avg {avg:F1} / min {min:F1} / max {max:F1})");
        sb.AppendLine($"Frame time  {Time.unscaledDeltaTime * 1000f:F2} ms   Target {1000f / targetFps:F2} ms");
        sb.AppendLine($"Texture memory  {Texture.currentTextureMemory / (1024f * 1024f):F1} MB");
        sb.AppendLine($"Reserved memory  {Profiler.GetTotalReservedMemoryLong() / (1024f * 1024f):F1} MB");

#if UNITY_EDITOR
        // These counters only exist in the Editor. On device, use the Unity Profiler
        // or OVR Metrics Tool to read draw calls and triangle counts.
        sb.AppendLine($"Draw calls  {UnityEditor.UnityStats.drawCalls}   Batches  {UnityEditor.UnityStats.batches}");
        sb.AppendLine($"SetPass calls  {UnityEditor.UnityStats.setPassCalls}");
        sb.AppendLine($"Triangles  {UnityEditor.UnityStats.triangles:N0}   Vertices  {UnityEditor.UnityStats.vertices:N0}");
#endif
        return sb.ToString();
    }

    /// <summary>
    /// Writes one labelled row of metrics to the CSV file. Safe to hook to a
    /// UnityEvent, a UI button, or an InteractionTrigger.
    /// </summary>
    public void LogSnapshot(string label)
    {
        GetFpsStats(out float avg, out float min, out float max);

        int drawCalls = -1, batches = -1, tris = -1, verts = -1;
#if UNITY_EDITOR
        drawCalls = UnityEditor.UnityStats.drawCalls;
        batches   = UnityEditor.UnityStats.batches;
        tris      = UnityEditor.UnityStats.triangles;
        verts     = UnityEditor.UnityStats.vertices;
#endif

        string path = Path.Combine(Application.persistentDataPath, csvFileName);
        bool newFile = !File.Exists(path);

        var line = new StringBuilder();
        if (newFile)
            line.AppendLine("Label,Scene,AvgFPS,MinFPS,MaxFPS,FrameTimeMS,TextureMemMB,ReservedMemMB,DrawCalls,Batches,Triangles,Vertices");

        line.AppendLine(string.Join(",",
            label,
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().name,
            avg.ToString("F2"),
            min.ToString("F2"),
            max.ToString("F2"),
            (1000f / Mathf.Max(avg, 0.01f)).ToString("F2"),
            (Texture.currentTextureMemory / (1024f * 1024f)).ToString("F2"),
            (Profiler.GetTotalReservedMemoryLong() / (1024f * 1024f)).ToString("F2"),
            drawCalls, batches, tris, verts));

        File.AppendAllText(path, line.ToString());
        Debug.Log($"[PerformanceMonitor] Snapshot '{label}' saved to {path}\n{BuildReadout()}");
    }

    /// <summary>Convenience method for hooking to a button with no arguments.</summary>
    public void LogSnapshot() => LogSnapshot(snapshotLabel);

#if UNITY_EDITOR
    private void OnGUI()
    {
        if (!showEditorOverlay) return;

        var style = new GUIStyle(GUI.skin.label)
        {
            fontSize = 16,
            normal = { textColor = Color.white }
        };

        GUI.Box(new Rect(10, 10, 430, 150), GUIContent.none);
        GUI.Label(new Rect(20, 15, 420, 140), cachedReadout, style);
    }
#endif
}
