using System.IO;
using System.Text;
using Meadow.Movement;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;

namespace Meadow.Benchmark
{
    public sealed partial class MeadowRun
    {
        MeadowReplay Film => hands ? hands.Replay : null;
        bool Watching => module >= 6 && Film && Film.Playing;
        int films, autoFilms, manualFilms, shownKinds, requestedFor, lastShown, badFrames;
        int filmPhotos, cuts, croppedFlight, frozenFrames, pauses, reversals, accelerated;
        int priorSkips;
        bool skipIssued, trySkip, triedSkip, missedShot, priorFilm, sawFall, sawRise;
        float nextFilmRow, filmStart, maxVelocityError, minDown, longestGap, shotClock;
        Vector3 still, feetAtPause;
        readonly StringBuilder replayLog = new("id,throw,kind,auto,paired,clock,time,x,y,z,vx,vy,vz,contact,waistX,waistY,waistZ\n");

        void ReplayControls()
        {
            var r = Film;
            if (!r || !r.Ready || hands.Active || r.ThrowNumber <= lastShown || r.AutoPending) return;
            if (r.ThrowNumber == requestedFor) return;
            bool unseen = (shownKinds & (1 << (int)r.Subject.Kind)) == 0;
            bool wantMiss = r.Paired && !hands.Pair.LastMatch && !missedShot;
            trySkip = !unseen && !wantMiss && !triedSkip;
            if (!unseen && !wantMiss && !trySkip) return;
            requestedFor = r.ThrowNumber;
            if (trySkip) triedSkip = true;
            Press(GamepadButton.DpadDown, true);
        }

        void WatchFilm(float dt)
        {
            var r = Film;
            if (!r || module < 6) return;
            if (!r.Playing)
            {
                if (priorFilm)
                {
                    if (Time.timeScale != 1 || films != r.Skipped + r.Completed) pauses++;
                    if (r.Automatic && sawFall && sawRise) reversals++;
                    if (r.Automatic && minDown < -2.6f) accelerated++;
                    if (skipIssued && trySkip && lastShown == requestedFor && r.Skipped == priorSkips + 1) cuts++;
                    trySkip = false;
                }
                priorFilm = false;
                return;
            }
            if (films != r.Played)
            {
                films = r.Played;
                lastShown = r.ThrowNumber;
                priorSkips = r.Skipped;
                skipIssued = false;
                if (r.Paired && !r.Automatic && !hands.Pair.InFlight && !hands.Pair.LastMatch &&
                    lastShown == requestedFor) missedShot = true;
                if (r.Automatic) autoFilms++;
                else manualFilms++;
                still = r.Subject.Centre;
                feetAtPause = hero.Feet;
                filmPhotos = 0;
                nextFilmRow = minDown = 0;
                sawFall = sawRise = false;
                shotClock = r.Clock;
                filmStart = Time.time;
                shownKinds |= 1 << (int)r.Subject.Kind;
                results.Add($"Screening {films}, throw {lastShown}, {r.Subject.Kind}, auto {r.Automatic}, paired {r.Paired}, samples {r.Samples}, impact {r.Impact}, duration {F(r.Duration)}");
            }
            if (r.ThrowNumber != hands.Throws || Time.timeScale != 0 || Time.time != filmStart ||
                (still - r.Subject.Centre).sqrMagnitude > .000001f || (hero.Feet - feetAtPause).sqrMagnitude > .000001f) badFrames++;
            if (Offscreen(r.Location) || Offscreen(r.Waist) || Offscreen(r.Waist + Vector3.up * .85f) ||
                r.Paired && Offscreen(r.Partner)) croppedFlight++;
            if (r.Automatic && r.Playhead < r.Impact * Time.fixedDeltaTime)
            {
                var velocity = Vector3.ProjectOnPlane(r.Read(0).Velocity, Vector3.up);
                maxVelocityError = Mathf.Max(maxVelocityError, (r.Horizontal - velocity).magnitude);
                if (r.Vertical.y < -1.4f) sawFall = true;
                minDown = Mathf.Min(minDown, r.Vertical.y);
            }
            if (sawFall && r.Vertical.y > .5f) sawRise = true;
            if (r.Clock >= nextFilmRow || !priorFilm)
            {
                nextFilmRow = r.Clock + .025f;
                var p = r.Location;
                var v = r.Horizontal + r.Vertical;
                var w = r.Waist;
                replayLog.AppendLine(System.FormattableString.Invariant($"{r.Played},{r.ThrowNumber},{r.Subject.Kind},{(r.Automatic ? 1 : 0)},{(r.Paired ? 1 : 0)},{r.Clock:F4},{r.Playhead:F5},{p.x:F4},{p.y:F4},{p.z:F4},{v.x:F4},{v.y:F4},{v.z:F4},{r.Impact},{w.x:F4},{w.y:F4},{w.z:F4}"));
            }
            if (Application.isEditor)
            {
                float step = r.Automatic ? .33f : r.Paired ? .74f : .87f;
                int limit = r.Automatic ? 7 : r.Paired ? 3 : 2;
                if (filmPhotos < limit && r.Clock >= (r.Automatic ? .035f : .30f) + step * filmPhotos)
                {
                    Capture("replay-" + films + "-" + r.Subject.Kind + "-" + F(r.Clock));
                    filmPhotos++;
                }
            }
            if (priorFilm) longestGap = Mathf.Max(longestGap, r.Clock - shotClock);
            shotClock = r.Clock;
            frozenFrames++;
            priorFilm = true;
        }

        void ReplayResults()
        {
            var r = Film;
            if (module < 6 || !r) return;
            File.WriteAllText(Path.Combine(folder, "replay.csv"), replayLog.ToString());
            if (playbackSeconds > 0)
                results.Add($"Playback frames {playbackFrames} in {F(playbackSeconds)} s, rate {F(playbackFrames / playbackSeconds)} fps");
            results.Add($"Replay total {r.Played}, automatic {autoFilms}, manual {manualFilms}, finished {r.Completed}, skipped {r.Skipped}, skipped inputs {cuts}, kinds {shownKinds}, miss {missedShot}");
            results.Add($"Replay samples {frozenFrames}, changed {badFrames}, restore errors {r.RestoreErrors}, pause faults {pauses}, cropped {croppedFlight}, horizontal error {F(maxVelocityError)}, gravity {accelerated}, reversal {reversals}, longest frame {F(longestGap)}");
        }
    }
}
