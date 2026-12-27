#if PHYSGAME_TRIALS
#if PHYS_OBI
using System.Collections.Generic;
using Meadow.Demo;
using Meadow.Movement;
using Meadow.Ui;
using Obi;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Physgame.Trials
{
    // Drive only the hook. The free end and every point on the cord come from Obi.
    [DefaultExecutionOrder(150)]
    public sealed class ObiTrial : MonoBehaviour
    {
        const float Line = 2.38f, Beam = 3.61f, Radius = .46f;
        const int Steel = 0x193D53, Teal = 0x197D82, Mint = 0x51E1BC, Red = 0xE74C32;
        const int Amber = 0xFFAC21, Cream = 0xFFF1C3, Wood = 0xB16A39, Lime = 0xD5F857;
        const int Sides = 8;
        static readonly Vector3[] bullseyes = {
            new Vector3(-1.49f, 1.44f), new Vector3(1.49f, 1.44f), new Vector3(0, 2.35f)
        };
        static readonly Vector3 Head = new Vector3(0, Beam, 0);
        readonly Transform[] signs = new Transform[3];
        readonly MeshFilter[] markers = new MeshFilter[3];
        readonly float[] struck = new float[3];
        readonly List<Mesh> generated = new List<Mesh>();
        Material lightPaint;
        Mesh clear, waiting;
        Vector3[] points;
        ObiRope rope;
        ObiSolver solver;
        ObiRopeBlueprint plan;
        Transform carriage, bell;
        ExplorerRagdoll hero;
        float steer, reel, length, elapsed, lastCross;
        bool reset, help = true, loaded;
        Vector3 previous;
        int score;
        public int Hits => score;
        public float Length => length;
        public Vector3 End => previous;

        void Start()
        {
            var movement = FindAnyObjectByType<MeadowMovementTest>();
            hero = FindAnyObjectByType<ExplorerRagdoll>();
            var demo = FindAnyObjectByType<BoxDemo>();
            var orbit = FindAnyObjectByType<OrbitCamera>();
            var ground = GameObject.Find("Pasture")?.GetComponent<Collider>();
            if (!movement || !hero || !demo || !orbit || !ground) {
                Debug.LogError("[Bell] Meadow startup incomplete");
                enabled = false;
                return;
            }
            Vector3 Ground(float x, float z) =>
                ground.Raycast(new Ray(new Vector3(x, 20, z), Vector3.down), out var hit, 40)
                    ? hit.point : new Vector3(x, 0, z);
            movement.enabled = false;
            demo.gameObject.SetActive(false);
            lightPaint = ground.GetComponent<MeshRenderer>().sharedMaterial;
            transform.position = Ground(0, .5f);
            hero.Wish = Vector3.zero;
            hero.Teleport(Ground(-2.28f, -.67f), 65);
            orbit.Subject = Child("Bell tower focus", transform, new Vector3(2.28f, 0, .05f));
            orbit.AutoFollow = false;
            orbit.Snap(0, 4);
            orbit.Distance = 6.05f;
            BuildTower();
            BuildLine();
            Retry();
        }

        void BuildLine()
        {
            var rig = Child("Bell solver", transform, Head).gameObject;
            rig.SetActive(false);
            solver = rig.AddComponent<ObiSolver>();
            solver.synchronization = ObiSolver.Synchronization.SynchronousFixed;
            solver.substeps = 5;
            solver.distanceConstraintParameters.iterations = 3;
            solver.simulateWhenInvisible = true;
            solver.parameters.damping = .08f;
            solver.parameters.sleepThreshold = .00001f;
            solver.particleCollisionConstraintParameters.enabled = false;
            solver.collisionConstraintParameters.enabled = false;
            solver.OnSimulationStart += Drive;
            solver.OnSimulationEnd += Sample;
            rig.SetActive(true);

            plan = ScriptableObject.CreateInstance<ObiRopeBlueprint>();
            plan.name = "Bell cord";
            plan.thickness = .047f;
            plan.resolution = .29f;
            plan.pooledParticles = 0;
            var tilt = Quaternion.Euler(0, 0, -16) * Vector3.down;
            var tangent = tilt * (Line / 3);
            int filter = ObiUtils.MakeFilter(0, 0);
            plan.path.AddControlPoint(Vector3.zero, -tangent, tangent, Vector3.forward,
                .08f, .08f, 1, filter, Color.white, "Hook");
            plan.path.AddControlPoint(tilt * Line, -tangent, tangent, Vector3.forward,
                .08f, .08f, 1, filter, Color.white, "Bell");
            plan.path.FlushEvents();
            plan.GenerateImmediate();
            plan.invMasses[plan.activeParticleCount - 1] = 1 / .82f;

            var actor = new GameObject("Weighted rope");
            rope = actor.AddComponent<ObiRope>();
            rope.bendConstraintsEnabled = false;
            rope.ropeBlueprint = plan;
            var tie = actor.AddComponent<ObiParticleAttachment>();
            tie.target = carriage;
            tie.particleGroup = plan.groups[0];
            actor.transform.SetParent(rig.transform, false);
            points = new Vector3[plan.activeParticleCount];
            BuildCord();
        }

        void Update()
        {
            var keys = Keyboard.current;
            if (keys == null) return;
            steer = (keys.dKey.isPressed ? 1 : 0) - (keys.aKey.isPressed ? 1 : 0);
            reel = (keys.kKey.isPressed ? 1 : 0) - (keys.jKey.isPressed ? 1 : 0);
            if (keys.rKey.wasPressedThisFrame) reset = true;
            if (keys.hKey.wasPressedThisFrame) help = !help;
            if (keys.spaceKey.wasPressedThisFrame) hero.RequestJump();
        }

        void Retry()
        {
            carriage.localPosition = Head;
            length = Line;
            score = 0;
            elapsed = lastCross = 0;
            reset = false;
            rope.stretchingScale = 1;
            if (rope.isLoaded) rope.ResetParticles();
            for (int i = 0; i < points.Length; i++) points[i] = plan.positions[i] + Head;
            previous = points[points.Length - 1];
            for (int i = 0; i < signs.Length; i++) {
                struck[i] = -1;
                markers[i].sharedMesh = waiting;
            }
        }

        Transform Child(string title, Transform owner, Vector3 p)
        {
            var t=new GameObject(title).transform;
            t.SetParent(owner,false); t.localPosition=p;
            return t;
        }
        Mesh Paint(Mesh original,int rgb)
        {
            var m=Instantiate(original);
            var colors=new Color32[m.vertexCount];
            Color32 c = new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            for(int i=0;i<colors.Length;i++)colors[i]=c;
            m.colors32=colors;generated.Add(m);return m;
        }
        Transform Part(string title, PrimitiveType shape, Transform parent,Vector3 p, Vector3 scale,int color)
        {
            var go=GameObject.CreatePrimitive(shape);
            go.name=title;
            var t=go.transform;t.SetParent(parent,false);t.localPosition=p;t.localScale=scale;
            Destroy(go.GetComponent<Collider>());
            var f=go.GetComponent<MeshFilter>();
            f.sharedMesh=Paint(f.sharedMesh,color);
            go.GetComponent<Renderer>().sharedMaterial=lightPaint;
            return t;
        }
        Transform[] links;
        void BuildTower()
        {
            carriage=Part("Hook",PrimitiveType.Cube,transform,Head,new Vector3(.45f,.32f,.43f),Red);
            for(int i=-1;i<=1;i+=2)Part("Timber",PrimitiveType.Cube,transform,new Vector3(i*2.6f,1.85f,.34f),new Vector3(.19f,3.7f,.22f),Wood);
            Part("Beam",PrimitiveType.Cube,transform,new Vector3(0,Beam,.31f),new Vector3(5.6f,.18f,.25f),Steel);
            for(int i=0;i<3;i++){
                signs[i]=Part("Goal",PrimitiveType.Sphere,transform,bullseyes[i]+Vector3.forward*.56f,new Vector3(.91f,.91f,.16f),Teal);
                markers[i]=signs[i].GetComponent<MeshFilter>();
            }
            waiting=markers[0].sharedMesh;
            clear=Paint(waiting,Lime);
            bell=Part("Brass",PrimitiveType.Sphere,transform,Vector3.zero,Vector3.one*.46f,Amber);
            Part("Rim",PrimitiveType.Cylinder,bell,Vector3.down*.27f,new Vector3(1.18f,.11f,1.18f),Red);
        }
        void BuildCord()
        {
            links=new Transform[points.Length-1];
            for(int i=0;i<links.Length;i++)links[i]=Part("Twine",PrimitiveType.Cylinder,transform,Head,Vector3.one*.06f,i%2==0?Steel:Cream);
        }
        void Drive(ObiSolver s,float dt,float step)
        {
            if(!rope || !rope.isLoaded)return;
            if(reset)Retry();
            carriage.localPosition=Head+Vector3.right*Mathf.Clamp(carriage.localPosition.x+steer*dt*2.6f,-2,2);
            float next=Mathf.Clamp(length+reel*dt,1.14f,2.75f);
            if(next!=length){length=next;rope.stretchingScale=length/Line;}
        }
        void Sample(ObiSolver s,float dt,float step)
        {
            if(!rope || !rope.isLoaded || points==null || rope.solverIndices.count<points.Length)return;
            for(int i=0;i<points.Length;i++)points[i]=Head+(Vector3)s.positions[rope.solverIndices[i]];
            var v=points[points.Length-1];
            elapsed+=dt;
            if(!loaded || elapsed>lastCross+.5f){
#if TRIAL_CHECK
                Debug.Log($"[Bell] particles={points.Length} end={v:F2} length={length:F2} hits={score}");
#endif
                lastCross=elapsed;loaded=true;
            }
            for(int i=0;i<3;i++)if(struck[i]<0 && Vector3.Distance(v,bullseyes[i])<Radius){
                markers[i].sharedMesh=clear;struck[i]=elapsed;score++;
            }
            previous=v;
        }
        void LateUpdate()
        {
            if(links==null)return;
            bell.localPosition=previous;
            for(int i=0;i<links.Length;i++){
                var delta=points[i+1]-points[i];
                links[i].localPosition=points[i]+delta*.5f;
                if(delta.sqrMagnitude>1e-8f)links[i].localRotation=Quaternion.FromToRotation(Vector3.up,delta);
                links[i].localScale=new Vector3(.063f,delta.magnitude*.51f,.063f);
            }
        }
        void OnGUI()
        {
            if(!help)return;
            var r=new Rect(16,16,410,84);
            MeadowUi.Plate(r);
            MeadowUi.Head(new Rect(30,22,380,32),$"BELL SWING     {score} / 3      {length:F2} m",22,MeadowUi.Amber);
            MeadowUi.Text(new Rect(30,57,370,28),"A D  move hook     J K  reel     R  retry     H  hide",16,MeadowUi.Paper);
        }
        void OnDestroy()
        {
            if(solver){solver.OnSimulationStart-=Drive;solver.OnSimulationEnd-=Sample;}
            if(plan)Destroy(plan);
            foreach(var m in generated)Destroy(m);
        }
    }
}
#endif


#endif
