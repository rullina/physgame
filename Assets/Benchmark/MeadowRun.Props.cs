using System.Collections.Generic;
using Meadow.Movement;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;

namespace Meadow.Benchmark
{
    public sealed partial class MeadowRun
    {
        sealed class ItemStats
        {
            public int Tries, Catches, Shots, Drops, Hits, Still, Framed, Visible, Asleep;
            public float FullSpeed, Rebound, Rise, SoftBounce, DropRise, PeakSpin, Turn, Travel, EndSpin, Reach, Hidden;
        }

        readonly Dictionary<PropKind, ItemStats> byKind = new();
        CarryProp intended, airborne;
        bool propTrial, setDown, clearedBall, greeted, measuredEnd;
        int currentTrial = -1, propImage, wrongItem, launchContacts, launchReturns;
        float headingAtLift, landY, after, blockedSince;
        Vector3 carriedFrom;

        ItemStats For(CarryProp p)
        {
            if (!byKind.TryGetValue(p.Kind, out var stats))
                byKind[p.Kind] = stats = new ItemStats();
            return stats;
        }

        bool PropRoute(float t)
        {
            // Six passes exercise the existing pickup, turn, jump, trip and throw routes.
            int id = (trial + round - 1) % 13;
            propTrial = id < 10;
            if (!propTrial)
            {
                pattern = (id - 10 + 3 * (trial / 13) + round - 1) % 8;
                if (module >= 5)
                    pattern = id == 10 ? 2 : id == 11 ? (trial < 13 ? 0 : 8) : (trial < 13 ? 3 : 4);
                return false;
            }
            if (currentTrial != trial)
            {
                currentTrial = trial;
                intended = hands.Props[id % 5];
                setDown = id >= 5 && (trial / 13 + round) % 2 == 1;
                measuredEnd = clearedBall = greeted = false;
                propImage = 0;
                airborne = null;
                headingAtLift = 0;
            }
            if (t < .22f) return true;
            if (t < 1.68f)
            {
                var destination = intended.Centre;
                bool detour = intended.Kind == PropKind.Barrel && !clearedBall;
                if (detour) destination = new Vector3(1.09f, 0, -.59f);
                var delta = destination - hero.Feet;
                delta.y = 0;
                float gap = delta.magnitude;
                if (detour && gap < .30f) clearedBall = true;
                float stop = detour ? .06f : intended.Radius + .39f;
                if (intended.Kind == PropKind.Ball) return true;
                var local = Quaternion.Euler(0, -orbit.Yaw, 0) * delta;
                var walk = Mathf.Clamp01((gap - stop) * 1.7f);
                if (walk > .04f)
                    sample.leftStick = new Vector2(local.x, local.z).normalized * Mathf.Lerp(.16f, 1, walk);
                float aim = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
                if (Mathf.Abs(aim) > 2 && gap > .28f)
                    sample.rightStick = Vector2.right * (Mathf.Sign(aim) * Mathf.Lerp(.16f, 1, Mathf.Abs(aim) / 26));
            }
            if (t is >= 1.76f and < 1.96f)
            {
                Press(GamepadButton.West, true);
                if (!greeted) { For(intended).Tries++; greeted = true; }
            }
            if (t is >= 2.90f and < 3.60f && id >= 5)
            {
                sample.rightStick = Vector2.right * .64f;
                sample.leftStick = Vector2.down * .49f;
            }
            if (setDown)
            {
                if (t is >= 4.67f and < 4.84f && hands.Active) Press(GamepadButton.West, true);
            }
            else Press(GamepadButton.RightShoulder, t is >= 3.77f and < 4.75f);
            return true;
        }

        void CheckPickup(CarryProp p)
        {
            if (p != intended) { wrongItem++; return; }
            var stats = For(p);
            stats.Catches++;
            stats.Reach = Mathf.Max(stats.Reach, hands.LastReachTime);
            blockedSince = -1;
            headingAtLift = orbit.Yaw;
            carriedFrom = hero.Feet;
        }

        void LaunchProp(CarryProp p, Vector3 velocity)
        {
            var stats = For(p);
            stats.Shots++;
            if (hands.LastCharge >= .98f)
                stats.FullSpeed = Mathf.Max(stats.FullSpeed, (velocity - hands.LastCarrier).magnitude);
            BeginLanding(p);
        }

