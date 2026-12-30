using System.Collections.Generic;
using System.IO;
using System.Text;
using Meadow.Movement;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;

namespace Meadow.Benchmark
{
    public sealed partial class MeadowRun
    {
        MeadowGrip hands;
        float actionTime;
        int trial, pattern;
        readonly StringBuilder actions = new("time,trial,pattern,phase,charge,item,x,y,z,vx,vy,vz,left,right,face,pace,launches\n");
        readonly List<float> drift = new();
        float nextActionRow, nextPicture, maxReach, loadPeak, headingError, speedLow = 100, speedHigh, tapSpeed;
        int attempted, caught, thrown, accidental, lost, dropsObserved, fullCount, movingCount, tapCount, grabEvents;
        float worstBack, startGrip, throwError, aimError;
        bool carryExpected;
        Vector3 beforeLaunch;
        int lastProbe = -1, hiddenCount;
        readonly List<(int frame, float sec, PropKind kind, string obstruction)> missedSight = new();
        int snapshots, sightFrames, inSight, graceChecks, graceFaults;
        float levelEmpty, levelLoaded, glove, bufferedSpeed;
        float looseAt = -20;
        int fixedThrows;
        float sinceImpulse = 100;
        CarryProp released, previousLoad;
        int checkedReset, stuck, regains;

        partial void SelectRoute()
        {
            if (module < 2) return;
            if (!hands) hands = hero.Grip;
            if (!hands) return;
            if (segment < 9.85f) return;
            movementBlock = false;
            bool second = segment >= 16.6f;
            actionTime = segment - (second ? 16.6f : 9.85f);
            trial = 2 * cycle + (second ? 1 : 0);
            pattern = (trial + round - 1) % 8;
            float t = actionTime;
            Press(GamepadButton.Select, t < .16f);
            if (t < .2f) carryExpected = false;
            if (AlternateRoute(t)) return;
            Press(GamepadButton.West, t is >= .38f and < .55f);
            switch (pattern)
            {
                case 8:
                    if (t is > 1.34f and < 1.46f) sample.rightStick = new Vector2(0, .47f);
                    Press(GamepadButton.RightShoulder, t is >= 1.8f and < 2.83f);
                    break;
                case 0: case 1:
                    Press(GamepadButton.RightShoulder, t is >= 1.8f and < 2.83f);
                    break;
                case 2:
                    Press(GamepadButton.RightShoulder, t is >= 1.8f and < 1.94f);
                    break;
                case 3:
                    if (t is > 1.48f and < 3)
                    {
                        sample.leftStick = Vector2.up;
                        sample.rightTrigger = 1;
                    }
                    Press(GamepadButton.RightShoulder, t is >= 1.98f and < 2.96f);
                    break;
                case 4:
                    if (t is > 1.60f and < 2.53f) sample.leftStick = Vector2.down;
                    Press(GamepadButton.South, t is >= 1.84f and < 2);
                    Press(GamepadButton.West, t is >= 3.38f and < 3.55f || module == 2 && t is >= 4.56f and < 4.74f);
                    break;
                case 5:
                    if (t is > 1.78f and < 3.05f) sample.rightStick = new Vector2(-.62f, .04f);
                    Press(GamepadButton.RightShoulder, t is >= 2.68f and < 3.64f);
                    break;
                case 6:
                    if (t is > 1.45f and < 2.90f)
                    {
                        sample.rightTrigger = 1;
                        sample.leftStick = Vector2.right;
                    }
                    Press(GamepadButton.East, t is >= 2.91f and < 3.08f);
                    break;
                case 7:
                    if (module == 2)
                    {
                        Press(GamepadButton.RightShoulder, t is >= .42f and < 1.71f);
                        if (t is > .94f and < 1.70f) sample.rightStick = new Vector2(.73f, 0);
                        break;
                    }
                    if (t is > 1.65f and < 3.40f) sample.rightStick = Vector2.right * .94f;
                    break;
            }
        }

        bool AlternateRoute(float t)
        {
            if (module < 3) return false;
            return PropRoute(t);
        }

