#if MEADOW_BENCH
// Frame-time capture for the Meadow scene. Compiled only when Tools/measure.ps1 builds the player.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

public sealed class MeadowBenchmark : MonoBehaviour {
 const float WarmupSeconds=10,SampleSeconds=30,BudgetMs=1000f/60;
 const int Capacity=600000;
 readonly float[] frame=new float[Capacity],cpu=new float[Capacity],gpu=new float[Capacity];
 readonly FrameTiming[] timing=new FrameTiming[1];
 readonly StringBuilder report=new();
 bool lostFocus;
 string path;

 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
 static void Spawn()=>new GameObject("Meadow benchmark").AddComponent<MeadowBenchmark>();

 void OnApplicationFocus(bool focused){if(!focused)lostFocus=true;}
 static string F(double v)=>v.ToString("0.00",CultureInfo.InvariantCulture);
 void Line(string s)=>report.AppendLine(s);

 IEnumerator Start(){
   Application.runInBackground=true;
   QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
   path=Argument("-benchOut")??Path.Combine(Application.persistentDataPath,"meadow-benchmark.txt");
   var cam=Camera.main;
   if(cam==null){Line("FAILED: no main camera");Finish(1);yield break;}

   Line("Meadow frame-time capture "+DateTime.Now.ToString("yyyy-MM-dd HH:mm",CultureInfo.InvariantCulture));
   Line("Commit: "+(Argument("-benchCommit")??"unknown"));
   Line($"Unity {Application.unityVersion}, {(Debug.isDebugBuild?"development":"release")} player");
   Line($"OS: {SystemInfo.operatingSystem}");
   Line($"Device: {SystemInfo.deviceModel}");
   Line($"CPU: {SystemInfo.processorType} ({SystemInfo.processorCount} threads), RAM {SystemInfo.systemMemorySize} MB");
   Line($"GPU: {SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsMemorySize} MB, {SystemInfo.graphicsDeviceType}, {SystemInfo.graphicsDeviceVersion}");
   Line($"Power: {SystemInfo.batteryStatus}");
   Line($"Quality: {QualitySettings.names[QualitySettings.GetQualityLevel()]}, v-sync off, uncapped");
   Line($"Display refresh: {F(Screen.currentResolution.refreshRateRatio.value)} Hz");
   Line($"Warm-up {WarmupSeconds} s, sample {SampleSeconds} s per row. Times in ms.");

   var native=new Vector2Int(Display.main.systemWidth,Display.main.systemHeight);
   var sizes=new List<Vector2Int>{new(1920,1080)};
   if(native!=sizes[0])sizes.Add(native);
   // The three saved review cameras from MeadowStudio.
   var views=new (string name,Vector3 pos,float pitch,float yaw,float fov)[]{
     ("main",new(0,1.70f,-4.66f),1.54f,1.2f,45),
     ("hero close-up",new(1.53f,1.05f,2.34f),4.8f,228,34),
     ("wide trail",new(-3.91f,2.13f,-3.59f),8.6f,29,49)};

   foreach(var size in sizes){
     Screen.SetResolution(size.x,size.y,FullScreenMode.FullScreenWindow);
     yield return new WaitForSecondsRealtime(2);
     Line("");
     Line($"Requested {size.x}x{size.y}, rendering {Screen.width}x{Screen.height}");
     foreach(var view in views){
       cam.transform.SetPositionAndRotation(view.pos,Quaternion.Euler(view.pitch,view.yaw,0));
       cam.fieldOfView=view.fov;
       yield return new WaitForSecondsRealtime(WarmupSeconds);
       lostFocus=!Application.isFocused;
       int n=0,nc=0,ng=0;
       yield return null;
       for(double end=Time.realtimeSinceStartupAsDouble+SampleSeconds;Time.realtimeSinceStartupAsDouble<end&&n<Capacity;){
         frame[n++]=Time.unscaledDeltaTime*1000;
         FrameTimingManager.CaptureFrameTimings();
         if(FrameTimingManager.GetLatestTimings(1,timing)>0){
           if(timing[0].cpuMainThreadFrameTime>0)cpu[nc++]=(float)timing[0].cpuMainThreadFrameTime;
           if(timing[0].gpuFrameTime>0)gpu[ng++]=(float)timing[0].gpuFrameTime;
         }
         yield return null;
       }
       Summarize(view.name,n,nc,ng);
     }
   }
   Line("");
   Line("Done");
   Finish(0);
 }

 void Summarize(string name,int n,int nc,int ng){
   if(n==0){Line($"- {name}: no frames");return;}
   double total=0;int over=0,stalls=0;
   for(int i=0;i<n;i++){total+=frame[i];if(frame[i]>BudgetMs)over++;if(frame[i]>50)stalls++;}
   Array.Sort(frame,0,n);
   Line($"- {name}: {n} frames, average {F(total/n)} ({F(1000*n/total)} FPS){(lostFocus?"  [WINDOW LOST FOCUS]":"")}");
   Line($"    frame: median {At(frame,n,.5)}, p95 {At(frame,n,.95)}, p99 {At(frame,n,.99)}, max {At(frame,n,1)}");
   Line($"    over 16.7: {over} ({F(100.0*over/n)}%), over 50: {stalls}");
   Line($"    CPU main thread: {Pair(cpu,nc)}");
   Line($"    GPU: {Pair(gpu,ng)}");
 }
 static string At(float[] sorted,int n,double q)=>F(sorted[Mathf.Clamp((int)Math.Ceiling(q*n)-1,0,n-1)]);
 static string Pair(float[] values,int n){
   if(n==0)return "not reported";
   Array.Sort(values,0,n);
   return $"median {At(values,n,.5)}, p99 {At(values,n,.99)}";
 }
 static string Argument(string key){
   var args=Environment.GetCommandLineArgs();
   int i=Array.IndexOf(args,key);
   return i>=0&&i+1<args.Length?args[i+1]:null;
 }
 void Finish(int code){
   File.WriteAllText(path,report.ToString());
   Application.Quit(code);
 }
}
#endif
