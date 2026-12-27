#if PHYSGAME_TRIALS
#if PHYS_NWH
using System;
using Meadow.Ui;
using Meadow.Vehicle;
using Meadow.Winter;
using NWH.Common.Vehicles;
using NWH.VehiclePhysics2.GroundDetection;
using NWH.WheelController3D;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Physgame.Trials
{
    // Feed torque before both the native controller (0) and WheelControllerManager (110).
    [DefaultExecutionOrder(-50), DisallowMultipleComponent]
    public sealed class NwhTrial : MonoBehaviour
    {
        const float Radius = TruckController.WheelRadius, Travel = .31f, Sag = .19f;
        const float Lane = 146, StartX = 48, Launch = 30f / 3.6f;
        readonly WheelController[] wheels = new WheelController[4];
        readonly FrictionPreset[] tires = new FrictionPreset[3];
        readonly string[] labels = { "Native", "NWH asphalt", "NWH snow", "NWH ice" };
        readonly float[] stops = new float[4];
        TruckController truck;
        Rigidbody body;
        WheelControllerManager manager;
        Action<float> speed, steering;
        Action<bool> holding;
        Action<int> grounded;
        int surface;
        bool nwh, ready, reportedContact, reportedDrive;
        int Mode => nwh ? surface + 1 : 0;
        float angle, elapsed, still, metres;
        Vector3 previous;
        string status;
        enum Run { Free, Settle, Brake }
        Run run;
#if TRIAL_CHECK
        readonly System.Text.StringBuilder trace=new System.Text.StringBuilder();
        bool measuring;
        int sample;
#endif

        // Keep Winter's exit speed guard, camera, rig and dashboard live with native forces disabled.
        Action<T> Setter<T>(string property)
        {
            var method = typeof(TruckController).GetProperty(property)?.GetSetMethod(true);
            if (method == null) throw new MissingMemberException(property);
            return (Action<T>)Delegate.CreateDelegate(typeof(Action<T>), truck, method);
        }

        void Start()
        {
            truck = FindAnyObjectByType<TruckController>();
            if (!truck || !truck.Body || truck.Wheels.Count != 4)
            {
                Fail("Winter truck missing");
                return;
            }
            body = truck.Body;
            var asphalt = Resources.Load<SurfacePreset>("PhysNwh/AsphaltSurfacePreset");
            var ice = Resources.Load<SurfacePreset>("PhysNwh/IceSurfacePreset");
            tires[0] = asphalt ? asphalt.frictionPreset : null;
            tires[1] = Resources.Load<FrictionPreset>("PhysNwh/SnowTireFrictionPreset");
            tires[2] = ice ? ice.frictionPreset : null;
            if (!tires[0] || !tires[1] || !tires[2])
            {
                Fail("Check NWH presets and .meta files");
                return;
            }
            try
            {
                speed = Setter<float>(nameof(TruckController.Speed));
                steering = Setter<float>(nameof(TruckController.SteerAngle));
                holding = Setter<bool>(nameof(TruckController.Holding));
                grounded = Setter<int>(nameof(TruckController.GroundedWheels));
                manager = WheelControllerManager.Instance;
                for (int i = 0; i < 4; ++i) MakeWheel(i);
                SetSolver(true);
                ready = true;
                Debug.Log("[NWH] Winter truck connected. Waiting for wheel contact.");
            }
            catch (Exception e)
            {
                Fail("Setup failed. See log");
                Debug.LogException(e);
            }
        }

        void Fail(string reason)
        {
            ready = false;
            status = reason;
            foreach (var w in wheels) if (w) w.gameObject.SetActive(false);
            if (truck) truck.enabled = true;
            Debug.LogError("[NWH] " + reason);
        }

        void MakeWheel(int index)
        {
            var source = truck.Wheels[index];
            var go = new GameObject("NWH " + source.Name);
            go.SetActive(false);
            go.transform.SetParent(truck.transform, false);
            go.transform.localPosition = source.Home + Vector3.up * (Travel - Sag);
            var w = wheels[index] = go.AddComponent<WheelController>();
            if (!go.GetComponent<FrictionBase>()) go.AddComponent<StandardFriction>();
            if (!go.GetComponent<GroundDetectionBase>()) go.AddComponent<StandardGroundDetection>();
            w.targetRigidbody = body;
            w.activeFrictionPreset = tires[surface];
            w.layerMask = Physics.DefaultRaycastLayers;
            w.wheel.radius = Radius;
            w.wheel.width = .34f;
            w.wheel.rimOffset = 0;
            w.spring.maxLength = Travel;
            float front = .5f + body.centerOfMass.z / TruckController.Wheelbase;
            float load = body.mass * -Physics.gravity.y * (source.Front ? front : 1 - front) / 2;
            w.spring.maxForce = load * Travel / Sag;
            w.damper.bumpRate = w.damper.reboundRate = 2900;
            w.rollingResistanceTorque = .015f * load * Radius;
            w.arbStiffness = 7000;
            w.rollCenterHeight = .2f;
            w.showGizmos = false;
        }

        void SetSolver(bool value)
        {
            nwh = value;
            truck.enabled = !nwh;
            foreach (var w in wheels)
            {
                w.motorTorque = w.brakeTorque = w.steerAngle = 0;
                w.activeFrictionPreset = tires[surface];
                w.gameObject.SetActive(nwh);
            }
            ResetWheels();
        }

        void ResetWheels()
        {
            angle = 0;
            if (nwh)
            {
                manager.BreakAllStaticFriction(body);
                manager.ResetWheelState(body);
            }
            body.WakeUp();
        }

        void Update()
        {
            if (!ready) return;
            var k = Keyboard.current;
            var pad = Gamepad.current;
            if (truck.ExternalControl)
            {
                if (run != Run.Free) Cancel("Test interrupted");
                return;
            }
            if ((k != null && (k.rKey.wasPressedThisFrame || k.digit1Key.wasPressedThisFrame ||
                k.digit2Key.wasPressedThisFrame || k.digit3Key.wasPressedThisFrame ||
                k.digit4Key.wasPressedThisFrame || k.digit5Key.wasPressedThisFrame)) ||
                (pad != null && pad.selectButton.wasPressedThisFrame))
            {
                Cancel(null);
                ResetWheels();
                return;
            }
            if (k == null) return;
            if (k.bKey.wasPressedThisFrame || k.kKey.wasPressedThisFrame)
            {
                if (run != Run.Free || body.linearVelocity.magnitude > .5f || truck.Tipped)
                {
                    status = "Stop upright to switch";
                    return;
                }
                bool next = !nwh;
                if (k.kKey.wasPressedThisFrame)
                {
                    surface = (surface + 1) % tires.Length;
                    next = true;
                }
                truck.Teleport(body.position, body.rotation.eulerAngles.y);
                SetSolver(next);
                status = null;
            }
            if (k.jKey.wasPressedThisFrame)
            {
                truck.Teleport(new Vector3(StartX, WinterLayout.Height(StartX, Lane) + .02f, Lane), 90);
                ResetWheels();
                TruckCamera.Attach(truck);
                elapsed = still = metres = 0;
                run = Run.Settle;
                status = null;
            }
        }

        float SteerInput()
        {
            var k = Keyboard.current;
            if (k != null)
            {
                int x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0)
                      - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0);
                if (x != 0) return x;
            }
            return Gamepad.current?.leftStick.x.ReadValue() ?? 0;
        }

        void FixedUpdate()
        {
            if (!ready) return;
            if (nwh && body.position.y < -30)
            {
                Cancel("Recovered at bridge");
                truck.Teleport(new Vector3(StartX, WinterLayout.Height(StartX, Lane) + .3f, Lane), 90);
                ResetWheels();
            }
            float turn = truck.ExternalControl ? 0 : SteerInput();
            if (run != Run.Free)
            {
                if (truck.ExternalControl || Mathf.Abs(turn) > .1f) Cancel("Test interrupted");
                else StopTest();
            }
            if (!nwh) return;
            float v = Vector3.Dot(body.linearVelocity, body.rotation * Vector3.forward);
            float pedal = truck.ExternalControl ? 0 : truck.Throttle;
            bool park = truck.ExternalControl || truck.Handbrake;
            bool braking = (pedal < 0 && v > .6f) || (pedal > 0 && v < -.6f);
            float drive = braking ? 0 : pedal * (pedal < 0
                ? TruckMath.EngineForce(v, 4500, 7.5f) : TruckMath.EngineForce(v, 6000, 23));
            float target = turn * TruckMath.SteerLimit(Mathf.Abs(v), 34, TruckController.Wheelbase, 8);
            angle = Mathf.MoveTowards(angle, target,
                Time.fixedDeltaTime * (Mathf.Abs(target) < Mathf.Abs(angle) ? 150 : 90));
            for (int i = 0; i < 4; i++)
            {
                var w = wheels[i];
                bool front = i < 2;
                float steer = front ? angle : 0;
                if (Mathf.Abs(steer) > .1f)
                {
                    float r = TruckController.Wheelbase / Mathf.Tan(steer * Mathf.Deg2Rad);
                    steer = Mathf.Atan(TruckController.Wheelbase / (r - truck.Wheels[i].Home.x)) * Mathf.Rad2Deg;
                }
                w.steerAngle = steer;
                w.motorTorque = drive * (front ? .2f : .3f) * Radius;
                float force = braking ? Mathf.Abs(pedal) * (front ? 3600 : 2300) : 0;
                if (Mathf.Abs(pedal) < .05f) force += 160;
                w.brakeTorque = park && !front ? 4000 : force * Radius;
            }
            body.AddForce(-body.linearVelocity * (body.linearVelocity.magnitude * 1.1f));
        }

        int Contacts()
        {
            if (!nwh) return truck.GroundedWheels;
            int count = 0;
            foreach (var w in wheels) if (w.initialized && w.isGrounded) count++;
            return count;
        }

        void LateUpdate()
        {
            if (!ready || !nwh) return;
            speed(Vector3.Dot(body.linearVelocity, body.rotation * Vector3.forward));
            int down = Contacts();
            grounded(down);
            if (!reportedContact && down == 4)
            {
                reportedContact = true;
                Debug.Log($"[NWH] Four ground contacts, {manager.GetGroup(body)?.WheelCount} registered wheels, native enabled={truck.enabled}");
            }
            if (!reportedDrive && run == Run.Free && !truck.ExternalControl && down == 4 &&
                truck.Throttle > .2f && truck.Speed > .5f && wheels[0].motorTorque > 0)
            {
                reportedDrive = true;
                Debug.Log($"[NWH] Powered motion {truck.Speed:F2} m/s, FL {wheels[0].motorTorque:F0} Nm, {labels[Mode]}");
            }
            steering(angle);
            bool held = true;
            for (int i = 0; i < 4; i++)
            {
                var w = wheels[i];
                var dest = truck.Wheels[i];
                dest.Grounded = w.isGrounded;
                dest.Contact = w.wheelHit.point;
                dest.Normal = w.wheelHit.normal;
                dest.Height = Radius + Travel - Sag - w.spring.length;
                dest.SteerAngle = w.steerAngle;
                dest.SpinRate = w.wheel.angularVelocity;
                dest.Load = w.load;
                dest.Compression = Travel - w.spring.length;
                dest.TyreForce = w.frictionForce;
                dest.Slip = Mathf.Abs(w.frictionSpeed.x - Radius * dest.SpinRate) + Mathf.Abs(w.frictionSpeed.y);
                held &= w.isGrounded && w.IsStaticFriction;
            }
            holding(held);
        }

        void Cancel(string text)
        {
            run = Run.Free;
            status = text;
            truck.Drive(0, 0, truck.ExternalControl);
        }

        void StopTest()
        {
            float dt = Time.fixedDeltaTime;
            elapsed += dt;
            if (run == Run.Settle)
            {
                truck.Drive(0, 0, true);
                if (elapsed > 4) { Cancel("No stable four-wheel contact"); return; }
                if (elapsed < .6f || Contacts() != 4 || body.linearVelocity.magnitude > .2f) return;
                if (nwh)
                {
                    manager.BreakAllStaticFriction(body);
                    foreach (var w in wheels) w.wheel.angularVelocity = Launch / Radius;
                }
                body.angularVelocity = Vector3.zero;
                body.linearVelocity = Vector3.right * Launch;
                body.WakeUp();
                previous = body.worldCenterOfMass;
                run = Run.Brake;
#if TRIAL_CHECK
                trace.Clear();
                measuring=true;
#endif
                elapsed = 0;
            }
            Vector3 here = body.worldCenterOfMass;
            Vector3 delta = here - previous;
            if (elapsed > 14 || Mathf.Abs(here.z - Lane) > 2 || here.x > 95 ||
                delta.sqrMagnitude > 1 || truck.Tipped || Contacts() != 4)
            {
                Cancel("Invalid stop. Press J to retry");
                return;
            }
            metres += new Vector2(delta.x, delta.z).magnitude;
            previous = here;
            float forward=Vector3.Dot(body.linearVelocity,body.rotation*Vector3.forward);
            bool slow = forward <= .6f;
#if TRIAL_CHECK
            if(measuring){
                trace.AppendLine(FormattableString.Invariant($"{forward:G9},{metres:G9}"));
                if(slow)measuring=false;
            }
#endif
            truck.Drive(slow ? 0 : -1, 0, slow);
            still = Vector3.ProjectOnPlane(body.linearVelocity, Vector3.up).magnitude < .15f ? still + dt : 0;
            if (still < .2f) return;
            stops[Mode] = metres;
#if TRIAL_CHECK
            var folder=TrialDeck.Arg("-proof");
            if(folder.Length>0 && !measuring)
                System.IO.File.WriteAllText(System.IO.Path.Combine(folder,$"brake-{++sample}-{Mode}.csv"),
                    "forward_m_s,path_m\n"+trace.ToString());
#endif
            Debug.Log($"[NWH] {labels[Mode]} 30 km/h stop {metres:F2} m, {Contacts()} contacts");
            Cancel("Stopped. Switch and repeat");
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            var old = GUI.matrix;
            float scale = Mathf.Clamp(Screen.width / 1160f, .8f, 1.5f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float x = Screen.width / scale - 314, y = Screen.width < 800 ? 145 : 15;
            bool driving = ready && !truck.ExternalControl;
            MeadowUi.Plate(new Rect(x, y, 300, driving ? 207 : 70));
            MeadowUi.Head(new Rect(x+13,y+7,275,26),ready ? labels[Mode].ToUpperInvariant() : "NWH unavailable",22,MeadowUi.Amber);
            string hint = !ready ? status : !driving ? "E to drive the winter truck" :
                run == Run.Settle ? "Setting up the bridge stop" : run == Run.Brake ? $"Braking from 30 km/h    {metres:0.0} m" :
                status ?? $"{Contacts()} wheels down     {Mathf.Abs(truck.Speed)*3.6f:0} km/h";
            MeadowUi.Text(new Rect(x+13,y+37,276,24),hint,16,MeadowUi.Paper);
            if (driving)
            {
                MeadowUi.Text(new Rect(x+13,y+64,275,24),"B   Native / NWH       K   Change grip",15,MeadowUi.Muted);
                MeadowUi.Text(new Rect(x+13,y+85,275,24),"J   Auto stop from 30 km/h",15,MeadowUi.Muted);
                float longest = 1;
                foreach (float d in stops) longest = Mathf.Max(longest, d);
                for (int i=0; i<4; i++)
                {
                    float top = y + 112 + i*22;
                    var tint = i == Mode ? MeadowUi.Green : MeadowUi.Paper;
                    MeadowUi.Text(new Rect(x+13,top,110,22),labels[i],15,tint);
                    MeadowUi.Text(new Rect(x+125,top,72,22),stops[i] > 0 ? $"{stops[i]:0.00} m" : "—",15,tint);
                    if (stops[i] > 0) MeadowUi.Fill(new Rect(x+190,top+7,95*stops[i]/longest,5),tint);
                }
            }
            GUI.matrix = old;
        }

        void OnDisable()
        {
            if (!ready || !truck) return;
            foreach (var w in wheels) if (w) w.gameObject.SetActive(false);
            truck.enabled = true;
            Cancel(null);
            nwh = false;
        }
    }
}
#endif

#endif
