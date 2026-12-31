using System.Collections;
using Meadow.Movement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Meadow.Benchmark
{
    public sealed partial class ValleySmoke
    {
        IEnumerator Tree()
        {
            yield return Press(Key.R);
            var view = Camera.main;
            var orbit = view ? view.GetComponent<OrbitCamera>() : null;
            var hero = FindAnyObjectByType<ExplorerRagdoll>();
            var play = FindAnyObjectByType<ValleyPlay>();
            var ground = GameObject.Find("Pasture")?.GetComponent<Collider>();
            var trunks = GameObject.Find("Norway spruce")?.GetComponent<MeshCollider>();
            var down = new Ray(new Vector3(4.45f, 20, 4.46f), Vector3.down);
            if (!orbit || !hero || !play || !trunks || !ground || !ground.Raycast(down, out var at, 40))
            {
                Check(false, "spruce fixture missing in Meadow");
                yield break;
            }

            hero.Teleport(at.point, 0);
            orbit.Snap(0, 8);
            yield return new WaitForSeconds(.3f);

            bool InFrame(Vector3 point)
            {
                var p = view.WorldToViewportPoint(point);
                return p.z > view.nearClipPlane && p.x > .01f && p.x < .99f && p.y > .01f && p.y < .99f;
            }

            bool Clear(Vector3 point)
            {
                var eye = view.transform.position;
                var ray = point - eye;
                return !trunks.Raycast(new Ray(eye, ray), out _, ray.magnitude) &&
                       !trunks.Raycast(new Ray(point, -ray), out _, ray.magnitude);
            }

            int entering = 0, leaving = 0, clipped = 0, drift = 0;
            bool midIn = false, midOut = false;
            int hidden = 0;
            bool perspective = false, side = false, behindTrunk = false;
            afterView = () =>
            {
                var lens = view.projectionMatrix;
                if (!InFrame(hero.Chest) || !InFrame(hero.Skull)) ++clipped;
                if (Mathf.Abs(Mathf.DeltaAngle(0, orbit.Yaw)) > .01f || Mathf.Abs(orbit.AimPitch - 8) > .01f)
                    ++drift;
                if (lens.m33 > .001f && lens.m33 < .999f)
                {
                    if (play.Inspecting) ++entering;
                    else ++leaving;
                    if (lens.m33 < .86f)
                    {
                        // Use the actual projected ray, including the blended lens.
                        Vector3 head = view.WorldToScreenPoint(hero.Skull);
                        Ray toHead = view.ScreenPointToRay(head);
                        if (ground.Raycast(toHead, out _, Vector3.Distance(toHead.origin, hero.Skull))) ++hidden;
                    }
                    if (play.Inspecting && !midIn && lens.m33 > .51f)
                    {
                        midIn = true;
                        Shot("tree-enter");
                    }
                    if (!play.Inspecting && !midOut && lens.m33 < .67f)
                    {
                        midOut = true;
                        Shot("tree-leave");
                    }
                }
                perspective = !play.Inspecting && !orbit.HoldHeading && Mathf.Approximately(lens.m33, 0)
                    && Mathf.Approximately(lens.m32, -1) && Clear(hero.Chest) && Clear(hero.Skull);
                side = play.Inspecting && orbit.HoldHeading && Mathf.Approximately(lens.m33, 1);
                // Orthographic rays are parallel. Confirm the intact collider overlaps the
                // chest within the 1.12 m band that the general study cut leaves visible.
                if (side)
                    behindTrunk = trunks.Raycast(new Ray(hero.Chest, -view.transform.forward), out _, 1.12f);
            };
            yield return null;
            Check(perspective, "clear perspective beside spruce");
            yield return Press(Key.V);
            yield return new WaitForSecondsRealtime(.6f);
            Check(side && behindTrunk && entering > 0,
                $"spruce side view {side}, trunk over chest {behindTrunk}, entry frames {entering}");
            Shot("tree-study");
            yield return Press(Key.V);
            yield return new WaitForSecondsRealtime(.6f);
            afterView = null;
            Check(midIn && midOut && hidden == 0, $"spruce slope occluded head for {hidden} transition frames");
            Check(perspective && leaving > 0 && clipped == 0 && drift == 0,
                $"spruce return {perspective}, exit frames {leaving}, clipped {clipped}, aim changes {drift}");
            Shot("tree-return");
            yield return Press(Key.R);
        }
    }
}
