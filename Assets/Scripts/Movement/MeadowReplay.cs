using UnityEngine;

namespace Meadow.Movement
{
    // Only the latest throw is retained. The replay never seeks, simulates or rewinds PhysX.
    [DefaultExecutionOrder(110)]
    public sealed partial class MeadowReplay : MonoBehaviour
    {
        const int Capacity = 128;
        internal const float Rate = .25f;
        internal struct Frame
        {
            internal Pose Pose;
            internal Vector3 Centre, Velocity;

            internal Frame(CarryProp item)
            {
                var body = item.Body;
                Pose = new Pose(body.position, body.rotation);
                Centre = item.Centre;
                Velocity = body.linearVelocity;
            }
        }

        readonly Frame[] path = new Frame[Capacity];
        readonly Frame[] second = new Frame[Capacity];
        readonly Vector3[] hips = new Vector3[Capacity];
        Quaternion[] bones;
        MeadowGrip grip;
        ExplorerRagdoll hero;
        OrbitCamera orbit;
        Camera view;
        CarryProp prop, twin;
        Display[] models;
        Display thrownModel, droppedModel;
        Pose liveView, replayView;
        float savedScale, tick, untilAutomatic;
        int contactsAtStart, returnsAtStart, pairNumber;
        bool recording, shownOnce, pendingAutomatic;
        float shotAspect, halfHeight, hintUntil;
        ValleyPlay valley;
        internal bool Hint => isActiveAndEnabled && Ready && !grip.Active && !pendingAutomatic && Time.time < hintUntil;
        internal string Prompt => grip.PadPrompt ? "Вниз   Повтор броска" : "T   Повтор броска";
        string outfit;
        internal int Samples { get; private set; }
        internal int Impact { get; private set; }
        internal int ThrowNumber { get; private set; }
        internal bool Ready => Samples > 1 && !recording;
        internal bool Playing { get; private set; }
        internal bool Automatic { get; private set; }
        internal float Clock { get; private set; }
        internal float Duration => (Samples - 1) * tick;
        internal float Playhead => Mathf.Clamp((Clock - .10f) * Rate, 0, Duration);
        internal Vector3 Location { get; private set; }
        internal Vector3 Waist { get; private set; }
        internal Vector3 Partner { get; private set; }
        internal Vector3 Horizontal { get; private set; }
        internal Vector3 Vertical { get; private set; }
        internal bool Paired => twin;
        internal CarryProp Subject => prop;
        internal bool AutoPending => pendingAutomatic;
        internal Frame Read(int index) => path[index];
        internal int Played { get; private set; }
        internal int Completed { get; private set; }
        internal int Skipped { get; private set; }
        internal int RestoreErrors { get; private set; }
        Frame before, beforeTwin;

        internal void Begin(MeadowGrip hands, ExplorerRagdoll person, OrbitCamera rig)
        {
            valley = GetComponent<ValleyPlay>();
            grip = hands;
            grip.Replay = this;
            hero = person;
            orbit = rig;
            view = orbit.GetComponent<Camera>();
            bones = hero.ReplayRotations(Capacity);
            models = new Display[grip.Props.Count + 1];
            foreach (var item in grip.Props) models[(int)item.Kind] = new Display(item, transform);
            models[models.Length - 1] = new Display(grip.Pair.Twin, transform);
        }

        internal void ResetClip()
        {
            if (Playing) Return(false);
            recording = pendingAutomatic = false;
            ThrowNumber = grip.Throws;
            Samples = 0;
            prop = twin = null;
        }

        void FixedUpdate()
        {
            if (!grip || Playing) return;
            bool launch = grip.Throws != ThrowNumber;
            if (launch)
            {
                ThrowNumber = grip.Throws;
                prop = grip.LastThrown;
                contactsAtStart = prop.Collisions;
                returnsAtStart = prop.Returns;
                twin = grip.Pair.InFlight && grip.Pair.Flyer == prop ? grip.Pair.Twin : null;
                pairNumber = grip.Pair.Releases;
                tick = Time.fixedDeltaTime;
                Samples = 0;
                Impact = -1;
                recording = true;
                pendingAutomatic = false;
                outfit = hero.Look;
            }
            if (!recording) return;
            if (prop.Returns != returnsAtStart || prop.Held)
            {
                recording = false;
                hintUntil = Time.time + 4;
                return;
            }
            int i = Samples++;
            path[i] = new Frame(prop);
            // The velocity-change impulse is queued until the solver runs this step.
            if (launch) path[i].Velocity = grip.LastLaunch;
            if (twin) second[i] = new Frame(twin);
            hips[i] = hero.RecordGesture(bones, i);
            if (Impact < 0 && prop.Collisions != contactsAtStart) Impact = i;
            if (Samples < Capacity && (Impact < 0 || (i - Impact) * tick < .14f)) return;
            recording = false;
            hintUntil = Time.time + 4;
            if (twin && !shownOnce && !grip.Pair.InFlight && grip.Pair.Releases == pairNumber && grip.Pair.LastMatch)
            {
                pendingAutomatic = true;
                untilAutomatic = Time.time + .23f;
            }
        }

        bool ReplayKey => orbit.Keys != null && orbit.Keys.tKey.wasPressedThisFrame ||
                          orbit.Pad != null && orbit.Pad.dpad.down.wasPressedThisFrame;

