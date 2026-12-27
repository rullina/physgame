#if PHYSGAME_TRIALS
#if TRIAL_CHECK
using System;
using System.Collections;
using System.IO;
using Meadow.Demo;
using Meadow.Movement;
using Meadow.Vehicle;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Physgame.Trials
{
    public sealed class DeckCheck : MonoBehaviour
    {
        Keyboard tester;
        TrialDeck deck;
        string folder, trial;
        int faults;
        void Mark(string msg, string _,LogType type){
            if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)faults++;
        }
        IEnumerator Start()
        {
            Application.runInBackground=true;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            Application.logMessageReceived+=Mark;
            Time.captureDeltaTime=.02f;
            deck=TrialDeck.Current;
            tester=InputSystem.AddDevice<Keyboard>();
            folder=TrialDeck.Arg("-proof");
            Directory.CreateDirectory(folder);
            if(TrialDeck.Arg("-perf")=="run"){yield return Benchmark();yield break;}
            yield return Frames(10);
            yield return Shot("menu");
            var only=TrialDeck.Arg("-cases");
            for(int i=0;i<TrialDeck.Pages.Length;i++){
                trial=TrialDeck.Pages[i].id;
                if(only.Length>0 && Array.IndexOf(only.Split(','),trial)<0) continue;
                int start=faults;
                Debug.Log("CHECK OPEN "+trial);
                deck.Open(i);
                yield return new WaitUntil(()=>!deck.busy);
                yield return Frames(35);
                Status("start");
                switch(trial){
                    case "landing":
                        yield return Hold(16,Key.G);yield return Hold(19);yield return Shot(trial);
                        yield return Frames(25);yield return Shot("hen");yield return Frames(64);
                        yield return Tap(Key.Digit1);yield return Frames(35);yield return Tap(Key.B);
                        yield return Hold(16,Key.G);yield return Hold(98);break;
                    case "delivery":
                        yield return Tap(Key.E);yield return Frames(8);yield return Tap(Key.K);
                        yield return Frames(46);yield return Shot(trial);yield return Frames(29);
                        yield return Hold(250,Key.Space);yield return Hold(5);yield return Shot("delivered");break;
                    case "post":
                        yield return Tap(Key.G);yield return Frames(85);yield return Tap(Key.R);
                        for(int n=0;n<5;n++)yield return Tap(Key.J);
                        yield return Tap(Key.G);yield return Frames(18);yield return Shot(trial);
                        yield return Frames(62);yield return Shot("posted");break;
                    case "rescue":
                        var patrol=UnityEngine.Object.FindFirstObjectByType<RescueTrial>();
                        yield return Hold(33,Key.E,Key.O);
                        yield return Hold(2,Key.E,Key.O,Key.U,Key.A);
                        for(int n=0;n<100&&!patrol.ReadyToRelease;n++)yield return Hold(1,Key.E,Key.O,Key.A);
                        yield return Hold(3,Key.E,Key.O,Key.A);yield return Shot(trial);
                        yield return Hold(14);yield return Shot("saved");yield return Frames(44);
                        Debug.Log("CHECK rescue points="+patrol.Score);break;
                    case "cargo":
                        yield return Tap(Key.E);
                        yield return Hold(42,Key.W);
                        yield return Shot(trial); Status("moving");
                        yield return Tap(Key.B);yield return Frames(13);yield return Shot("belt");break;
                    case "brake":
                        yield return Tap(Key.E);yield return Frames(8);yield return Tap(Key.J);yield return Frames(60);
                        Status("coasting");yield return Shot(trial);yield return Hold(146,Key.Space);
                        Status("stopped");yield return Shot("stopped");yield return Tap(Key.K);yield return Frames(28);Status("fast");break;
                    case "winter":
                        yield return Shot(trial);yield return Tap(Key.E);yield return Hold(62,Key.W);
                        Status("driving");yield return Shot("driving");break;
                    case "bounce":
                        yield return Hold(24,Key.G);yield return Hold(9);
                        Status("kick");yield return Shot(trial);yield return Tap(Key.B);yield return Tap(Key.E);yield return Frames(29);
                        Status("recall");yield return Shot("soft");break;
                    case "grip":
                    case "ik":
                        yield return Hold(39,Key.J);yield return Shot(trial);Status("lift");
                        yield return Hold(23,Key.J,Key.G);yield return Hold(11,Key.J);Status("throw");
                        yield return Tap(Key.M);yield return Hold(44,Key.J);Status("heavy");yield return Shot(trial+"30");break;
                    case "animator":
                        yield return Tap(Key.J);yield return Tap(Key.U);yield return Frames(13);
                        yield return Shot(trial);yield return Frames(105);yield return Shot("ra2late");
                        yield return Tap(Key.K);yield return Frames(20);yield return Tap(Key.G);yield return Frames(43);Status("ballistic");break;
                    case "puppet":
                        yield return Tap(Key.G);yield return Frames(21);yield return Shot(trial);
                        yield return Frames(132);yield return Shot("pmlate");
                        yield return Tap(Key.B);yield return Frames(31);yield return Tap(Key.G);yield return Frames(39);break;
                    case "replay":
                        yield return Tap(Key.G);yield return Frames(113);yield return Shot(trial);Status("replay");break;
                    case "partner":
                        yield return Hold(33,Key.E,Key.O);yield return Shot(trial);yield return Hold(26,Key.D,Key.J,Key.E,Key.O);
                        Status("pair");break;
                    case "tether":
                        yield return Hold(32,Key.LeftShift,Key.W,Key.J);yield return Hold(18,Key.LeftShift,Key.W);
                        yield return Hold(20,Key.LeftShift,Key.W,Key.A);yield return Shot(trial); Status("tow");break;
                    case "balance":
                        yield return Hold(65,Key.E,Key.A);yield return Shot(trial);Status("tow");break;
                    case "moon":
                        yield return Tap(Key.Space); yield return Frames(73); yield return Shot(trial);Status("flight");
                        yield return Frames(96);Status("landing");yield return Tap(Key.G);yield return Frames(24);yield return Tap(Key.Space);
                        yield return Frames(32);Status("earth");break;
                    case "network":
                        yield return Frames(10);yield return Shot(trial); break;
                    case "domino":
                        yield return Tap(Key.G);yield return Frames(60);yield return Shot(trial);Status("wave");
                        yield return Frames(110);yield return Shot("finale");yield return Tap(Key.B);yield return Tap(Key.J);yield return Tap(Key.G);yield return Frames(185);break;
                    case "obi":
                        yield return Hold(36,Key.D);yield return Shot(trial);yield return Hold(46,Key.A);
                        yield return Hold(34,Key.J);yield return Frames(35);yield return Tap(Key.R);yield return Frames(25);break;
                    case "nwh":
                        yield return Tap(Key.E);yield return Hold(65,Key.W);Status("accelerate");
                        yield return Hold(8);yield return Tap(Key.J);yield return Frames(63);
                        yield return Shot(trial);Status("brake");yield return Frames(255);Status("after");
                        yield return Tap(Key.K);yield return Tap(Key.J);yield return Frames(405);Status("snow-stop");
                        yield return Tap(Key.K);yield return Tap(Key.J);yield return Frames(724);Status("ice-stop");
                        yield return Tap(Key.B);yield return Tap(Key.J);yield return Frames(271);Status("native-stop");break;
                    case "snow":
                        yield return Tap(Key.E);yield return Hold(87,Key.W);yield return Shot(trial); Status("driving");break;
                    default:
                        yield return Tap(Key.G);yield return Frames(22);Status("kick");yield return Shot(trial);
                        if(trial=="wind"){yield return Tap(Key.B);yield return Frames(45);yield return Shot("gate");}
                        if(trial=="meadow"){
                            yield return Tap(Key.Q); yield return Frames(12);Status("flop");
                            yield return Frames(185);Status("recover");
                            yield return Tap(Key.Tab);yield return Tap(Key.C);yield return Tap(Key.X);yield return Tap(Key.Digit3);
                            yield return Hold(23,Key.D,Key.LeftShift);yield return Tap(Key.Space);
                            yield return Frames(54);Status("other");yield return Shot("steep");
                        }
                        break;
                }
                yield return Hold(4);yield return Tap(Key.F1);yield return new WaitUntil(()=>!deck.busy);
                Debug.Log("CHECK END "+trial+" errors="+(faults-start)+" menu="+deck.menu);
                if(!deck.menu) deck.Open(-1);
                yield return new WaitUntil(()=>!deck.busy);
            }
            Debug.Log("CHECK COMPLETE errors="+faults);
            Application.Quit(faults==0?0:1);
        }
        IEnumerator Benchmark()
        {
            Time.captureDeltaTime=0;
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=-1;
            string result=Path.Combine(folder,"timing.csv");
            var ci=System.Globalization.CultureInfo.InvariantCulture;
            File.WriteAllText(result,"mode,n,seconds,mean_fps,median_ms,p95_ms,p99_ms,max_ms,over_16ms67,over_50ms\n");
            Debug.Log("PERF "+SystemInfo.graphicsDeviceName+" "+SystemInfo.processorType+" "+SystemInfo.graphicsDeviceType);
            for(int i=0;i<TrialDeck.Pages.Length;i++){
                var id=TrialDeck.Pages[i].id;
                if(TrialDeck.Arg("-cases").Length>0 && Array.IndexOf(TrialDeck.Arg("-cases").Split(','),id)<0)continue;
                deck.Open(i);yield return new WaitUntil(()=>!deck.busy);
                if(TrialDeck.Pages[i].winter){yield return Frames(12); yield return Tap(Key.E);}
                var cam=Camera.main;
                var target=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
                cam.targetTexture=target;
                cam.enabled=false;
                var end=new WaitForEndOfFrame();
                var trace=new System.Collections.Generic.List<double>(4096);
                double start=Time.realtimeSinceStartupAsDouble;
                double prev=start;
                while(Time.realtimeSinceStartupAsDouble-start<8){
                    double sec=Time.realtimeSinceStartupAsDouble-start;
                    if(id=="cargo"||id=="winter")InputSystem.QueueStateEvent(tester,new KeyboardState(sec<5?Key.W:Key.S));
                    else if(id=="ik"||id=="grip")InputSystem.QueueStateEvent(tester,new KeyboardState(Key.J));
                    else if(id=="partner")InputSystem.QueueStateEvent(tester,new KeyboardState(Key.E,Key.O));
                    else if(id=="bounce"||id=="puppet"||id=="replay"||id=="wind")
                        InputSystem.QueueStateEvent(tester,new KeyboardState(sec<2.1 || sec>2.4 ? new Key[0] : new[]{Key.G}));
                    yield return end;
                    cam.Render();
                    double now=Time.realtimeSinceStartupAsDouble;
                    if(prev-start>=2)trace.Add(1000*(now-prev));
                    prev=now;
                    yield return null;
                }
                var previous=RenderTexture.active;
                RenderTexture.active=target;
                var tex=new Texture2D(8,8,TextureFormat.RGB24,false);
                tex.ReadPixels(new Rect(920,540,8,8),0,0); tex.Apply();
                var sample=tex.GetPixel(4,4);
                Destroy(tex);RenderTexture.active=previous;
                cam.targetTexture=null;cam.enabled=true;target.Release();Destroy(target);
                yield return Hold(3);
                double duration=0;
                int slow=0,stall=0;
                var csv=new System.Text.StringBuilder("frame,ms\n");
                for(int k=0;k<trace.Count;k++){
                    double t=trace[k];duration+=t;
                    if(t>1000.0/60)slow++;if(t>50)stall++;
                    csv.Append(k).Append(',').Append(t.ToString("F4",ci)).Append('\n');
                }
                File.WriteAllText(Path.Combine(folder,id+".csv"),csv.ToString());
                trace.Sort();
                int n=trace.Count;
                if(n==0){Debug.LogError("No samples "+id);continue;}
                double Q(double q)=>trace[(int)Math.Ceiling(q*n)-1];
                string row=string.Format(ci,"{0},{1},{2:F3},{3:F1},{4:F2},{5:F2},{6:F2},{7:F2},{8},{9}",id,n,duration/1000,n*1000/duration,Q(.5),Q(.95),Q(.99),Q(1),slow,stall);
                File.AppendAllText(result,row+"\n");
                Debug.Log("PERF "+row+" sample="+sample);
            }
            Application.Quit(faults==0?0:1);
        }
        void Status(string label)
        {
            var hero=GameObject.Find("Explorer")?.GetComponent<ExplorerRagdoll>();
            var demo=FindAnyObjectByType<BoxDemo>();var car=FindAnyObjectByType<TruckController>();
            var ball=GameObject.Find("Meadow ball")?.GetComponent<Rigidbody>();
            string line=hero?$"{hero.Look} {hero.Profile.Name} limp={hero.Limp} rising={hero.Rising} at {hero.Feet:F2}":"no native explorer";
            if(demo && demo.Box)line+=$" box {demo.Box.mass}kg at {demo.Box.position:F2} v={demo.Box.linearVelocity:F2}";
            if(car)line+=$" driving={!car.ExternalControl} at {car.Body.position:F2} v={car.Body.linearVelocity:F2} wheels={car.GroundedWheels}";
            if(ball)line+=$" bounce={ball.GetComponent<Collider>().sharedMaterial.bounciness} at {ball.position:F2} v={ball.linearVelocity:F2}";
            Debug.Log($"CHECK {trial} {label} {line}");
        }
        IEnumerator Shot(string id)
        {
            var camera=Camera.main;
            if(!camera) yield break;
            var target=new RenderTexture(1440,900,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var old=camera.targetTexture;
            yield return new WaitForEndOfFrame();
            camera.targetTexture=target;
            camera.Render();
            var prev=RenderTexture.active;
            RenderTexture.active=target;
            var tex=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
            tex.Apply(false);
            Debug.Log($"CHECK SHOT {id} cam={camera.name} at {camera.transform.position:F1} pixel={tex.GetPixel(820,450)}");
            RenderTexture.active=prev;
            camera.targetTexture=old;
            target.Release();Destroy(target);
            if(tex){
                File.WriteAllBytes(Path.Combine(folder,id+".jpg"),tex.EncodeToJPG(93));
                Destroy(tex);
            }else Debug.LogError("No frame for "+id);
        }
        IEnumerator Frames(int n){while(n-->0)yield return null;}
        IEnumerator Hold(int n,params Key[] keys){
            while(n-->0){ InputSystem.QueueStateEvent(tester,new KeyboardState(keys));yield return null; }
        }
        IEnumerator Tap(Key key){yield return Hold(2,key);yield return Hold(2);}
    }
}
#endif

#endif
