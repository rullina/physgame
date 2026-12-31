using UnityEngine;

namespace Meadow.Movement
{
    // One observed body, one plane of projection and one family of vectors at a time.
    internal sealed class MotionStudy
    {
        static readonly int Focus = Shader.PropertyToID("_StudyFocus");
        static readonly int Player = Shader.PropertyToID("_StudyPlayer");
        static readonly Color Mint = new(.38f, 1f, .91f), Coral = new(1f, .54f, .44f);
        static readonly Color Gold = new(1f, .8f, .39f), Blue = new(.53f, .79f, 1f);
        readonly FlightSamples history = new();
        readonly Camera cam;
        readonly ExplorerRagdoll hero;
        readonly MeadowGrip grip;
        readonly Collider terrain;
        CarryProp subject;
        ContactForces contact;
        Vector3 forward, savedPosition;
        Quaternion savedRotation;
        int returns;
        float blend;
        bool applied, forces, pickPlane;
        internal bool Open { get; private set; }
        internal bool ShowingForces => forces;
        internal bool Visible => blend > 0;
        Vector3 Centre => subject.transform.TransformPoint(subject.Body.centerOfMass);

        internal MotionStudy(Camera camera, ExplorerRagdoll player, MeadowGrip hands, Collider ground)
        {
            cam = camera;
            terrain = ground;
            hero = player;
            grip = hands;
            foreach (var prop in hands.Props) prop.gameObject.AddComponent<ContactForces>();
            Reset();
        }

        internal void Observe(CarryProp prop)
        {
            subject = prop;
            returns = prop.Returns;
            contact = prop.GetComponent<ContactForces>();
            history.Clear();
        }

        internal void Reset()
        {
            RestoreLens();
            Open = forces = false;
            blend = 0;
            Shader.SetGlobalVector(Focus, Vector4.zero);
            if (grip && grip.Props.Count > 0 && grip.Props[0]) Observe(grip.Props[0]);
        }

        internal void Sample()
        {
            if (grip.Active && grip.Item != subject) Observe(grip.Item);
            if (!subject) return;
            if (returns != subject.Returns) Observe(subject);
            history.Sample(subject.Centre, subject.Body.linearVelocity, Time.fixedDeltaTime);
        }

        internal void RestoreLens()
        {
            if (!applied || !cam) return;
            cam.ResetProjectionMatrix();
            cam.transform.SetPositionAndRotation(savedPosition, savedRotation);
            applied = false;
        }

        internal void Toggle()
        {
            Open = !Open;
            if (Open && !Visible) pickPlane = true;
        }

        internal void SwitchDiagram() => forces = !forces;

        internal void Frame(OrbitCamera orbit)
        {
            if (!Open && !Visible) return;
            blend = Mathf.MoveTowards(blend, Open ? 1 : 0, Time.unscaledDeltaTime / .52f);
            if (pickPlane)
            {
                Vector3 flat = Vector3.ProjectOnPlane(subject.Body.linearVelocity, Vector3.up);
                forward = flat.sqrMagnitude > .36f && !subject.Held ? flat.normalized :
                    Quaternion.Euler(0, orbit.Yaw, 0) * Vector3.forward;
                pickPlane = false;
            }
            var point = Centre;
            var chest = hero.PhysicalChest;
            Shader.SetGlobalVector(Focus, new Vector4(point.x, point.y, point.z, Mathf.SmoothStep(0, 1, blend)));
            Shader.SetGlobalVector(Player, new Vector4(chest.x, chest.y, chest.z, 1));
            if (!Visible) return;
            Shader.SetGlobalFloat("_StudyFloor", Mathf.Min(ValleyPlay.GroundBelow(terrain, point), ValleyPlay.GroundBelow(terrain, chest)));
            cam.transform.GetPositionAndRotation(out savedPosition, out savedRotation);
            SideLens.Apply(cam, point, forward, chest, blend);
            applied = true;
        }

        Vector2 ScreenPoint(Vector3 p)
        {
            var px = cam.WorldToScreenPoint(p);
            return new Vector2(px.x, Screen.height - px.y);
        }

        Vector2 InPlane(Vector3 v) => new(Vector3.Dot(v, forward), -v.y);

        internal void Draw()
        {
            float alpha = Mathf.SmoothStep(0, 1, (blend - .64f) / .36f);
            if (alpha <= 0 || !subject) return;
            Vector3 point = Centre;
            var at = ScreenPoint(point);
            var rb = subject.Body;
            SideGrid.Draw(cam, point, contact.Normal, forward, subject.Radius, alpha);
            float span = Mathf.Min(Screen.height * .185f, Screen.width * .17f);
            void Arrow(Vector2 vector, Color colour, string glyph)
            {
                if (vector.sqrMagnitude > 15 * 15)
                    Ink.Arrow(at, Vector2.ClampMagnitude(vector, span * 1.36f), colour, glyph, alpha);
            }

            if (forces)
            {
                var gravity = rb.useGravity ? InPlane(rb.mass * Physics.gravity) : Vector2.zero;
                var reaction = InPlane(contact.Support);
                var friction = InPlane(contact.Friction);
                var push = InPlane(contact.Actor + hero.BootForce(subject) + (grip.Active && grip.Item == subject ? grip.HandForce : Vector3.zero));
                float peak = Mathf.Max(Mathf.Max(1, gravity.magnitude), Mathf.Max(reaction.magnitude,
                    Mathf.Max(friction.magnitude, push.magnitude)));
                float scale = span / peak;
                Arrow(gravity * scale, Coral, "mg");
                Arrow(reaction * scale, Mint, "N");
                Arrow(friction * scale, Gold, "Fтр");
                Arrow(push * scale, Blue, "F");
            }
            else
            {
                for (int i = 1; i < history.Count; ++i)
                {
                    var a = ScreenPoint(history.At(i - 1));
                    var b = ScreenPoint(history.At(i));
                    Ink.Line(a, b, 1.65f, new Color(.63f, .94f, .90f, alpha * .68f * i / history.Count));
                }
                Arrow(InPlane(rb.linearVelocity) * (span / 5f), Mint, "v");
                Arrow(InPlane(history.Acceleration) * (span / 10f), Coral, "a");
            }
            if (!forces && grip.KickOnly && rb.linearVelocity.sqrMagnitude < .1f)
            {
                ValleyKeys.Caption("G   Ударить по мячу          C   Силы          V   Вернуться", alpha);
                return;
            }
            if (grip.Replay.Hint)
            {
                ValleyKeys.Caption(grip.Replay.Prompt + "          V   Вернуться", alpha);
                return;
            }
            ValleyKeys.Caption(forces ? "Силы          C   Движение          V   Вернуться" :
                "Движение          C   Силы          V   Вернуться", alpha * .9f);
        }
    }
}