        partial void CheckAction(float dt)
        {
            if (!hands) return;
            var p = hands.Item ? hands.Item : (propTrial && intended ? intended : hands.Props[0]);
            if (pad.buttonWest.wasPressedThisFrame && (propTrial ? actionTime < 2.1f : actionTime < 1 || actionTime is >= 4.5f and < 4.8f) && !movementBlock)
            {
                attempted++;
                startGrip = elapsed;
            }
            if (hands.Grabs != caught)
            {
                caught = hands.Grabs;
                carryExpected = true;
                glove = Mathf.Max(glove, hands.LastTouch);
                if (propTrial) CheckPickup(p);
                else if (actionTime > 4.5f && pattern == 4) regains++;
                grabEvents++;
                maxReach = Mathf.Max(maxReach, elapsed - startGrip);
            }
            float l = -1, r = -1, face = 0;
            var flat = hero.Velocity;
            flat.y = 0;
            if (movementBlock && hero.Sprint && hero.Grounded && hero.SlopeAngle < 1.5f)
                levelEmpty = Mathf.Max(levelEmpty, flat.magnitude);
            if (hands.State == MeadowGrip.Phase.Reaching)
            {
                var left = hero.Palm(-1);
                var right = hero.Palm(1);
                l = Vector3.Distance(left, p.Shape.ClosestPoint(left));
                r = Vector3.Distance(right, p.Shape.ClosestPoint(right));
            }
            if (hands.State == MeadowGrip.Phase.Carrying)
            {
                var to = p.Centre - hero.PhysicalChest;
                to.y = 0;
                l = Vector3.Distance(hero.Palm(-1), hands.Contact(-1));
                r = Vector3.Distance(hero.Palm(1), hands.Contact(1));
                var front = core.rotation * Vector3.forward;
                front.y = 0;
                face = Vector3.Angle(front, to);
                if (actionTime > (propTrial ? 2.9f : 1.40f) && hero.Grounded && hero.SlopeAngle < 8 && !movementBlock)
                    drift.Add(Mathf.Max(l, r));
                if (!propTrial && pattern == 4 && actionTime is > 1.72f and < 2.50f) worstBack = Mathf.Max(worstBack, face);
                if (!propTrial && pattern == 3 && actionTime is > 2.22f and < 2.85f) loadPeak = Mathf.Max(loadPeak, flat.magnitude);
                if (pattern == 3 && !movementBlock && hero.Sprint && hero.Grounded && hero.SlopeAngle < 1.5f)
                    levelLoaded = Mathf.Max(levelLoaded, flat.magnitude);
                if (!movementBlock && actionTime > 1.4f)
                {
                    sightFrames++;
                    var from = view.transform.position;
                    var toItem = p.Centre - from;
                    bool outside = Offscreen(p.Centre);
                    bool contact = Physics.Raycast(from, toItem.normalized, out var hit,
                        toItem.magnitude + .02f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                    if (!outside && contact && hit.rigidbody == p.Body) inSight++;
                    else
                    {
                        ++hiddenCount;
                        if (missedSight.Count < 256)
                            missedSight.Add((Time.frameCount - firstFrame, elapsed, p.Kind,
                                outside ? "outside" : !contact ? "no hit" :
                                hit.rigidbody ? hit.rigidbody.name : hit.collider.name));
                    }
                    // Keep captures out of Windows performance measurements.
                    if (Application.isEditor && lastProbe != trial)
                    {
                        lastProbe = trial;
                        Capture("lift-" + p.Kind);
                    }
                }
                beforeLaunch = hero.Velocity;
            }
            if (hands.Throws != thrown)
            {
                thrown = hands.Throws;
                carryExpected = false;
                var velocity = hands.LastThrown.Body.linearVelocity;
                var launch = hands.LastLaunch;
                var planarError = velocity - launch;
                planarError.y = 0;
                throwError = Mathf.Max(throwError, planarError.magnitude);
                if ((pattern is 0 or 1 or 2 or 3 or 7) && module == 2)
                {
                    Vector3 speed = velocity - hands.LastCarrier;
                    speed.y = 0;
                    float aim = Vector3.Angle(speed, Quaternion.Euler(0, orbit.Yaw, 0) * Vector3.forward);
                    aimError = Mathf.Max(aimError, aim);
                    if (pattern == 7) bufferedSpeed = speed.magnitude;
                    else if (pattern == 2) { tapSpeed = Mathf.Max(tapSpeed, speed.magnitude); tapCount++; }
                    else if (pattern == 3)
                    {
                        var residual = hands.LastCarrier - beforeLaunch;
                        residual.y = 0;
                        headingError = Mathf.Max(headingError, residual.magnitude);
                        movingCount++;
                    }
                    else
                    {
                        speedHigh = Mathf.Max(speedHigh, speed.magnitude);
                        speedLow = Mathf.Min(speedLow, speed.magnitude);
                        fullCount++;
                    }
                }
                if (propTrial) LaunchProp(hands.LastThrown, velocity);
                RecordLaunch();
            }
            if (hands.Drops != dropsObserved)
            {
                dropsObserved = hands.Drops;
                if (carryExpected && actionTime < 2.80f && !pad.selectButton.isPressed && !movementBlock)
                    accidental++;
                carryExpected = false;
            }
            if (previousLoad && !previousLoad.Held)
            {
                looseAt = elapsed;
                released = previousLoad;
            }
            if (released && elapsed - looseAt > .92f && !released.Held)
            {
                checkedReset++;
                if (hero.AnyContactIgnored(released.Shape)) stuck++;
                released = null;
            }
            previousLoad = hands.Item && hands.Item.Held ? hands.Item : null;
            if (hands.Active && (hero.Limp || hero.Rising) && lastDown) lost++;
            if (elapsed > nextActionRow)
            {
                nextActionRow = elapsed + .08f;
                var c = p.Centre;
                var v = p.Body.linearVelocity;
                actions.AppendLine(System.FormattableString.Invariant($"{elapsed:F3},{trial},{pattern},{hands.State},{hands.Charge:F2},{p.name},{c.x:F3},{c.y:F3},{c.z:F3},{v.x:F3},{v.y:F3},{v.z:F3},{l:F3},{r:F3},{face:F1},{flat.magnitude:F3},{thrown}"));
                if (elapsed > nextReport - .10f && Application.isEditor)
                    File.WriteAllText(Path.Combine(folder, "actions.csv"), actions.ToString());
            }
            if (module >= 3) WatchProps();
            MonitorSound();
            WatchPair();
            ObserveExtra(dt);
            if (Application.isEditor && !propTrial && !movementBlock && elapsed > nextPicture && snapshots < 18 && trial < 8)
            {
                float t = actionTime;
                if (trial == 0 && (t is > .51f and < 1.36f or > 2.64f and < 3.78f) ||
                    trial == 3 && t is > 2.3f and < 3.65f ||
                    trial is 4 or 5 or 6 or 7 && t is > 2.01f and < 3.53f)
                {
                    Capture("hands-" + F(elapsed));
                    nextPicture = elapsed + (trial < 1 ? .32f : .68f);
                    snapshots++;
                }
            }
        }

        // The grace period advances in fixed steps, even when one frame runs several ticks.
        void CheckCollisionGrace()
        {
            if (!hands || !hands.LastThrown) return;
            if (hands.Throws != fixedThrows)
            {
                fixedThrows = hands.Throws;
                sinceImpulse = 0;
            }
            if (sinceImpulse < .119f && !pad.selectButton.isPressed)
            {
                ++graceChecks;
                if (!hands.ContactsIgnored(hands.LastThrown)) graceFaults++;
            }
            sinceImpulse += Time.fixedDeltaTime;
        }

        partial void RecordLaunch();
        partial void ObserveExtra(float dt);
        partial void ExtraResults();

        partial void ActionResults()
        {
            if (!hands) return;
            File.WriteAllText(Path.Combine(folder, "actions.csv"), actions.ToString());
            drift.Sort();
            float p95 = drift.Count == 0 ? -1 : drift[Mathf.FloorToInt(drift.Count * .95f)];
            results.Add($"Hand captures {grabEvents}/{attempted}, max reach {F(maxReach)} s, palm p95 {F(p95)} m across {drift.Count} frames, drops {dropsObserved}, early {accidental}, limp hold {lost}");
            results.Add($"Loaded sprint {F(loadPeak)} m/s, back angle {F(worstBack)} deg, throws {thrown}, planar launch error {F(throwError)} m/s");
            if (module == 2)
                results.Add($"Level full {fullCount} at {F(speedLow)}..{F(speedHigh)}, taps {tapCount} peak {F(tapSpeed)}, moving {movingCount} carrier delta {F(headingError)}, direction error {F(aimError)} deg");
            if (missedSight.Count != 0)
            {
                var data = new StringBuilder("frame,sec,item,firstHit\n");
                foreach (var m in missedSight)
                    data.AppendLine($"{m.frame},{F(m.sec)},{m.kind},{m.obstruction}");
                File.WriteAllText(Path.Combine(folder, "sight.csv"), data.ToString());
                results.Add($"Sight misses {hiddenCount}, first {missedSight.Count} recorded");
            }
            results.Add($"Level sprint free {F(levelEmpty)}, loaded {F(levelLoaded)} m/s, item visible {inSight}/{sightFrames}, launch contact errors {graceFaults}/{graceChecks}");
            results.Add($"Initial glove distance max {F(glove)} m, pickup press and turn speed {F(bufferedSpeed)} m/s");
            results.Add($"Passive contact checks {checkedReset}, still ignored {stuck}, repeat grips {regains}");
            if (module >= 3) PropResults();
            SoundResults();
            PairResults();
            ExtraResults();
        }
    }
}
