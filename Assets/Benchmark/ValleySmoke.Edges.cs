using System.Collections;
using Meadow.Movement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Meadow.Benchmark
{
    public sealed partial class ValleySmoke
    {
        IEnumerator EdgesRoute()
        {
            yield return Press(Key.F2);
            yield return new WaitForSeconds(.55f);
            yield return Tree();
            yield return Slide();
            yield return Press(Key.F3);
            yield return new WaitForSeconds(.56f);
            var driver = FindAnyObjectByType<PassDriver>();
            var bridge = FindAnyObjectByType<RopePass>();
            if (!driver || !driver.Truck || !bridge) { Check(false, "offset fixture"); yield break; }
            var truck = driver.Truck;
            var sound = truck.GetComponent<PassSound>();
            var step = new WaitForFixedUpdate();
            foreach (float offset in new[] { 1.2f, -1.2f })
            {
                truck.Teleport(new Vector3(offset, .08f, -19), 0);
                yield return new WaitForSeconds(.32f);
                int knocks = sound ? sound.DeckKnocks : 0;
                int wheels = 4, samples = 0;
                float sag = 0, drop = 0, start = Time.time;
                bool middle = false;
                driver.SmokeDrive(7);
                while (Time.time - start < 7.5f && truck.Body.position.z < 25)
                {
                    yield return step;
                    var at = truck.Body.position;
                    if (at.z < -2) continue;
                    samples++;
                    wheels = Mathf.Min(wheels, truck.GroundedWheels);
                    sag = Mathf.Max(sag, bridge.Sag);
                    if (Mathf.Abs(bridge.EdgeDrop) > Mathf.Abs(drop)) drop = bridge.EdgeDrop;
                    if (!middle && at.z > 10.8f)
                    {
                        middle = true;
                        Check(Mathf.Abs(at.x - offset) < .2f, $"offset {offset:F2}, midspan {at}");
                        Shot(offset > 0 ? "bridge-right" : "bridge-left");
                    }
                }
                int played = sound ? sound.DeckKnocks - knocks : 0;
                Check(played >= 4 && played < 30, $"timber joints {played}");
                float signed = Mathf.Sign(offset) * drop;
                Check(middle && truck.Body.position.z >= 25 && wheels == 4 && sag > .04f && sag < .14f &&
                    signed > .01f && signed < .05f,
                    $"exit {truck.Body.position}, sag {sag:F4}, edge drop {drop:F4}, min wheels {wheels} in {samples} steps");
                yield return Press(Key.R);
                yield return new WaitForSeconds(.62f);
                Check(bridge.Sag < .005f && Mathf.Abs(bridge.EdgeDrop) < .005f,
                    $"unloaded {bridge.Sag:F4}, edge drop {bridge.EdgeDrop:F4}");
            }
        }

        IEnumerator Slide()
        {
            var hands = FindAnyObjectByType<MeadowGrip>();
            var play = FindAnyObjectByType<ValleyPlay>();
            CarryProp crate = null;
            foreach (var item in hands.Props)
                if (item.Kind == PropKind.Crate) crate = item;
            if (!crate || !play) { Check(false, "crate fixture"); yield break; }
            var rb = crate.Body;
            var force = crate.GetComponent<ContactForces>();
            rb.position = new Vector3(0, .025f, 2.8f);
            rb.rotation = Quaternion.identity;
            rb.linearVelocity = rb.angularVelocity = Vector3.zero;
            rb.WakeUp();
            play.Observe(crate);
            yield return Press(Key.V);
            yield return Press(Key.C);
            yield return new WaitForSeconds(.75f);
            var step = new WaitForFixedUpdate();
            foreach (int sign in new[] { 1, -1 })
            {
                rb.AddForce(Vector3.forward * (sign * 2.5f - rb.linearVelocity.z), ForceMode.VelocityChange);
                yield return step;
                float start = rb.linearVelocity.z, support = 0, friction = 0;
                int opposed = 0;
                for (int i = 0; i < 6; i++)
                {
                    yield return step;
                    support += force.Support.y / 6;
                    friction += force.Friction.z / 6;
                    if (force.Supported && force.Actor.sqrMagnitude < .01f && rb.GetPointVelocity(
                        rb.worldCenterOfMass - .30f * Vector3.up).z * sign > .5f &&
                        force.Friction.z * sign < -1) opposed++;
                }
                Check(play.ShowingForces && opposed >= 5 && Mathf.Abs(support + Physics.gravity.y * rb.mass) < 8 &&
                    sign * (start - rb.linearVelocity.z) > .05f &&
                    Mathf.Abs(friction * 6 * Time.fixedDeltaTime - rb.mass * (rb.linearVelocity.z - start)) < .2f,
                    $"slide {sign}, speed {start:F2} to {rb.linearVelocity.z:F2}, normal {support:F2} N, friction {friction:F2} N, opposed {opposed}/6");
                Shot(sign > 0 ? "slide-forward" : "slide-reverse");
                yield return null;
            }
            yield return new WaitForSeconds(1.2f);
            Check(rb.linearVelocity.sqrMagnitude < .001f && force.Supported && force.Friction.magnitude < 1,
                $"flat rest, asleep {rb.IsSleeping()}, friction {force.Friction}, support {force.Support}");
        }
    }
}
