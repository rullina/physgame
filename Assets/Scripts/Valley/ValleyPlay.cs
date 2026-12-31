using UnityEngine;
using UnityEngine.SceneManagement;

namespace Meadow.Movement
{
    // Scene-local driver. The shared movement, grip and collision code continues to run in both views.
    [DefaultExecutionOrder(310)]
    internal sealed class ValleyPlay : MonoBehaviour
    {
        static readonly int Amount = Shader.PropertyToID("_HallAmount");
        static readonly int Origin = Shader.PropertyToID("_TrailStart");
        static readonly int Sphere = Shader.PropertyToID("_TrailBall");
        ExplorerRagdoll hero;
        OrbitCamera orbit;
        MeadowGrip grip;
        Collider ground;
        CarryProp ball;
        HallLines lines;
        LivingTrack grass;
        MotionStudy study;
        Vector3 origin;
        int kicks;
        float age, reveal, hint;
        bool opening;
        LandingFlowers[] flowers;
        internal bool Inspecting => study != null && study.Open;
        internal bool ShowingForces => Inspecting && study.ShowingForces;
        internal float Reveal => reveal;
        internal void Observe(CarryProp prop) => study.Observe(prop);

        static bool firstMeadow;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void FirstEntry()
        {
            var args = System.Environment.GetCommandLineArgs();
            firstMeadow = !Application.isEditor && System.Array.IndexOf(args, "-meadowCheck") < 0
                && System.Array.IndexOf(args, "-meadowMovie") < 0;
        }

        internal void Begin(ExplorerRagdoll player, OrbitCamera rig, MeadowGrip hands, Collider terrain)
        {
            hero = player;
            grip = hands;
            orbit = rig;
            ground = terrain;
            ball = grip.Props[0];
            Ink.Prepare();
            study = new MotionStudy(orbit.GetComponent<Camera>(), hero, grip, ground);
            opening = firstMeadow || SceneManager.GetSceneByName("FirstKick").isLoaded;
            firstMeadow = false;
            if (!opening) return;
            lines = gameObject.AddComponent<HallLines>();
            grass = gameObject.AddComponent<LivingTrack>();
            flowers = FindObjectsByType<LandingFlowers>();
            lines.Build(new Vector3(.25f,0,-.09f), Quaternion.Euler(0, -43, 0) * Vector3.forward);
        }

        internal void ResetView(int index)
        {
            if (!ball) return;
            study.Reset();
            age = 0;
            kicks = hero.BootHits;
            if (grass) grass.Clear();
            bool armed = opening && index == 0;
            reveal = armed ? -1 : 1;
            hint = 0;
            if (armed)
            {
                // A short step to the right of the kicking foot, facing down the old release lane.
                hero.Teleport(new Vector3(-.105f, 0, -.50f), 0);
                orbit.Snap(0, 7);
            }
            grip.KickOnly = armed;
            orbit.FirstLook = armed ? 1 : 0;
            if (flowers != null)
                foreach (var flower in flowers) flower.gameObject.SetActive(!armed);
            for (int i = 1; i < grip.Props.Count; i++)
                grip.Props[i].gameObject.SetActive(!armed);
            SetField();
        }

        internal bool Kick()
        {
            if (!grip.CanKick(ball) || !hero.TryBootKick(ball)) return false;
            study.Observe(ball);
            origin = ball.Centre;
            return true;
        }

        internal float Floor(Vector3 point) => GroundBelow(ground, point);

        internal void SuspendStudy() => study.RestoreLens();

        internal static float GroundBelow(Collider terrain, Vector3 point)
        {
            point.y = 20;
            return terrain.Raycast(new Ray(point, Vector3.down), out var hit, 48) ? hit.point.y : -4;
        }

        void Update()
        {
            if (!ball || grip.InReplay) return;
            study.RestoreLens();
            if (orbit.AssignedPad == null && ValleyKeys.Switch()) return;
            age += Time.deltaTime;
            var keys = orbit.Keys;
            var pad = orbit.Pad;
            if ((keys != null && keys.vKey.wasPressedThisFrame) || (pad != null && pad.leftShoulder.wasPressedThisFrame))
                study.Toggle();
            if (Inspecting && ((keys != null && keys.cKey.wasPressedThisFrame) || (pad != null && pad.dpad.up.wasPressedThisFrame)))
                study.SwitchDiagram();
            if ((keys != null && keys.gKey.wasPressedThisFrame) || (pad != null && pad.rightStickButton.wasPressedThisFrame)
                || (grip.KickOnly && ((keys != null && keys.eKey.wasPressedThisFrame) ||
                                      (pad != null && pad.buttonWest.wasPressedThisFrame))))
                Kick();
            if (hero.BootHits != kicks)
            {
                kicks = hero.BootHits;
                hero.Sound?.Toss(ball, .68f);
                if (reveal < 0)
                {
                    reveal = 0;
                    grip.KickOnly = false;
                    grass.Begin(ground, origin);
                }
            }
            if (reveal >= 0 && reveal < 1)
            {
                reveal = Mathf.Min(1, reveal + Time.deltaTime / 4.6f);
                if (reveal < .92f) grass.Paint(ball.Centre, ball.Radius, Time.deltaTime);
                if (reveal >= .72f && !grip.Props[1].gameObject.activeSelf)
                    for (int i = 1; i < grip.Props.Count; i++) grip.Props[i].gameObject.SetActive(true);
                if (reveal == 1)
                {
                    foreach (var flower in flowers) flower.gameObject.SetActive(true);
                    hint = 4;
                }
            }
            orbit.FirstLook = 1 - Mathf.SmoothStep(0, 1, reveal / .42f);
            hint -= Time.deltaTime;
            grip.HideHint = grip.KickOnly || reveal < 1 || study.Visible || hint > 0 || grip.Replay.Hint;
        }

        void FixedUpdate() => study?.Sample();

        void LateUpdate()
        {
            if (!ball || grip.InReplay) return;
            SetField();
            study.Frame(orbit);
            orbit.HoldHeading = study.Visible;
        }

        void SetField()
        {
            Shader.SetGlobalFloat(Amount, reveal < 1 ? 1 : 0);
            if (reveal < 1)
            {
                var p = reveal < 0 ? ball.Home : origin;
                Shader.SetGlobalVector(Origin, new Vector4(p.x,p.y,p.z,reveal));
                var b = ball.transform.TransformPoint(ball.Body.centerOfMass);
                Shader.SetGlobalVector(Sphere, new Vector4(b.x,b.y,b.z,ball.Radius));
            }
            if (lines) lines.Fade((1 - Mathf.SmoothStep(0, 1, (reveal - .02f) / .42f)) * (study.Visible ? 0 : 1));
        }

        void OnGUI()
        {
            if (!ball || grip.InReplay || Event.current.type != EventType.Repaint) return;
            if (study.Visible) study.Draw();
            else if (reveal < 0)
                ValleyKeys.Caption("G     Ударить по мячу", Mathf.Clamp01((age-.55f) * 3));
            else if (grip.Replay.Hint) ValleyKeys.Caption(grip.Replay.Prompt, .94f);
            else if (hint > 0)
                ValleyKeys.Caption("V     Разобрать движение         F3     Горная переправа", Mathf.Clamp01(hint));
        }

        void OnDisable()
        {
            Shader.SetGlobalFloat(Amount,0);
            study?.Reset();
            Ink.Release();
            if (orbit) orbit.HoldHeading = false;
            if (grass) grass.Clear();
            if (grip) grip.KickOnly = grip.HideHint = false;
        }
    }
}
