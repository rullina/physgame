using System.IO;
using System.Text;
using Meadow.Movement;
using UnityEngine;

namespace Meadow.Benchmark
{
    public sealed partial class MeadowRun
    {
        int starts, readResults, levelPairs, matchedLevels, early, late, missed, falseSuccess, seen, cropped, obscured;
        int images, photoCases, overlapped, alignmentChecks;
        float minSpacing = float.PositiveInfinity, worstScale, releaseAlignment;
        bool levelAttempt, poseCase;
        float peakPlanar, peakDrop, peakDelta, peakHeight, peakLaunch, launchSpeed;
        Vector3 shoot;
        MeadowPair pair;
        readonly StringBuilder flightRows = new("release,time,fx,fy,fz,vx,vy,vz,dx,dy,dz,thrownHit,droppedHit\n");

        void PairTick()
        {
            if (module < 5 || !hands || !hands.Pair) return;
            pair = hands.Pair;
            bool justLaunched = starts != pair.Releases;
            if (justLaunched)
            {
                starts = pair.Releases;
                var v = hands.LastLaunch;
                launchSpeed = v.magnitude;
                levelAttempt = Mathf.Abs(hands.LastAim.y) < .0001f;
                poseCase = photoCases < 2 || !levelAttempt || (launchSpeed > 9 && matchedLevels == 0);
                if (levelAttempt)
                {
                    levelPairs++;
                    peakHeight = Mathf.Max(peakHeight, Mathf.Abs(pair.DropPoint.y - pair.LaunchPoint.y));
                    peakLaunch = Mathf.Max(peakLaunch, Mathf.Abs(v.y), pair.Twin.Body.linearVelocity.magnitude);
                }
                shoot = new Vector3(v.x, 0, v.z);
                if (poseCase) photoCases++;
                images = 0;
            }
            if (pair.InFlight || readResults != pair.Finished)
            {
                var f = pair.Flyer.Centre;
                var d = pair.Twin.Centre;
                var velocity = justLaunched ? hands.LastLaunch : pair.Flyer.Body.linearVelocity;
                float t = Time.fixedTime - pair.StartTime;
                flightRows.AppendLine(System.FormattableString.Invariant($"{starts},{t:F3},{f.x:F4},{f.y:F4},{f.z:F4},{velocity.x:F5},{velocity.y:F5},{velocity.z:F5},{d.x:F4},{d.y:F4},{d.z:F4},{pair.FlyTime:F3},{pair.DropTime:F3}"));
                if (levelAttempt && pair.FlyTime < 0)
                {
                    velocity.y = 0;
                    peakPlanar = Mathf.Max(peakPlanar, (velocity - shoot).magnitude);
                }
                if (levelAttempt && pair.DropTime < 0)
                {
                    var drift = d - pair.DropPoint;
                    drift.y = 0;
                    peakDrop = Mathf.Max(peakDrop, drift.magnitude);
                }
            }
            if (readResults == pair.Finished) return;
            readResults = pair.Finished;
            if (pair.FlyTime >= 0) MarkLanding(pair.Flyer, pair.StartTime + pair.FlyTime - Time.fixedDeltaTime);
            if (pair.DropTime >= 0) MarkLanding(pair.Twin, pair.StartTime + pair.DropTime - Time.fixedDeltaTime);
            float diff = pair.FlyTime - pair.DropTime;
            bool haveBoth = pair.FlyTime >= 0 && pair.DropTime >= 0;
            if (levelAttempt)
            {
                if (!haveBoth) missed++;
                if (pair.LastMatch) matchedLevels++;
                if (diff < -.0201f) early++;
                if (diff > .0201f) late++;
                peakDelta = Mathf.Max(peakDelta, Mathf.Abs(diff));
            }
            if (pair.LastMatch && (!haveBoth || Mathf.Abs(diff) > .0201f ||
                Vector3.Distance(pair.FirstHit, MeadowPair.FarMark) > .68f ||
                Vector3.Distance(pair.SecondHit, MeadowPair.CloseMark) > .68f)) falseSuccess++;
            results.Add($"Pair {starts} level {levelAttempt}, speed {F(launchSpeed)}, contact {F(pair.FlyTime)} / {F(pair.DropTime)} s, delta {F(diff)}, near {pair.SecondHit:F3}, far {pair.FirstHit:F3}, flowers {pair.LastMatch}");
        }

        void WatchPair()
        {
            if (module < 5 || !pair || starts == 0) return;
            if (pair.InFlight && levelAttempt)
            {
                seen++;
                if (Cropped(pair.Flyer) || Cropped(pair.Twin)) cropped++;
                var a = view.WorldToScreenPoint(pair.Flyer.Centre);
                var b = view.WorldToScreenPoint(pair.Twin.Centre);
                float radius = pair.Flyer.Radius;
                float span = view.WorldToScreenPoint(pair.Flyer.Centre + view.transform.right * radius).x - a.x +
                             view.WorldToScreenPoint(pair.Twin.Centre + view.transform.right * radius).x - b.x;
                float gap = Vector2.Distance(a, b) / Mathf.Max(1, span);
                minSpacing = Mathf.Min(gap, minSpacing);
                if (Time.fixedTime - pair.StartTime < .08f)
                {
                    worstScale = Mathf.Max(worstScale, Mathf.Abs(1 - a.z / b.z));
                    releaseAlignment = Mathf.Max(releaseAlignment, Mathf.Abs(a.y - b.y) / Screen.height);
                    alignmentChecks++;
                }
                if (gap < 1) overlapped++;
                if (!Visible(pair.Flyer) || !Visible(pair.Twin)) obscured++;
            }
            if (Application.isEditor && poseCase && images < 5 && pair.Twin.gameObject.activeSelf &&
                Time.fixedTime - pair.StartTime >= .02f + images * .16f)
            {
                Capture("pair-" + starts + "-" + F(elapsed));
                images++;
            }

            bool Cropped(CarryProp ball)
            {
                var right = view.transform.right * ball.Radius;
                var up = view.transform.up * ball.Radius;
                return Offscreen(ball.Centre - right) || Offscreen(ball.Centre + right) ||
                    Offscreen(ball.Centre - up) || Offscreen(ball.Centre + up);
            }

            bool Visible(CarryProp p)
            {
                var from = view.transform.position;
                var direction = p.Centre - from;
                return Physics.Raycast(from, direction.normalized, out var hit, direction.magnitude + .02f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.rigidbody == p.Body;
            }
        }

        void PairResults()
        {
            if (module < 5 || !pair) return;
            File.WriteAllText(Path.Combine(folder, "flight.csv"), flightRows.ToString());
            results.Add($"Pair level {levelPairs} of {starts}, finished {readResults}, matches {matchedLevels}/{pair.Matches}, false {falseSuccess}, early {early} late {late} missing {missed}");
            results.Add($"Pair max height gap {F(peakHeight)} m, launch error {F(peakLaunch)}, planar drift {F(peakPlanar)} m/s, fall drift {F(peakDrop)} m, time gap {F(peakDelta)} s, cropped {cropped}/{seen}, center blocked {obscured}, overlap {overlapped}, spacing {F(minSpacing)}, size difference {F(worstScale)}, release offset {F(releaseAlignment)} on {alignmentChecks} samples");
        }
    }
}
