using System;
using System.IO;
using System.Text;
using Meadow.Movement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Meadow.Benchmark
{
    public sealed partial class MeadowRun
    {
        Gamepad pad;
        InputSettings.BackgroundBehavior previousFocus;
#if UNITY_EDITOR
        InputSettings.EditorInputBehaviorInPlayMode previousInput;
#endif
        Transform chest, skull;
        ConfigurableJoint[] joints;
        readonly StringBuilder trace = new(256000);
        readonly RaycastHit[] blockers = new RaycastHit[40];
        Rigidbody core;
        int inputSamples, moveSamples, mismatches, unsupported, neutralDrift, outside, resets, badPose;
        Rigidbody[] jointParts;
        float nextRow, previousTime, manualLook, maxGap, maxTilt, inverted, maxInverted, blocked, maxBlocked;
        int jumps, trips, unexpected, recovered, missedJump, missedTrip, teleports;
        bool jumping, lastDown, monitoringTrip, previousReset;
        float takeoff, jumpStart, jumpPeak, tripStart, worstRise;
        float minJump = 10, maxJump, maxAir, walkPeak, runPeak, brakePeak;
        Vector3 previousFeet;
        GamepadState sample;
        OrbitCamera orbit;
        bool scripting;
        bool movementBlock;
        float segment, fixedInversion, worstFixedInversion;
        int physicalSteps, freeFlips;
        bool previousFlip;
        float worstStepGap, worstSwing, worstLookAt, closestEye = float.MaxValue;
        Quaternion previousView;
        string loosest;
        void FixedUpdate()
        {
            if (!scripting || finished) return;
            physicalSteps++;
            CheckCollisionGrace();
            PairTick();
            bool over = (core.rotation * Vector3.up).y < 0;
            if (over && !previousFlip && !hero.Limp && !hero.Rising) freeFlips++;
            fixedInversion = over ? fixedInversion + Time.fixedDeltaTime : 0;
            worstFixedInversion = Mathf.Max(worstFixedInversion, fixedInversion);
            previousFlip = over;
            for (int i = 0; i < joints.Length; i++)
            {
                var j = joints[i];
                var part = jointParts[i];
                var connected = j.connectedBody;
                float gap = Vector3.Distance(part.position + part.rotation * j.anchor,
                    connected.position + connected.rotation * j.connectedAnchor);
                if (gap <= worstStepGap) continue;
                worstStepGap = gap;
                loosest = part.name;
            }
        }
        int cycle;

        partial void BeginInput()
        {
            if (module == 0) return;
            orbit = view.GetComponent<OrbitCamera>();
            chest = hero.transform.Find("Torso");
            skull = hero.transform.Find("Head");
            core = chest.GetComponent<Rigidbody>();
            previousFeet = hero.Feet;
            previousView = view.transform.rotation;
            joints = hero.GetComponentsInChildren<ConfigurableJoint>();
            jointParts = Array.ConvertAll(joints, j => j.GetComponent<Rigidbody>());
            previousFocus = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            previousInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            pad = InputSystem.AddDevice<Gamepad>();
            pad.MakeCurrent();
            orbit.AssignedPad = pad;
            InputSystem.onBeforeUpdate += QueueControls;
            scripting = true;
            trace.AppendLine("sec,sim,frame,cycle,t,x,y,z,vx,vy,vz,tilt,down,rise,ground,profile,yaw,camDist,blocked,outside,gap,wishX,wishZ,sprint,focus,yawError,spin,leanX,leanZ,orbitY,vxCore,vyCore,vzCore");
        }

        partial void EndInput()
        {
            if (!scripting) return;
            scripting = false;
            InputSystem.onBeforeUpdate -= QueueControls;
            if (orbit && orbit.AssignedPad == pad) orbit.AssignedPad = null;
            if (pad != null && pad.added) InputSystem.RemoveDevice(pad);
            InputSystem.settings.backgroundBehavior = previousFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = previousInput;
#endif
        }

        void Press(GamepadButton button, bool when)
        {
            if (when) sample = sample.WithButton(button);
        }

        void QueueControls()
        {
            if (!scripting || finished || InputState.currentUpdateType != InputUpdateType.Dynamic) return;
            sample = default;
            if (Watching)
            {
                if (trySkip && Film.Clock >= .37f && !skipIssued)
                {
                    Press(GamepadButton.DpadDown, true);
                    skipIssued = true;
                }
                InputSystem.QueueStateEvent(pad, sample);
                inputSamples++;
                return;
            }
            cycle = (int)(elapsed / 24);
            segment = elapsed - 24 * cycle;
            movementBlock = module > 0;
            SelectRoute();
            if (movementBlock) MoveRoute(segment);
            if (module >= 6) ReplayControls();
            InputSystem.QueueStateEvent(pad, sample);
            inputSamples++;
        }

        partial void SelectRoute();
        partial void CheckAction(float dt);
        partial void ActionResults();

        void MoveRoute(float t)
        {
            bool continuous = module == 1 && length >= 600;
            if (continuous && t >= 12.63f)
            {
                Roam(t);
                return;
            }
            Press(GamepadButton.Select, t < .16f && (!continuous || cycle == 0));
            Press(GamepadButton.South, t >= .65f && t < .79f);
            if (t >= 2.1f && t < 3.75f)
            {
                sample.leftStick = Vector2.up;
                sample.rightTrigger = t >= 3.05f || module >= 2 && cycle % 2 == 1 && t < 2.77f ? 1 : 0;
            }
            if (t >= 4.72f && t < 5.95f)
            {
                sample.leftStick = Vector2.down;
                sample.rightTrigger = 1;
            }
            Press(GamepadButton.East, t >= 6.2f && t < 6.34f);
            if (module >= 5 && cycle % 4 == 1)
            {
                // Revisit the heavier fall and see the recovery from all sides.
                Press(GamepadButton.North, t is >= 5.99f and < 6.15f || t is >= 9.34f and < 9.51f);
                if (t is >= 6.42f and < 9.15f)
                    sample.rightStick = cycle % 8 == 1 ? Vector2.right : Vector2.left;
            }
            int variant = (cycle + round - 1) % 6;
            float side = variant % 2 == 0 ? 1 : -1;
            if (t >= 9.9f && t < 12.6f)
                sample.rightStick = new Vector2(side, .3f * Mathf.Sin((t - 9.9f) * 3.1f));
            bool heavy = (variant & 1) == 1;
            Press(GamepadButton.North, heavy && ((t >= 12.65f && t < 12.8f) || (t >= 22.7f && t < 22.85f)));
            Press(GamepadButton.DpadLeft, t >= 12.95f && t < 13.1f && variant % 3 == 0);
            Press(GamepadButton.DpadRight, t >= 13.2f && t < 13.35f && variant % 3 == 1);
            if (t >= 13.45f && t < 16.6f)
            {
                var direction = variant < 2 ? new Vector3(side, 0, .46f) :
                    variant < 4 ? new Vector3(side, 0, -.35f) : new Vector3(.26f * side, 0, 1);
                if (t > 15.05f) direction = -direction;
                var local = Quaternion.Euler(0, -orbit.Yaw, 0) * direction.normalized;
                sample.leftStick = new Vector2(local.x, local.z);
                sample.rightTrigger = 1;
                if (t > 14.8f) sample.rightStick = new Vector2(side * -.94f, -.48f);
                Press(GamepadButton.South, t >= 14.22f && t < 14.36f && variant >= 2);
            }
            if (t >= 17 && t < 20)
                sample.rightStick = new Vector2(side * -.8f, t < 18.5f ? 1 : -.85f);
            if (t >= 20 && t < 21.7f)
            {
                var local = Quaternion.Euler(0, -orbit.Yaw, 0) * (-hero.Feet).normalized;
                sample.leftStick = new Vector2(local.x, local.z);
                sample.rightTrigger = 1;
            }
        }

        // No position writes or resets between laps. The explorer must come home under pad input.
        void Roam(float t)
        {
            int side = (cycle & 1) == 0 ? 1 : -1;
            int course = cycle % 8;
            Press(GamepadButton.North, (cycle & 2) == 2 &&
                (t is >= 12.75f and < 12.91f || t is >= 22.20f and < 22.36f));
            Press(GamepadButton.DpadLeft, cycle % 3 == 0 && t is >= 13 and < 13.16f);
            Press(GamepadButton.DpadRight, cycle % 3 == 1 && t is >= 13 and < 13.16f);
            var toHome = new Vector3(-.84f, 0, 0) - hero.Feet;
            toHome.y = 0;
            var wish = toHome.normalized;
            if (t < 13.2f) wish = Vector3.zero;
            else if (t < 16.05f)
            {
                wish = course switch
                {
                    0 or 1 => new Vector3(side, 0, .45f),
                    2 or 3 => new Vector3(side * .15f, 0, -1),
                    4 or 5 => new Vector3(side, 0, -.32f),
                    _ => new Vector3(side * .22f, 0, 1)
                };
                Press(GamepadButton.South, t is >= 14.15f and < 14.31f);
            }
            else if (toHome.magnitude < .35f) wish = Vector3.zero;
            else if (t > 18.35f && hero.Velocity.sqrMagnitude < .36f && toHome.sqrMagnitude > 2)
            {
                Press(GamepadButton.South, t % .85f < .22f);
                wish = Quaternion.Euler(0, side * 46, 0) * wish;
            }
            var local = Quaternion.Euler(0, -orbit.Yaw, 0) * wish.normalized;
            sample.leftStick = new Vector2(local.x, local.z);
            sample.rightTrigger = t < 16.05f || toHome.magnitude > 2.3f ? 1 : 0;
            if (t is > 14.5f and < 18.85f)
                sample.rightStick = new Vector2(-side * .76f, t < 16.7f ? 1 : -.83f);
            else if (t >= 19)
            {
                float error = Mathf.DeltaAngle(orbit.Yaw, 0);
                float pitch = Mathf.Asin(-view.transform.forward.y) * Mathf.Rad2Deg;
                sample.rightStick = Vector2.ClampMagnitude(new Vector2(error, pitch - 9) / 23f, 1);
            }
        }

        bool Offscreen(Vector3 p)
        {
            var v = view.WorldToViewportPoint(p);
            return v.z < view.nearClipPlane || v.x < .01f || v.x > .99f || v.y < .01f || v.y > .99f;
        }

        bool Occluded(Vector3 p) => SceneryBetween(view.transform.position, p);

        bool SceneryBetween(Vector3 from, Vector3 p)
        {
            Vector3 ray = p - from;
            int count = Physics.RaycastNonAlloc(from, ray.normalized, blockers, ray.magnitude - .05f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; ++i)
                if (!blockers[i].rigidbody && !blockers[i].collider.transform.IsChildOf(hero.transform)) return true;
            return false;
        }

        partial void Observe(float dt)
        {
            if (!scripting) return;
            if (module >= 6)
            {
                WatchFilm(dt);
                if (Watching) return;
            }
            bool reset = pad.selectButton.isPressed;
            if (reset && !previousReset) resets++;
            previousReset = reset;
            bool down = hero.Limp || hero.Rising;
            var feet = hero.Feet;
            if (!reset && Vector3.Distance(previousFeet, feet) > 2.5f) teleports++;
            previousFeet = feet;
            if (!float.IsFinite(feet.sqrMagnitude) || joints.Length != 9) badPose++;
            var hip = chest.TransformPoint(0, .2f, 0);
            var head = skull.TransformPoint(0, .21f, 0);
            bool clipped = Offscreen(hip) || Offscreen(head);
            closestEye = Mathf.Min(closestEye, Vector3.Distance(view.transform.position, hip));
            float swing = Quaternion.Angle(previousView, view.transform.rotation);
            if (swing > worstSwing && !reset && dt < .05f)
            {
                worstSwing = swing;
                worstLookAt = elapsed;
            }
            previousView = view.transform.rotation;
            bool hidden = Occluded(hip) || SceneryBetween(hip, view.transform.position);
            if (clipped) outside++;
            blocked = hidden ? blocked + dt : 0;
            maxBlocked = Mathf.Max(maxBlocked, blocked);
            float tilt = Vector3.Angle(chest.up, Vector3.up);
            maxTilt = Mathf.Max(maxTilt, tilt);
            inverted = tilt > 90 ? inverted + dt : 0;
            maxInverted = Mathf.Max(maxInverted, inverted);
            float gap = 0;
            foreach (var j in joints)
                gap = Mathf.Max(gap, Vector3.Distance(j.transform.TransformPoint(j.anchor), j.connectedBody.transform.TransformPoint(j.connectedAnchor)));
            maxGap = Mathf.Max(maxGap, gap);
            if (!pad.enabled || pad != orbit.Pad) unsupported++;
            if (sample.leftStick.sqrMagnitude < .01f && hero.Wish.sqrMagnitude > .04f) neutralDrift++;
            if (sample.leftStick.sqrMagnitude > .8f)
            {
                moveSamples++;
                if (hero.Wish.sqrMagnitude < .4f) mismatches++;
            }
            manualLook += pad.rightStick.ReadValue().magnitude * Mathf.Min(dt, .1f);
            if (movementBlock) CheckMove(segment, down, feet);
            CheckAction(dt);
            if (elapsed >= nextRow || down != lastDown || (clipped || hidden) && elapsed - previousTime > .05f)
            {
                nextRow = elapsed + .095f;
                previousTime = elapsed;
                var v = hero.Velocity;
                var bodyVelocity = core.linearVelocity;
                trace.AppendLine(FormattableString.Invariant($"{elapsed:F3},{Time.timeAsDouble:F3},{Time.frameCount},{cycle},{segment:F3},{feet.x:F3},{feet.y:F3},{feet.z:F3},{v.x:F3},{v.y:F3},{v.z:F3},{tilt:F2},{(hero.Limp ? 1 : 0)},{(hero.Rising ? 1 : 0)},{(hero.Grounded ? 1 : 0)},{hero.Profile.Name},{orbit.Yaw:F2},{Vector3.Distance(view.transform.position, hip):F2},{(hidden ? 1 : 0)},{(clipped ? 1 : 0)},{gap:F3},{hero.Wish.x:F2},{hero.Wish.z:F2},{(hero.Sprint ? 1 : 0)},{(Application.isFocused ? 1 : 0)},{Mathf.DeltaAngle(chest.eulerAngles.y,hero.Facing):F2},{core.angularVelocity.magnitude:F3},{chest.up.x:F3},{chest.up.z:F3},{view.transform.forward.y:F3},{bodyVelocity.x:F3},{bodyVelocity.y:F3},{bodyVelocity.z:F3}"));
            }
            if (Application.isEditor)
            {
                if (elapsed > nextReport) File.WriteAllText(Path.Combine(folder, "motion.csv"), trace.ToString());
                EditorShots(clipped || blocked > .2f || inverted > 1 || gap > .18f);
            }
            lastDown = down;
        }

        void CheckMove(float t, bool down, Vector3 feet)
        {
            float planar = new Vector2(hero.Velocity.x, hero.Velocity.z).magnitude;
            if (!hero.Sprint && t is > 2.55f and < 3.04f && (module < 2 || cycle % 2 == 0)) walkPeak = Mathf.Max(walkPeak, planar);
            if (t is > 3.45f and < 3.74f) runPeak = Mathf.Max(runPeak, planar);
            if (t is > 4.51f and < 4.68f) brakePeak = Mathf.Max(brakePeak, planar);
            if (pad.buttonSouth.wasPressedThisFrame && t < 1)
            {
                jumping = true;
                jumpStart = elapsed;
                jumpPeak = 0;
                takeoff = feet.y;
            }
            if (jumping)
            {
                jumpPeak = Mathf.Max(jumpPeak, feet.y - takeoff);
                if ((hero.Grounded && elapsed - jumpStart > .35f) || elapsed - jumpStart > 1.4f)
                {
                    jumping = false;
                    jumps++;
                    minJump = Mathf.Min(minJump, jumpPeak);
                    maxJump = Mathf.Max(maxJump, jumpPeak);
                    maxAir = Mathf.Max(maxAir, elapsed - jumpStart);
                    if (jumpPeak < .65f || jumpPeak > 1.15f || down || elapsed - jumpStart > 1.35f) missedJump++;
                }
            }
            if (pad.buttonEast.wasPressedThisFrame)
            {
                monitoringTrip = true;
                tripStart = elapsed;
                trips++;
            }
            if (down && !lastDown && !monitoringTrip) unexpected++;
            if (monitoringTrip && !down && elapsed - tripStart > .1f)
            {
                monitoringTrip = false;
                worstRise = Mathf.Max(worstRise, elapsed - tripStart);
                if (elapsed - tripStart is > .5f and <= 3.5f) recovered++;
                else missedTrip++;
            }
        }

        int nextShot, alarmShots, nextSoak = 334;
        float alarmTime;
        readonly float[] shotTimes = { .48f, 1.08f, 2.78f, 3.64f, 5.18f, 6.83f, 7.46f, 8.05f, 11.34f, 14.44f, 15.27f, 15.55f, 16.46f, 17.09f, 17.27f, 17.47f, 18.24f, 20.34f,
            30.88f, 38.64f, 62.1f, 91.2f, 117.45f, 147.8f, 183.33f, 226.88f, 257.1f, 296.25f };

        void EditorShots(bool alarm)
        {
            if (elapsed > nextSoak)
            {
                nextSoak += 61;
                Capture("late-" + F(elapsed));
            }
            else if (nextShot < shotTimes.Length && elapsed >= shotTimes[nextShot])
            {
                nextShot++;
                Capture("play-" + F(elapsed));
            }
            else if (alarm && alarmShots < 8 && elapsed > alarmTime)
            {
                alarmShots++;
                alarmTime = elapsed + 2;
                Capture("check-" + F(elapsed));
            }
        }

        partial void FinalResults()
        {
            if (!scripting) return;
            File.WriteAllText(Path.Combine(folder, "motion.csv"), trace.ToString());
            results.Add($"Input events {inputSamples}, strong movement {moveSamples}, wish mismatch {mismatches}, unsolicited moves {neutralDrift}, unavailable {unsupported}, manual stick seconds {F(manualLook)}");
            results.Add($"Walk peak {F(walkPeak)}, sprint peak {F(runPeak)}, brake residual {F(brakePeak)}");
            results.Add($"Jumps {jumps}, bad {missedJump}, height {F(minJump)}..{F(maxJump)}, air max {F(maxAir)}");
            results.Add($"Falls {trips}, recovered {recovered}, late {missedTrip}, longest {F(worstRise)}, other falls {unexpected}");
            results.Add($"Max tilt {F(maxTilt)}, inverted {F(maxInverted)} s, joint gap {F(maxGap)} m, invalid {badPose}, resets {resets}, discontinuities {teleports}");
            results.Add($"Outside {outside} frames, occluded max {F(maxBlocked)} s");
            results.Add($"Physics {physicalSteps} steps, uncommanded inversions {freeFlips}, longest physical inversion {F(worstFixedInversion)} s");
            results.Add($"Closest camera {F(closestEye)} m, largest turn under 50 ms {F(worstSwing)} deg at {F(worstLookAt)} s, physics gap {F(worstStepGap)} m on {loosest}");
            ActionResults();
            ReplayResults();
        }
    }
}
