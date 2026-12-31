using System.Collections;
using Meadow.Movement;
using Meadow.Vehicle;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Meadow.Benchmark
{
    public sealed partial class ValleySmoke
    {
        IEnumerator DriveRoute()
        {
            yield return Press(Key.F3);
            yield return new WaitForSeconds(.65f);
            var driver = FindAnyObjectByType<PassDriver>();
            var bridge = FindAnyObjectByType<RopePass>();
            if (!driver || !driver.Truck || !bridge) { Check(false, "drive fixture"); yield break; }
            var truck = driver.Truck;
            var body = truck.Body;
            var view = Camera.main;
            var step = new WaitForFixedUpdate();
            var towers = bridge.GetComponents<BoxCollider>();
            Check(towers.Length == 8 && Mathf.Approximately(Time.fixedDeltaTime, .02f), "tower and steering fixture");

            // Exercise the real keyboard path, then measure a reversal for exactly twelve physics ticks.
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D));
            yield return new WaitForSeconds(.48f);
            float lockAngle = truck.SteerAngle;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            driver.SmokeDrive(1, 0, -1);
            for (int i = 0; i < 12; i++) yield return step;
            Check(lockAngle > 33 && Mathf.Abs(truck.SteerAngle + 1.2f) < .05f,
                $"countersteer {lockAngle:F1} to {truck.SteerAngle:F2} deg in 240 ms");
            yield return Press(Key.R);
            yield return new WaitForSeconds(.25f);

            float Boom() => Vector3.Distance(view.transform.position, truck.transform.position + Vector3.up * 1.9f);
            float normal = Boom();
            truck.Teleport(new Vector3(.7f, .08f, 23.8f), -48.85f);
            var rig = TruckCamera.Attach(truck);
            yield return new WaitForSeconds(.56f);
            float blocked = rig.StraightClearance, aside = Boom(), reset = -1;
            afterView = () =>
            {
                if (reset < 0 && body.position.z < -18) reset = Boom();
            };
            bool clear = true;
            foreach (var box in towers)
            {
                for (int side = -1; side <= 1; ++side)
                {
                    var to = truck.transform.TransformPoint(.84f * side, 1.7f, 0) - view.transform.position;
                    if (box.Raycast(new Ray(view.transform.position, to), out _, to.magnitude)) clear = false;
                }
            }
            Check(clear, "cab centre and sides clear of posts");
            Shot("approach-1-tower");
            yield return Press(Key.R);
            afterView = null;
            Check(blocked < normal * .6f && aside > 6 && Mathf.Abs(normal - reset) < .12f &&
                Vector3.Angle(view.transform.forward, Vector3.forward) < 17,
                $"camera clear {normal:F2}, straight {blocked:F2}, by tower {aside:F2}, first reset {reset:F2} m");
            Shot("approach-2-reset");
            yield return new WaitForSeconds(.25f);

            foreach (int sign in new[] { 1, -1 })
            {
                bool forward = sign > 0;
                string direction = forward ? "forward" : "reverse";
                truck.Teleport(new Vector3(.55f * sign, .08f, forward ? -7 : 29), 8);
                TruckCamera.Attach(truck);
                yield return new WaitForSeconds(.36f);
                Check(!bridge.ArrivalVisible, $"{direction} start has no arrival cue");
                int delay = forward ? 36 : 46;
                int duration = forward ? 15 : 17;
                int wheels = 4, views = 0, cropped = 0;
                float gap = 10, previous = body.position.z, sag = 0, slowest = 100, largestStep = 0;
                bool entry = false, middle = false;
                afterView = () =>
                {
                    if (forward || body.position.z > 22 || body.position.z < 0) return;
                    ++views;
                    // Both tracks on the road, two metres beyond the rear axle.
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var point = truck.transform.TransformPoint(.88f * side, 0, -3.35f);
                        var p = view.WorldToViewportPoint(point);
                        if (p.z <= 0 || p.x < 0 || p.x > 1 || p.y < .085f || p.y > 1) cropped++;
                    }
                };
                driver.SmokeDrive(8, sign);
                for (int i = 0; i < 375; ++i)
                {
                    if (i == delay) driver.SmokeDrive(7, sign, -sign);
                    if (i == delay + duration) driver.SmokeDrive(7, sign);
                    yield return step;
                    var at = body.position;
                    float progress = forward ? at.z : 22 - at.z;
                    largestStep = Mathf.Max(largestStep, Mathf.Abs(previous - at.z));
                    previous = at.z;
                    if (progress < -5) continue;
                    wheels = Mathf.Min(wheels, truck.GroundedWheels);
                    slowest = Mathf.Min(slowest, sign * truck.Speed);
                    sag = Mathf.Max(sag, bridge.Sag);
                    foreach (var wheel in truck.Wheels)
                    {
                        var centre = body.position + body.rotation * wheel.Home;
                        foreach (var box in towers)
                            gap = Mathf.Min(gap, Vector3.Distance(centre, box.ClosestPoint(centre)) - .30f);
                    }
                    if (!entry && progress > -1) { entry = true; Shot(direction + "-1-entry"); }
                    if (!middle && progress > 10.8f) { middle = true; Shot(direction + "-2-span"); }
                    if (progress >= 25) break;
                }
                afterView = null;
                var exit = body.position;
                yield return null;
                Check(entry && middle && (forward ? exit.z >= 25 : exit.z <= -3) && gap > .03f &&
                    wheels == 4 && sag > .04f && slowest > 1 && largestStep < .5f && bridge.ArrivalVisible == forward,
                    $"{direction} exit {exit:F2}, core clearance {gap:F3} m, min wheels {wheels}, peak sag {sag:F3}, " +
                    $"min speed {slowest:F2}, max step {largestStep:F3}, cue {bridge.ArrivalVisible}");
                if (!forward) Check(views > 0 && cropped == 0, $"reverse sight {views} frames, {cropped} tracks cropped");
                Shot(direction + "-3-exit");
                yield return Press(Key.R);
                yield return new WaitForSeconds(.48f);
                Check(!bridge.ArrivalVisible && Mathf.Abs(body.position.z + 19) < .25f && bridge.Sag < .005f,
                    $"{direction} reset");
            }
        }
    }
}