        void BeginLanding(CarryProp p)
        {
            airborne = p;
            launchContacts = p.GroundContacts;
            launchReturns = p.Returns;
            after = -1;
        }

        void WatchProps()
        {
            if (movementBlock || !propTrial || !intended) return;
            float t = actionTime;
            var p = intended;
            var stats = For(p);
            if (hands.Item == p && p.Held)
            {
                stats.Turn = Mathf.Max(stats.Turn, Mathf.Abs(Mathf.DeltaAngle(headingAtLift, orbit.Yaw)));
                stats.Travel = Mathf.Max(stats.Travel, Vector3.Distance(carriedFrom, hero.Feet));
                // Score sustained sight of each load after the reach, including turning and charging.
                if (t > 3.12f)
                {
                    stats.Framed++;
                    var eye = view.transform.position;
                    var direction = p.Centre - eye;
                    if (!Offscreen(p.Centre) && Physics.Raycast(eye, direction.normalized, out var hit,
                        direction.magnitude + .02f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                        hit.rigidbody == p.Body)
                    {
                        stats.Visible++;
                        blockedSince = -1;
                    }
                    else
                    {
                        if (blockedSince < 0) blockedSince = elapsed;
                        stats.Hidden = Mathf.Max(stats.Hidden, elapsed - blockedSince);
                    }
                }
            }
            if (setDown && !hands.Active && t > 4.67f && !airborne && pad.buttonWest.wasPressedThisFrame)
            {
                stats.Drops++;
                BeginLanding(p);
            }
            if (airborne && airborne == p && p.Returns == launchReturns)
            {
                stats.PeakSpin = Mathf.Max(stats.PeakSpin, p.Body.angularVelocity.magnitude);
                if (after < 0 && p.GroundContacts > launchContacts)
                {
                    after = elapsed;
                    stats.Hits++;
                    landY = p.GroundY;
                    if (module >= 4)
                    {
                        firstKind = p.Kind;
                        awaiting = p.GroundTime;
                    }
                    stats.Rebound = Mathf.Max(stats.Rebound, p.GroundSpeed);
                    if (setDown) stats.SoftBounce = Mathf.Max(0, p.GroundSpeed);
                }
                if (after >= 0 && elapsed - after < .50f)
                {
                    stats.Rise = Mathf.Max(stats.Rise, p.Centre.y - landY);
                    if (setDown) stats.DropRise = Mathf.Max(stats.DropRise, p.Centre.y - landY);
                }
                if (setDown && t > 6.56f && !measuredEnd)
                {
                    if (p.Body.IsSleeping()) stats.Asleep++;
                    stats.EndSpin = Mathf.Max(stats.EndSpin, p.Body.angularVelocity.magnitude);
                    if (p.Body.angularVelocity.magnitude < .45f && p.Body.linearVelocity.magnitude < .25f)
                        stats.Still++;
                    measuredEnd = true;
                }
            }
            if (!Application.isEditor || (trial >= 10 && !setDown) || propImage >= 4) return;
            float shot = propImage switch { 0 => 1.98f, 1 => 3.55f, 2 => 4.68f, _ => 5.30f };
            if (setDown && propImage == 3) shot = 6.40f;
            if (t >= shot)
            {
                Capture(p.Kind + "-" + F(elapsed));
                propImage++;
            }
        }

        void PropResults()
        {
            foreach (var pair in byKind)
            {
                var s = pair.Value;
                results.Add($"{pair.Key} caught {s.Catches}/{s.Tries}, turn {F(s.Turn)} deg, travel {F(s.Travel)} m, full {F(s.FullSpeed)} m/s, released {s.Shots}+{s.Drops}, first contacts {s.Hits}, rebound {F(s.Rebound)} m/s and {F(s.Rise)} m, spin {F(s.PeakSpin)}, drop rebound {F(s.SoftBounce)} m/s and {F(s.DropRise)} m, still after drop {s.Still}/{s.Drops} peak end {F(s.EndSpin)}, sleeping {s.Asleep}, reach {F(s.Reach)} s, visible {s.Visible}/{s.Framed} max hidden {F(s.Hidden)} s");
            }
            results.Add($"Wrong prop {wrongItem}");
        }
    }
}
