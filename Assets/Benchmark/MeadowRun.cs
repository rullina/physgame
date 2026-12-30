using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Meadow.Movement;
using UnityEngine;

namespace Meadow.Benchmark
{
    // Opt in from the editor or start a Windows player with -meadowCheck <new folder> <module> <round> <seconds>.
    // The shipping controls and the old static-camera benchmark do not enter this path.
    [DefaultExecutionOrder(1000)]
    public sealed partial class MeadowRun : MonoBehaviour
    {
        static string F(double value) => value.ToString("0.000", CultureInfo.InvariantCulture);
        readonly List<float> costs = new(90000);
        readonly List<string> results = new();
        string folder;
        int module, round, firstFrame, lostFocus, screenshot, errors;
        float elapsed, length, nextReport;
        double start, last;
        ExplorerRagdoll hero;
        Camera view;
        bool finished, paced, replayInterval;
        double playbackSeconds;
        int playbackFrames;
        int previousFrameRate;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void CommandLine()
        {
            if (Application.isEditor) return;
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-meadowCheck");
            if (i < 0 || args.Length < i + 5) return;
            Launch(args[i + 1], int.Parse(args[i + 2]), int.Parse(args[i + 3]), int.Parse(args[i + 4]));
        }

        public static string Launch(string directory, int stage, int pass, int seconds)
        {
            if (!Application.isPlaying || FindAnyObjectByType<MeadowRun>() != null)
                throw new InvalidOperationException("Start a single check in Play mode.");
            if (File.Exists(Path.Combine(directory, "run.txt")))
                throw new IOException("Use a new output folder.");
            Directory.CreateDirectory(directory);
            var run = new GameObject("Meadow playtest").AddComponent<MeadowRun>();
            run.folder = directory;
            run.module = stage;
            run.round = pass;
            run.length = Mathf.Max(5, seconds);
            return directory;
        }

        void Start()
        {
            hero = FindAnyObjectByType<ExplorerRagdoll>();
            view = Camera.main;
            if (!hero || !view) throw new InvalidOperationException("Meadow must be active.");
            if (Application.isEditor)
            {
                // Keep the Game view close to the intended play rate on a shared GPU.
                previousFrameRate = Application.targetFrameRate;
                Application.targetFrameRate = 60;
                paced = true;
            }
            else
            {
                Application.runInBackground = true;
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
            }
            Application.logMessageReceived += OnLog;
            results.Add($"UTC {DateTime.UtcNow:O} | Unity {Application.unityVersion} | {Application.platform} | dev {Debug.isDebugBuild}");
            results.Add($"{SystemInfo.processorType} | {SystemInfo.graphicsDeviceName} | {SystemInfo.graphicsDeviceType} | {Screen.width}x{Screen.height} | vsync {QualitySettings.vSyncCount}");
            results.Add($"Module {module} round {round}, requested {F(length)} active seconds");
            firstFrame = Time.frameCount;
            start = last = Time.realtimeSinceStartupAsDouble;
            BeginInput();
            if (module < 6 && hero.Grip && hero.Grip.Replay) hero.Grip.Replay.enabled = false;
            SaveProgress();
        }

        void OnLog(string message, string trace, LogType level)
        {
            if (level == LogType.Error || level == LogType.Assert || level == LogType.Exception) errors++;
        }

        void LateUpdate()
        {
            if (finished) return;
            double now = Time.realtimeSinceStartupAsDouble;
            float dt = (float)(now - last);
            last = now;
            // A blocked Editor must never turn a short test into a counted round.
            // A replay adds wall time. It must never eat any of the 312 s of live controls.
            if (replayInterval)
            {
                playbackSeconds += dt;
                playbackFrames++;
            }
            else
            {
                elapsed += Mathf.Min(.1f, dt);
                if (elapsed >= 10 && elapsed < length - 2) costs.Add(1000 * dt);
            }
            replayInterval = Watching;
            if (!Application.isFocused) lostFocus++;
            Observe(dt);
            if (elapsed > nextReport) SaveProgress();
            if (!Application.isEditor && screenshot == 0 && elapsed > 3) Capture("early");
            if (!Application.isEditor && screenshot == 1 && elapsed > length - 1) Capture("late");
            if (elapsed >= length) Finish();
        }

        void Capture(string label)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"{++screenshot:00}-{label}.png"));
        }

        void SaveProgress()
        {
            nextReport = elapsed + 5;
            string summary = $"{F(elapsed)} s | {Time.frameCount - firstFrame} frames | {hero.Feet:F2} | errors {errors}";
            File.WriteAllText(Path.Combine(folder, "live.txt"), summary);
        }

        void Finish()
        {
            finished = true;
            results.Add($"Active {F(elapsed)} s, wall {F(last - start)} s, frames {Time.frameCount - firstFrame}, unfocused frames {lostFocus}, errors {errors}");
            if (costs.Count > 0)
            {
                double total = 0;
                int over = 0, stalls = 0;
                foreach (float ms in costs)
                {
                    total += ms;
                    if (ms > 1000.0 / 60) over++;
                    if (ms > 50) stalls++;
                }
                costs.Sort();
                float At(float q) => costs[Mathf.Clamp(Mathf.CeilToInt(costs.Count * q) - 1, 0, costs.Count - 1)];
                results.Add($"Frames {costs.Count} in {F(total / 1000)} s | FPS {F(1000 * costs.Count / total)} | ms median {F(At(.5f))} p95 {F(At(.95f))} p99 {F(At(.99f))} max {F(At(1))} | over 16.67 {over}, over 50 {stalls}");
            }
            FinalResults();
            SaveProgress();
            File.WriteAllLines(Path.Combine(folder, "run.txt"), results);
            enabled = false;
            if (!Application.isEditor) Application.Quit(errors > 0 ? 1 : 0);
        }

        partial void BeginInput();
        partial void Observe(float dt);
        partial void FinalResults();
        partial void EndInput();

        void OnDisable()
        {
            if (paced) Application.targetFrameRate = previousFrameRate;
            Application.logMessageReceived -= OnLog;
            if (module < 6 && hero && hero.Grip && hero.Grip.Replay) hero.Grip.Replay.enabled = true;
            EndInput();
        }
    }
}