        void Update()
        {
            if (!grip) return;
            var keys = orbit.Keys;
            if (keys != null && (keys.f1Key.wasPressedThisFrame || keys.f2Key.wasPressedThisFrame ||
                keys.f3Key.wasPressedThisFrame))
            {
                if (Playing) Return(false);
                return; // Let ValleyPlay switch, even when the automatic timer expires now.
            }
            if (Playing)
            {
                var mouse = orbit.Pointer;
                var pad = orbit.Pad;
                if (ReplayKey || (keys != null && (keys.escapeKey.wasPressedThisFrame ||
                        keys.spaceKey.wasPressedThisFrame || keys.rKey.wasPressedThisFrame)) ||
                    (mouse != null && mouse.leftButton.wasPressedThisFrame) ||
                    (pad != null && (pad.buttonEast.wasPressedThisFrame || pad.buttonSouth.wasPressedThisFrame ||
                        pad.selectButton.wasPressedThisFrame)))
                {
                    Return(false);
                    return;
                }
                Clock += Time.unscaledDeltaTime;
                if (Clock >= .10f + Duration / Rate + .10f) Return(true);
                return;
            }
            if (!prop || Samples == 0) return;
            if (outfit != hero.Look) { ResetClip(); return; }
            if (grip.Active) { pendingAutomatic = false; return; }
            if (!Ready || Time.timeScale <= 0) return;
            bool requested = ReplayKey;
            if (pendingAutomatic && (hero.Limp || hero.Rising || hero.Wish.sqrMagnitude > .04f))
                pendingAutomatic = false;
            if (!requested && (!pendingAutomatic || Time.time < untilAutomatic)) return;
            Automatic = pendingAutomatic && !requested;
            if (pendingAutomatic) shownOnce = true;
            pendingAutomatic = false;
            Play();
        }

        void Play()
        {
            valley.SuspendStudy();
            liveView = new Pose(orbit.transform.position, orbit.transform.rotation);
            shotAspect = view.aspect > 0 && float.IsFinite(view.aspect) ? view.aspect : 16f / 9;
            replayView = ChooseView();
            float floor = valley.Floor(hips[0]);
            for (int i = 0; i < Samples; i += 3)
                floor = Mathf.Min(floor, valley.Floor(path[i].Centre));
            Shader.SetGlobalFloat("_StudyFloor", floor);
            before = new Frame(prop);
            if (twin) beforeTwin = new Frame(twin);
            thrownModel = models[(int)prop.Kind];
            droppedModel = twin ? models[models.Length - 1] : null;
            thrownModel.Show(true);
            droppedModel?.Show(true);
            grip.Pair.HideSpray(true);
            Clock = 0;
            Played++;
            Playing = true;
            savedScale = Time.timeScale;
            Time.timeScale = 0;
        }

        void LateUpdate()
        {
            if (!Playing) return;
            if (view.aspect > 0 && float.IsFinite(view.aspect) && !Mathf.Approximately(shotAspect, view.aspect))
            {
                shotAspect = view.aspect;
                replayView = Fit(replayView.rotation);
            }
            float cursor = Playhead / tick;
            int i = Mathf.Clamp((int)cursor, 0, Samples - 2);
            float blend = Mathf.Clamp01(cursor - i);
            Location = thrownModel.At(path[i], path[i + 1], blend);
            if (twin) Partner = droppedModel.At(second[i], second[i + 1], blend);
            Waist = Vector3.Lerp(hips[i], hips[i + 1], blend);
            hero.ShowGesture(Waist, bones, i, blend);
            Vector3 velocity = Vector3.Lerp(path[i].Velocity, path[i + 1].Velocity, blend);
            // A collision is a discontinuity. Do not ease towards a bounce before the hit.
            if (i + 1 == Impact && blend < 1) velocity = path[i].Velocity;
            Vertical = Vector3.up * velocity.y;
            Horizontal = velocity - Vertical;
            orbit.transform.SetPositionAndRotation(replayView.position, replayView.rotation);
            orbit.ShowFoliage(Waist);
            float w = halfHeight * shotAspect;
            view.projectionMatrix = Matrix4x4.Ortho(-w, w, -halfHeight, halfHeight, view.nearClipPlane, view.farClipPlane);
            Shader.SetGlobalVector("_StudyFocus", new Vector4(Location.x, Location.y, Location.z, 1));
            Shader.SetGlobalVector("_StudyPlayer", new Vector4(Waist.x, Waist.y + .27f, Waist.z, 1));
            if (twin) Shader.SetGlobalVector("_StudyPartner", new Vector4(Partner.x, Partner.y, Partner.z, 1));
        }

        void Return(bool done)
        {
            Playing = false;
            Time.timeScale = savedScale;
            if (view) view.ResetProjectionMatrix();
            Shader.SetGlobalVector("_StudyFocus", Vector4.zero);
            Shader.SetGlobalVector("_StudyPartner", Vector4.zero);
            hintUntil = Time.time + 3;
            if (done) Completed++;
            else Skipped++;
            thrownModel?.Show(false);
            droppedModel?.Show(false);
            if (orbit) orbit.transform.SetPositionAndRotation(liveView.position, liveView.rotation);
            if (grip && grip.Pair) grip.Pair.HideSpray(false);
            if (prop && Changed(before, new Frame(prop))) RestoreErrors++;
            if (twin && Changed(beforeTwin, new Frame(twin))) RestoreErrors++;

            static bool Changed(Frame a, Frame b) => a.Pose.position != b.Pose.position ||
                Quaternion.Angle(a.Pose.rotation, b.Pose.rotation) > .1f || a.Velocity != b.Velocity;
        }

        void OnDisable()
        {
            if (grip) ResetClip();
            else if (Playing) Return(false);
        }

        void OnEnable()
        {
            if (grip) ThrowNumber = grip.Throws;
        }
    }
}
