using System.Collections;
using Meadow.Movement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Meadow.Benchmark
{
    public sealed partial class ValleySmoke
    {
        IEnumerator ThrowsRoute()
        {
            yield return Press(Key.F2);
            yield return new WaitForSeconds(.55f);
            var hands = FindAnyObjectByType<MeadowGrip>();
            var hero = FindAnyObjectByType<ExplorerRagdoll>();
            var view = Camera.main;
            rig = view ? view.GetComponent<OrbitCamera>() : null;
            if (!hands || !hero || !rig || !hands.Replay || !hands.Pair || hands.KickOnly)
            {
                Check(false, "F2 throw fixture missing");
                yield break;
            }

            var film = hands.Replay;
            var pair = hands.Pair;
            bool Visible(Vector3 point)
            {
                var p = view.WorldToViewportPoint(point);
                return p.z > 0 && p.x > 0 && p.x < 1 && p.y > 0 && p.y < 1;
            }

            pad = InputSystem.AddDevice<Gamepad>();
            foreach (var kind in new[] { PropKind.Crate, PropKind.Plank, PropKind.Barrel, PropKind.Stone, PropKind.Ball })
            {
                yield return Press(Key.R);
                var prop = hands.Props.Find(p => p.Kind == kind);
                if (!prop) { Check(false, $"missing {kind}"); continue; }
                bool paired = kind == PropKind.Ball;
                if (!paired)
                {
                    // Use the level grass away from the starting ball. Keep the normal rig and grip.
                    hero.Teleport(new Vector3(0, 0, 2.1f), 0);
                    rig.Snap(0, 8);
                    prop.Body.position = new Vector3(0, .025f, 2.48f + prop.Radius);
                    prop.Body.rotation = Quaternion.identity;
                    prop.Body.linearVelocity = prop.Body.angularVelocity = Vector3.zero;
                    prop.Body.WakeUp();
                }
                yield return new WaitForSeconds(.36f);
                int grabs = hands.Grabs, throws = hands.Throws, skips = film.Skipped, pairs = pair.Finished;
                yield return Press(Key.E);
                float limit = Time.realtimeSinceStartup + 1.5f;
                while (!prop.Held && hands.Item == prop && Time.realtimeSinceStartup < limit) yield return null;
                bool held = hands.Item == prop && prop.Held && hands.Grabs == grabs + 1;
                Check(held, $"{kind} grab {hands.State}, touch {hands.LastTouch:F3} m");
                if (!held) continue;

                rig.AssignedPad = pad;
                var charge = new GamepadState().WithButton(GamepadButton.RightShoulder);
                if (paired)
                {
                    // Loft the ball so its twin lands first. Leave both marks at their normal positions.
                    var aim = charge;
                    aim.rightStick = Vector2.up * .35f;
                    InputSystem.QueueStateEvent(pad, aim);
                    limit = Time.realtimeSinceStartup + .35f;
                    while (rig.AimPitch > 5 && Time.realtimeSinceStartup < limit) yield return null;
                }
                InputSystem.QueueStateEvent(pad, charge);
                yield return new WaitForSeconds(.82f);
                InputSystem.QueueStateEvent(pad, new GamepadState());
                limit = Time.realtimeSinceStartup + 2.2f;
                while (!film.Ready && Time.realtimeSinceStartup < limit) yield return null;
                rig.AssignedPad = null;
                bool recorded = hands.Throws == throws + 1 && hands.LastThrown == prop && !prop.Held &&
                    film.Ready && film.ThrowNumber == hands.Throws && film.Subject == prop && film.Impact > 1 &&
                    film.Paired == paired && !film.AutoPending && !film.Playing &&
                    film.Read(film.Impact).Centre.z > film.Read(0).Centre.z + .3f;
                Check(recorded, $"{kind} launch {hands.LastLaunch}, impact {film.Impact}, samples {film.Samples}");
                if (paired)
                    Check(pair.Finished == pairs + 1 && !pair.LastMatch && pair.DropTime > 0 &&
                        pair.FlyTime > pair.DropTime + Time.fixedDeltaTime && hands.LastAim.y > .05f,
                        $"lofted miss, flight {pair.FlyTime:F3}s vs drop {pair.DropTime:F3}s");
                if (!recorded) continue;

                yield return Press(Key.T);
                var live = prop.Centre;
                int frames = 0, faults = 0, flight = 0;
                float worst = 0, atPeak = float.MaxValue, prior = 0;
                bool up = false, down = false, peak = false;
                float tick = film.Duration / (film.Samples - 1);
                float seconds = Mathf.Clamp(1.45f / Mathf.Max(1, film.Read(0).Velocity.magnitude), .14f, .24f);
                afterView = () =>
                {
                    ++frames;
                    if (film.Playing && film.Playhead < (film.Impact - 1) * tick)
                    {
                        ++flight;
                        int i = Mathf.Min((int)(film.Playhead / tick), film.Impact - 2);
                        var v = Vector3.Lerp(film.Read(i).Velocity, film.Read(i + 1).Velocity, film.Playhead / tick - i);
                        float pixels = .5f * view.pixelHeight * view.projectionMatrix.m11 * seconds;
                        var expected = new Vector2(Vector3.Dot(v, view.transform.right), -v.y) * pixels;
                        var shown = film.ComponentPixels;
                        worst = Mathf.Max(worst, (shown - expected).magnitude);
                        if (paired)
                        {
                            if (!up && shown.y < -6) { Shot("loft-1-up"); up = true; }
                            if (!peak && up && prior < 0 && shown.y >= 0)
                            {
                                atPeak = Mathf.Abs(shown.y);
                                Shot("loft-2-apex");
                                peak = true;
                            }
                            if (!down && peak && shown.y > 15) { Shot("loft-3-down"); down = true; }
                            prior = shown.y;
                        }
                    }
                    if (!film.Playing || Time.timeScale != 0 || (prop.Centre - live).sqrMagnitude > .000001f ||
                        !Visible(film.Location) || !Visible(film.Waist) || paired && !Visible(film.Partner) ||
                        Mathf.Abs(view.projectionMatrix.m33 - 1) > .001f) ++faults;
                };
                yield return new WaitForSecondsRealtime(.56f);
                if (paired)
                {
                    Shot("throw-" + kind);
                    limit = Time.realtimeSinceStartup + 2;
                    while (!down && film.Playing && Time.realtimeSinceStartup < limit) yield return null;
                    Check(up && peak && down && atPeak < 2, $"loft reversal {up}/{peak}/{down}, apex {atPeak:F2}px");
                }
                afterView = null;
                Check(flight > 0 && worst < .25f, $"{kind} component error {worst:F3}px across {flight} frames");
                Check(film.Playing && !film.Automatic && frames > 0 && faults == 0 && film.Playhead > 0 &&
                    film.Location.z > film.Read(0).Centre.z + .05f &&
                    (!paired || film.Location.y > film.Partner.y + .03f),
                    $"{kind} replay at {film.Playhead:F3}s, {frames} frames, {faults} faults");
                if (!film.Playing) continue;
                if (!paired) Shot("throw-" + kind);
                yield return null;
                if (kind == PropKind.Crate)
                {
                    float aspect = view.aspect;
                    view.aspect = 4f / 3;
                    yield return null;
                    yield return null;
                    Check(Visible(film.Location) && Visible(film.Waist) &&
                        Mathf.Abs(view.projectionMatrix.m11 / view.projectionMatrix.m00 - view.aspect) < .01f,
                        "manual replay refits to 4:3");
                    view.ResetAspect();
                    yield return null;
                    yield return null;
                    Check(Mathf.Abs(view.aspect - aspect) < .01f, $"restored aspect {view.aspect:F3}");
                }
                yield return Press(Key.T);
                Check(!film.Playing && film.Skipped == skips + 1 && film.RestoreErrors == 0 && Time.timeScale == 1,
                    $"{kind} skip {film.Skipped}, restore errors {film.RestoreErrors}");
            }
            if (film.Playing || film.AutoPending || hands.Active) yield return Press(Key.R);
            if (!film.Ready) yield break;
            rig.AssignedPad = pad;
            InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.DpadDown));
            yield return null;
            InputSystem.QueueStateEvent(pad, new GamepadState());
            yield return new WaitForSecondsRealtime(.23f);
            Check(film.Playing && !film.Automatic, "D-pad down replays the last miss");
            film.enabled = false;
            rig.AssignedPad = null;
            yield return null;
            Check(!film.Playing && !film.Ready && Time.timeScale == 1 && film.RestoreErrors == 0 &&
                view.projectionMatrix.m33 == 0, "disabling replay restores time and camera");
            film.enabled = true;
        }
    }
}
