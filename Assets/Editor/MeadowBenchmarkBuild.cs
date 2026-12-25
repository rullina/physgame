using UnityEditor;
using UnityEditor.Build.Reporting;

public static class MeadowBenchmarkBuild {
 // Batch-mode entry point used by Tools/measure.ps1.
 public static void Build(){
   bool stats=PlayerSettings.enableFrameTimingStats;
   PlayerSettings.enableFrameTimingStats=true;
   BuildReport report;
   try{
     report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
       scenes=new[]{"Assets/Scenes/Meadow.unity"},
       locationPathName="Builds/Benchmark/PhysicsMeadow.exe",
       target=BuildTarget.StandaloneWindows64,
       options=BuildOptions.None,
       extraScriptingDefines=new[]{"MEADOW_BENCH"}
     });
   }finally{PlayerSettings.enableFrameTimingStats=stats;}
   EditorApplication.Exit(report.summary.result==BuildResult.Succeeded?0:1);
 }
}
