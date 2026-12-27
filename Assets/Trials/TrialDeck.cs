#if PHYSGAME_TRIALS
using System;
using System.Collections;
using System.IO;
using Meadow.Movement;
using Meadow.Ui;
using Meadow.Winter;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Physgame.Trials
{
    // Every experiment starts from a freshly loaded Meadow or Winter scene.
    [DefaultExecutionOrder(-800)]
    public sealed class TrialDeck : MonoBehaviour
    {
        public sealed class Page
        {
            public readonly string id, title, keys, zone;
            public readonly bool winter;
            public Texture2D image;
            public Page(string id, string title, string keys, string zone, bool winter=false)
            { this.id=id; this.title=title; this.keys=keys; this.zone=zone; this.winter=winter; }
        }
        public static readonly Page[] Pages = {
            new Page("bounce", "Bounce", "Hold G to kick  /  B changes bounce", "PLAY"),
            new Page("cargo", "Snowman Express", "E to drive  /  B straps your passenger", "PLAY",true),
            new Page("wind", "Crosswind", "G to kick  /  B cuts the wind", "PLAY"),
            new Page("brake", "Bridge stop", "E to drive  /  J or K  /  Space to brake", "PLAY",true),
            new Page("grip", "Heavy lifting", "Hold J  /  release G to throw  /  M mass", "HANDS"),
#if PHYS_FIK
            new Page("ik", "Final IK", "Hold J  /  K compares poses", "HANDS"),
#endif
#if PHYS_PM
            new Page("puppet", "PuppetMaster", "G kicks the crate  /  B changes support", "BALANCE"),
#endif
#if PHYS_RA
            new Page("animator", "Ragdoll Animator 2", "U to push  /  J force  /  K to reset", "BALANCE"),
#endif
            new Page("replay", "At the apex", "G to kick  /  P replays your last shot", "REPLAY"),
#if HAS_PARTNER
            new Page("partner", "Two explorers", "Two players  /  one keyboard", "CO-OP"),
#endif
            new Page("tether", "Duck run", "J reels in  /  K pays out", "TOW"),
            new Page("balance", "Duck crossing", "Hold E and walk to tow a duck", "LEVER"),
            new Page("moon", "Moonrise", "Space to launch  /  G for Earth", "ORBIT"),
#if HAS_DOMINO
            new Page("domino", "Domino rally", "G throws the crate  /  B widens gap", "CHAIN"),
#endif
#if HAS_DUO
            new Page("network", "Network co-op", "Host or join another explorer", "CO-OP"),
#endif
#if PHYS_OBI
            new Page("obi", "Bell swing", "A / D move hook  /  J / K reel", "OBI"),
#endif
#if PHYS_NWH
            new Page("nwh", "NWH test drive", "E drive  /  J stop  /  K change tyres", "DRIVE",true),
#endif
#if PHYS_SNOW
            new Page("snow", "Snow tracks", "E to drive  /  watch the wheel tracks", "WINTER",true),
#endif
            new Page("meadow", "Meadow", "E to push  /  G to kick  /  V vectors", "ORIGINAL"),
            new Page("winter", "Winter pass", "E gets in or out  /  1–5 jump to a stop", "ORIGINAL",true),
            new Page("landing", "Double Yolk", "Hold G to hit both nests   /   B changes bounce", "KICK"),
            new Page("delivery", "Snowman delivery", "E drive   /   K launch   /   Space brake   /   B belt", "DRIVE",true),
            new Page("post", "Air Mail", "J / K aim   /   U / I lift   /   G kick through the slot", "WIND"),
            new Page("rescue", "Flop Patrol", "Hold E + O   /   U flop   /   A tow   /   Release in ring", "CO-OP")
        };
        public static TrialDeck Current;
        static int StartOfAdventures => Pages.Length-4;
        bool Adventures => selected>=StartOfAdventures;
        int Columns => Adventures?2:(StartOfAdventures>16?5:4);
        public int selected=StartOfAdventures, active=-1;
        public bool menu=true, busy;
        float initialFixed;
        string atlas;
        static readonly Color Navy=new Color32(13,28,40,255), Ink=new Color32(24,45,59,255);
        static readonly Color Amber=new Color32(255,191,82,255), Mint=new Color32(111,229,198,255);
        static readonly Color White=new Color32(245,244,232,255), Slate=new Color32(171,195,201,255);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Current) return;
            var go=new GameObject("Physgame");
            DontDestroyOnLoad(go);
            Current=go.AddComponent<TrialDeck>();
        }
        public static string Arg(string key)
        {
            var args=Environment.GetCommandLineArgs();
            int i=Array.IndexOf(args,key);
            return i>=0 && i+1<args.Length ? args[i+1] : "";
        }
        void Start()
        {
            // The offline atlas sits next to the player folder in a local bundle.
            var pathToAtlas=Path.GetFullPath(Path.Combine(Application.dataPath,"..","..","Physgame Atlas.html"));
            if(File.Exists(pathToAtlas)) atlas=new Uri(pathToAtlas).AbsoluteUri;
            initialFixed=Time.fixedDeltaTime;
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            Application.targetFrameRate=90;
            foreach (var p in Pages){
                string path=Path.Combine(Application.streamingAssetsPath,"Deck",p.id+".jpg");
                if (!File.Exists(path)) continue;
                p.image=new Texture2D(2,2,TextureFormat.RGB24,false);
                ImageConversion.LoadImage(p.image,File.ReadAllBytes(path),true);
            }
            int requested=Array.FindIndex(Pages,p=>p.id==Arg("-trial"));
            if(requested>=0) Open(requested);
#if TRIAL_CHECK
            if (Arg("-proof").Length>0) gameObject.AddComponent<DeckCheck>();
#endif
        }
        public void Open(int index)
        {
            if (busy || index>=Pages.Length || index< -1) return;
            StartCoroutine(Switch(index));
        }
        IEnumerator Switch(int i)
        {
            busy=true; menu=false;
            Time.timeScale=1; Time.fixedDeltaTime=initialFixed;
            Cursor.lockState=CursorLockMode.None; Cursor.visible=true;
            if(i>=0) selected=i;
            active=i;
            var scene=i>=0 && Pages[i].winter?"Winter":"Meadow";
            yield return SceneManager.LoadSceneAsync(scene,LoadSceneMode.Single);
            if(i<0){menu=true;busy=false;yield break;}
            if(Pages[i].winter) WinterExplore.Boot(); else MeadowMovementTest.Boot();
            yield return null; yield return null;
            var trial=new GameObject("Trial "+Pages[i].id);
            switch(Pages[i].id){
                case "landing": trial.AddComponent<LandingTrial>();break;
                case "post": trial.AddComponent<PostTrial>();break;
                case "delivery": trial.AddComponent<DeliveryTrial>();break;
                case "rescue": trial.AddComponent<PartnerTrial>();trial.AddComponent<RescueTrial>();break;
                case "bounce": trial.AddComponent<BounceTrial>();
#if PHYS_FEEL
                    trial.AddComponent<FeelTrial>();
#endif
                    break;
                case "wind": trial.AddComponent<WindTrial>();
#if PHYS_ALINE
                    trial.AddComponent<VectorTrial>();
#endif
                    break;
                case "cargo": trial.AddComponent<CargoTrial>();break;
                case "brake": trial.AddComponent<BrakingTrial>();break;
                case "grip": trial.AddComponent<GripTrial>();break;
                case "ik":
                    var grip=trial.AddComponent<GripTrial>();
#if PHYS_FIK
                    grip.SetFinalIK(true);
#endif
                    break;
#if PHYS_PM
                case "puppet": trial.AddComponent<PuppetTrial>();break;
#endif
#if PHYS_RA
                case "animator": trial.AddComponent<AnimatorTrial>();break;
#endif
#if HAS_PARTNER
                case "partner": trial.AddComponent<PartnerTrial>();break;
#endif
                case "replay": trial.AddComponent<ReplayTrial>();break;
                case "tether": trial.AddComponent<TetherTrial>();break;
                case "balance": trial.AddComponent<BalanceTrial>();break;
                case "moon": trial.AddComponent<MoonTrial>();break;
#if HAS_DOMINO
                case "domino": trial.AddComponent<DominoTrial>();break;
#endif
#if HAS_DUO
                case "network": trial.AddComponent<DuoLink>();break;
#endif
#if PHYS_OBI
                case "obi": trial.AddComponent<ObiTrial>();break;
#endif
#if PHYS_NWH
                case "nwh": trial.AddComponent<NwhTrial>();break;
#endif
#if PHYS_SNOW
                case "snow": trial.AddComponent<SnowTrial>();break;
#endif
            }
            yield return null;
            busy=false;
        }
        void Update()
        {
            var k=Keyboard.current;
            if(k==null || busy) return;
            if(!menu){ if(k.f1Key.wasPressedThisFrame) Open(-1);return; }
            if(k.escapeKey.wasPressedThisFrame) {Application.Quit();return;}
            int d=(k.leftArrowKey.wasPressedThisFrame?-1:0)+(k.rightArrowKey.wasPressedThisFrame?1:0)
                +(k.upArrowKey.wasPressedThisFrame?-Columns:0)+(k.downArrowKey.wasPressedThisFrame?Columns:0);
            int first=Adventures?StartOfAdventures:0,count=Adventures?4:StartOfAdventures;
            selected=first+(selected-first+d+count)%count;
            if(k.tabKey.wasPressedThisFrame) selected=Adventures?0:StartOfAdventures;
            if(k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) Open(selected);
        }

        void OnGUI()
        {
            GUI.depth=-30000;
            if(!menu && !busy){
                var rect=new Rect(Screen.width-97,Screen.height-32,89,24);
                MeadowUi.Fill(rect,new Color(.035f,.08f,.115f,.85f));
                MeadowUi.Text(rect,"F1    Trials",15,White,TextAnchor.MiddleCenter);
                return;
            }
            MeadowUi.Fill(new Rect(0,0,Screen.width,Screen.height),Navy);
            var save=GUI.matrix;
            float s=Mathf.Min(Screen.width/1440f,Screen.height/900f);
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1440*s)/2,(Screen.height-900*s)/2,0),Quaternion.identity,Vector3.one*s);
            GUI.skin.font=MeadowUi.Body;
            if(busy){
                MeadowUi.Head(new Rect(0,410,1440,76),active>=0?Pages[active].title:"Physgame",48,White,TextAnchor.MiddleCenter);
                GUI.matrix=save;return;
            }
            MeadowUi.Head(new Rect(42,14,950,64),"PHYSGAME",54,White);
            MeadowUi.Text(new Rect(330,34,530,33),"Arrows to choose   /   Enter to play",22,Slate);
            for(int tab=0;tab<2;tab++){
                var area=new Rect(876+264*tab,22,250,48);
                bool chosen=Adventures==(tab==0);
                MeadowUi.Fill(area,chosen?Mint:Ink);
                MeadowUi.Head(area,tab==0?"4   ADVENTURES":StartOfAdventures+"   TRIALS",22,chosen?Navy:White,TextAnchor.MiddleCenter);
                if(GUI.Button(area,GUIContent.none,GUIStyle.none)&&!chosen)selected=tab==0?StartOfAdventures:0;
            }
            int first=Adventures?StartOfAdventures:0,last=Adventures?Pages.Length:StartOfAdventures;
            float height=Adventures?352:168,photo=Adventures?256:104;
            for(int i=first;i<last;i++){
                Page p=Pages[i];
                float step=1368f/Columns, width=step-16;
                float x=44+step*((i-first)%Columns),y=92+(height+16)*((i-first)/Columns);
                var r=new Rect(x,y,width,height);
                bool over=r.Contains(Event.current.mousePosition);
                if(over&&Event.current.type==EventType.MouseMove) selected=i;
                bool sel=i==selected||over;
                MeadowUi.Fill(new Rect(x-2,y-2,width+4,height+4),sel?Amber:Ink);
                MeadowUi.Fill(r,sel?new Color32(43,66,75,255):Ink);
                var pic=new Rect(x,y,width,photo);
                if(p.image) GUI.DrawTexture(pic,p.image,ScaleMode.ScaleAndCrop);
                else MeadowUi.Fill(pic,p.winter?new Color(.2f,.39f,.55f):new Color(.17f,.4f,.33f));
                MeadowUi.Fill(new Rect(x,y,116,30),Navy);
                MeadowUi.Head(new Rect(x+9,y+3,120,24),$"{i+1:00}   {p.zone}",17,sel?Amber:Mint);
                MeadowUi.Head(new Rect(x+10,y+photo,width-13,Adventures?53:35),p.title,Adventures?34:25,White);
                MeadowUi.Text(new Rect(x+11,y+photo+(Adventures?53:33),width-15,Adventures?32:25),p.keys,Adventures?21:(Columns==5?14:16),Slate);
                if (GUI.Button(r,GUIContent.none,GUIStyle.none)){Open(i);break;}
            }
            MeadowUi.Text(new Rect(44,845,1185,38),"Tab    Switch page       /       WASD    Move       /       R    Reset       /       F1    Menu",20,Slate);
            if(atlas!=null){
                var map=new Rect(969,831,255,49);
                MeadowUi.Fill(map,map.Contains(Event.current.mousePosition)?Amber:Mint);
                MeadowUi.Head(map,"ATLAS   /   REPORTS",21,Navy,TextAnchor.MiddleCenter);
                if(GUI.Button(map,GUIContent.none,GUIStyle.none))Application.OpenURL(atlas);
            }
            var close=new Rect(1244,831,149,49);
            MeadowUi.Fill(close,close.Contains(Event.current.mousePosition)?new Color(.25f,.3f,.35f):Ink);
            MeadowUi.Head(close,"ESC    EXIT",20,White,TextAnchor.MiddleCenter);
            if(GUI.Button(close,GUIContent.none,GUIStyle.none))Application.Quit();
            GUI.matrix=save;
        }
    }
}

#endif
