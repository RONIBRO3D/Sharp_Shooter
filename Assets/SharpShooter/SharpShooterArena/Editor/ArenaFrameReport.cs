using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Profiling;
using UnityEditorInternal;
using UnityEngine;

namespace SharpShooter.Arena.Editor
{
    // Read a stopped capture. No scene edits, runtime scripts or Profiler settings.
    internal static class ArenaFrameReport
    {
        private const string Title = "Sharp Shooter Frame Report";
        private const double BudgetMs = 1000.0 / 60;

        private struct Frame
        {
            public int Index;
            public float Cpu;
            public float Gpu;
            public long AllocatedBytes;
        }

        [MenuItem("Tools/Sharp Shooter/Copy Frame Report")]
        private static void Copy()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isPaused)
            {
                EditorUtility.DisplayDialog(Title, "Pause or exit Play Mode before reading the capture.", "OK");
                return;
            }

            try
            {
                int first = ProfilerDriver.firstFrameIndex;
                int last = ProfilerDriver.lastFrameIndex;
                var frames = ReadFrames(first, last);
                if (frames.Count == 0)
                {
                    EditorUtility.DisplayDialog(Title, "Open Window > Analysis > Profiler and load a capture with CPU Usage data. Then run Copy Frame Report again.", "OK");
                    return;
                }

                string report = BuildReport(frames, first, last, out string summary);
                if (first != ProfilerDriver.firstFrameIndex || last != ProfilerDriver.lastFrameIndex)
                {
                    EditorUtility.DisplayDialog(Title, "The recording changed during analysis. Stop recording and try again.", "OK");
                    return;
                }

                EditorGUIUtility.systemCopyBuffer = report;
                EditorUtility.DisplayDialog(Title, summary + "\n\nReport copied. Paste it into the chat with Ctrl+V.", "OK");
            }
            catch (Exception ex)
            {
                EditorUtility.DisplayDialog(Title, "Could not read the Profiler capture.\n\n" + ex.Message, "OK");
            }
        }

        private static List<Frame> ReadFrames(int first, int last)
        {
            var frames = new List<Frame>();
            if (first < 0 || last < first) return frames;
            for (int i = first; i <= last; i++)
            {
                using (var data = ProfilerDriver.GetRawFrameDataView(i, 0))
                {
                    if (!data.valid || !Measured(data.frameTimeMs)) continue;
                    int gc = data.GetMarkerId("GC Allocated In Frame");
                    frames.Add(new Frame
                    {
                        Index = i,
                        Cpu = data.frameTimeMs,
                        Gpu = data.frameGpuTimeMs,
                        AllocatedBytes = gc != FrameDataView.invalidMarkerId && data.HasCounterValue(gc)
                            ? data.GetCounterValueAsLong(gc) : -1
                    });
                }
            }
            return frames;
        }

        private static bool Measured(float ms) => ms > 0f && !float.IsInfinity(ms);
        private static string Ms(double value) => value.ToString("0.00", CultureInfo.InvariantCulture) + " ms";

        // Nearest rank. The input must be sorted from fastest to slowest.
        private static int Rank(int count, int percentile) => (int)Math.Ceiling(count * (percentile / 100.0)) - 1;

        private static string Stats(string kind, float[] times)
        {
            int n = times.Length;
            if (n == 0) return kind + " timing unavailable";
            return $"{kind} ({n})  P50 {Ms(times[Rank(n, 50)])}   P95 {Ms(times[Rank(n, 95)])}   " +
                   $"P99 {Ms(times[Rank(n, 99)])}   max {Ms(times[n - 1])}\n" +
                   $"Over 16.67 ms  {times.Count(t => t > BudgetMs)}/{n}   " +
                   $"Over 33.33 ms  {times.Count(t => t > 2 * BudgetMs)}/{n}";
        }

        private static string BuildReport(List<Frame> frames, int first, int last, out string summary)
        {
            frames.Sort((a, b) => a.Cpu.CompareTo(b.Cpu));
            float[] gpu = frames.Where(f => Measured(f.Gpu)).Select(f => f.Gpu).OrderBy(t => t).ToArray();
            summary = Stats("CPU", frames.Select(f => f.Cpu).ToArray()) + "\n" + Stats("GPU", gpu);
            var result = new StringBuilder();
            result.AppendLine($"{Title}  |  Unity {Application.unityVersion}  |  {frames.Count}/{last - first + 1} CPU frames");
            result.AppendLine(summary);
            result.AppendLine("Frame numbers start at 1 in the loaded range. Marker times are self time per thread and can include waits.");
            var seen = new HashSet<int>();
            for (int i = frames.Count - 1; i >= Math.Max(0, frames.Count - 3); i--)
                Describe(result, seen, frames[i], first, "CPU peak");
            Describe(result, seen, frames[Rank(frames.Count, 95)], first, "CPU P95");
            Describe(result, seen, frames[Rank(frames.Count, 50)], first, "CPU median");
            if (gpu.Length > 0)
                Describe(result, seen, frames.First(f => f.Gpu == gpu[gpu.Length - 1]), first, "GPU peak");
            var peakAllocation = frames.OrderByDescending(f => f.AllocatedBytes).First();
            if (peakAllocation.AllocatedBytes > 0)
                Describe(result, seen, peakAllocation, first, "Allocation peak");
            return result.ToString();
        }

        private static void Describe(StringBuilder output, HashSet<int> seen, Frame frame, int first, string label)
        {
            if (!seen.Add(frame.Index)) return;
            string gpu = Measured(frame.Gpu) ? Ms(frame.Gpu) : "unavailable";
            output.AppendLine();
            output.Append($"{label} #{frame.Index - first + 1}   CPU {Ms(frame.Cpu)}   GPU {gpu}");
            int renderIndex = -1;
            for (int i = 0; ; i++)
            {
                using (var data = ProfilerDriver.GetRawFrameDataView(frame.Index, i))
                {
                    if (!data.valid) break;
                    if (i == 0)
                    {
                        if (frame.AllocatedBytes >= 0) output.Append($"   {frame.AllocatedBytes} allocated bytes");
                        AddCounter(output, data, "Batches Count", "batches");
                        AddCounter(output, data, "Shadow Casters Count", "shadow casters");
                        continue;
                    }
                    string name = (data.threadName ?? "").Replace(" ", "");
                    if (name.StartsWith("RenderThread", StringComparison.OrdinalIgnoreCase) ||
                        name.StartsWith("GfxDeviceWorker", StringComparison.OrdinalIgnoreCase))
                    {
                        renderIndex = i;
                        break;
                    }
                }
            }
            output.AppendLine();
            AddThread(output, frame.Index, 0);
            if (renderIndex >= 0) AddThread(output, frame.Index, renderIndex);
            else output.AppendLine("Render thread unavailable");
        }

        private static void AddCounter(StringBuilder output, RawFrameDataView data, string name, string unit)
        {
            int id = data.GetMarkerId(name);
            if (id != FrameDataView.invalidMarkerId && data.HasCounterValue(id))
                output.Append($"   {data.GetCounterValueAsInt(id)} {unit}");
        }

        private static void AddThread(StringBuilder output, int frame, int thread)
        {
            using (var view = ProfilerDriver.GetHierarchyFrameDataView(frame, thread,
                       HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName,
                       HierarchyFrameDataView.columnDontSort, false))
            {
                if (!view.valid || view.sampleCount == 0)
                {
                    output.AppendLine($"Thread {thread} has no CPU samples");
                    return;
                }

                // Sum only each marker's own time. Adding all inclusive times would count children twice.
                var self = new Dictionary<string, double>(StringComparer.Ordinal);
                var stack = new Stack<int>();
                var children = new List<int>();
                stack.Push(view.GetRootItemID());
                while (stack.Count != 0)
                {
                    int parent = stack.Pop();
                    children.Clear();
                    view.GetItemChildren(parent, children);
                    foreach (int id in children)
                    {
                        if (view.HasItemChildren(id)) stack.Push(id);
                        double ms = view.GetItemColumnDataAsDouble(id, HierarchyFrameDataView.columnSelfTime);
                        if (!(ms > 0)) continue;
                        string name = view.GetItemName(id) ?? "(unnamed)";
                        self.TryGetValue(name, out double previous);
                        self[name] = previous + ms;
                    }
                }
                var top = self.OrderByDescending(p => p.Value).Take(4).Select(p => p.Key + " " + Ms(p.Value));
                output.AppendLine(view.threadName + "  |  " + (self.Count > 0 ? string.Join("  /  ", top) : "no timed markers"));
            }
        }
    }
}
