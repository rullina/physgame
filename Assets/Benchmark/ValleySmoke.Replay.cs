using System.Collections;
using Meadow.Movement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Meadow.Benchmark
{
    public sealed partial class ValleySmoke
    {
        IEnumerator Screening(MeadowReplay film, MeadowPair pair, ValleyPlay play)
        {
            float limit = Time.realtimeSinceStartup + 1.45f;
            while (!film.Playing && Time.realtimeSinceStartup < limit) yield return null;
            Check(pair.LastMatch && film.Playing && film.Automatic && film.Paired && film.Impact > 1,
                $"first pair, match {pair.LastMatch}, auto {film.Automatic}, samples {film.Samples}, impact {film.Impact}");
            if (!film.Playing) yield break;
            var view = Camera.main;
            var shot = film.Subject.Centre;
            var velocity = Vector3.ProjectOnPlane(film.Read(0).Velocity, Vector3.up);
            bool crest = false, bounced = false;
            int frames = 0, failures = 0;
            float worst = 0, fall = 0, rise = 0, gap = 0, clock = 0;
            bool Inside(Vector3 point)
            {
                var p = view.WorldToViewportPoint(point);
                return p.x > .02f && p.x < .98f && p.y > .02f && p.y < .98f && p.z > 0;
            }
            afterView = () =>
            {
                if (!film.Playing) return;
                ++frames;
                if (film.Playhead < film.Impact * Time.fixedDeltaTime)
                {
                    fall = Mathf.Min(fall, film.Vertical.y);
                    worst = Mathf.Max(worst, (velocity - film.Horizontal).magnitude);
                    gap = Mathf.Max(gap, Mathf.Abs(film.Location.y - film.Partner.y));
                }
                if (Mathf.Abs(Time.timeScale) > 0 || (film.Subject.Centre - shot).sqrMagnitude > .000001f ||
                    !Inside(film.Waist) || !Inside(film.Location) || !Inside(film.Partner) ||
                    Mathf.Abs(view.projectionMatrix.m33 - 1) > .001f) failures++;
                if (!crest && film.Clock > 1.28f) { Shot("07c-replay"); crest = true; }
                if (fall < -1 && film.Vertical.y > .4f)
                {
                    rise = Mathf.Max(rise, film.Vertical.y);
                    if (!bounced) { Shot("07d-bounce"); bounced = true; }
                }
                clock = film.Clock;
            };
            while (film.Playing) yield return null;
            afterView = null;
            Check(frames > 5 && failures == 0 && fall < -2.6f && bounced && worst < .01f && gap < .035f,
                $"replay {frames} frames, faults {failures}, vx error {worst:F4} m/s, vy {fall:F2} to {rise:F2}, gap {gap:F4} m");
            Check(film.Completed == 1 && film.RestoreErrors == 0 && Time.timeScale == 1 && play.Inspecting &&
                Mathf.Abs(clock - (film.Duration / MeadowReplay.Rate + .2f)) < .28f,
                $"auto end {clock:F3}s, restored {film.RestoreErrors} errors");
            yield return Press(Key.T);
            yield return new WaitForSecondsRealtime(.3f);
            Check(film.Playing && !film.Automatic, "manual replay");
            yield return Press(Key.T);
            yield return null;
            Check(!film.Playing && film.Skipped == 1 && film.RestoreErrors == 0 && Time.timeScale == 1 &&
                play.ShowingForces && rig.HoldHeading, "manual skip preserves force view");
            yield return Press(Key.V);
            yield return new WaitForSecondsRealtime(.6f);
            yield return Press(Key.T);
            yield return new WaitForSecondsRealtime(.18f);
            yield return Press(Key.R);
            Check(!film.Playing && !film.Ready && !rig.HoldHeading && !play.Inspecting && Time.timeScale == 1 &&
                film.RestoreErrors == 0, "R during replay clears only the clip and resets Meadow");
        }
    }
}
