using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class TrialBuild
{
    static void Perform(string[] scenes, string[] defines)
    {
        string[] args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-buildOutput");
        if (i < 0 || i + 1 >= args.Length) throw new ArgumentException("Pass an output executable.");
        string output = Path.GetFullPath(args[i + 1]);
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = scenes,
            locationPathName = output,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
            extraScriptingDefines = defines
        });
        var s = report.summary;
        Debug.Log($"Local trial result {s.result}, errors {s.totalErrors}, warnings {s.totalWarnings}, bytes {s.totalSize}");
        if (s.result != BuildResult.Succeeded || s.totalErrors != 0 || !File.Exists(output))
            throw new Exception("Failed to build " + output);
    }
    const string Snow = "Assets/Scenes/Winter.unity";
    const string Grass = "Assets/Scenes/Meadow.unity";
    public static void Winter() => Perform(new[] {Snow}, Array.Empty<string>());
    public static void Studio() => Perform(new[] {Grass, Snow}, Flags(false));
    public static void Check() => Perform(new[] {Grass, Snow}, Flags(true));

    static string[] Flags(bool check)
    {
        var result = new System.Collections.Generic.List<string> {
            "PHYSGAME_TRIALS", "HAS_PARTNER", "HAS_DUO", "HAS_DOMINO", "PHYS_SNOW"
        };
        if (check) result.Add("TRIAL_CHECK");
        var args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-trialPlugins");
        if (i >= 0 && i+1 < args.Length)
        {
            var allowed = new[] {"FIK", "RA", "PM", "FEEL", "ALINE", "OBI", "NWH"};
            foreach (var key in args[i+1].ToUpperInvariant().Split(','))
            {
                if (Array.IndexOf(allowed, key) < 0) throw new ArgumentException("Unknown trial plugin " + key);
                result.Add("PHYS_" + key);
            }
        }
        return result.ToArray();
    }
}
