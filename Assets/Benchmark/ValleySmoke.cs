using System;
using System.Collections;
using System.IO;
using Meadow.Movement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Meadow.Benchmark
{
    // Opt-in, bounded input check. Use a fresh directory. Capture the rendered frame including OnGUI.
    [DefaultExecutionOrder(600)]
    public sealed partial class ValleySmoke : MonoBehaviour
    {
        // ValleyPlay restores perspective in Update, then applies the study lens in LateUpdate (310).
        System.Action afterView;
        void LateUpdate() => afterView?.Invoke();

        Keyboard keyboard;
        InputSettings.BackgroundBehavior focusPolicy;
#if UNITY_EDITOR
        InputSettings.EditorInputBehaviorInPlayMode inputPolicy;
#endif
        Gamepad pad;
        OrbitCamera rig;
        string folder;
        float started;
        int rate, errors;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        MeadowMovie movie;
#endif
        enum Route { Valley, Edges, Throws, Drive }
        bool done;
        Route route;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void CommandLine()
        {
            if (Application.isEditor) return;
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++)
            {
                if (args[i] == "-valleySmoke") { Launch(args[i + 1]); return; }
                if (args[i] == "-valleyEdges") { Edges(args[i + 1]); return; }
                if (args[i] == "-valleyDrive") { Drive(args[i + 1]); return; }
                if (args[i] == "-valleyThrows") { Throws(args[i + 1]); return; }
            }
        }

        public static string Launch(string directory) => Begin(directory, Route.Valley);
        public static string Edges(string directory) => Begin(directory, Route.Edges);
        public static string Drive(string directory) => Begin(directory, Route.Drive);
        public static string Throws(string directory) => Begin(directory, Route.Throws);

        static string Begin(string directory, Route route)
        {
            if (!Application.isPlaying || FindAnyObjectByType<ValleySmoke>() || File.Exists(Path.Combine(directory, "log.txt")))
                throw new InvalidOperationException("Use a new folder and a fresh play session.");
            Directory.CreateDirectory(directory);
            var go = new GameObject("Valley smoke");
            DontDestroyOnLoad(go);
            var test = go.AddComponent<ValleySmoke>();
            test.folder = directory;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            test.movie = MeadowMovie.Tour(go, directory);
#endif
            test.route = route;
            return directory;
        }

        void Check(bool ok, string text)
        {
            if (!ok) ++errors;
            File.AppendAllText(Path.Combine(folder, "log.txt"), $"{Time.realtimeSinceStartup-started:F2} {(ok ? "OK" : "FAIL")} {text}\n");
        }

        void Shot(string name) => ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));

        IEnumerator Press(Key key)
        {
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        IEnumerator RunAndRecover(ExplorerRagdoll hero)
        {
            var start = hero.Feet;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.LeftShift));
            yield return new WaitForSeconds(.63f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.LeftShift, Key.Space));
            yield return new WaitForSeconds(.12f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.LeftShift));
            yield return new WaitForSeconds(.25f);
            Check(!hero.Grounded && hero.Feet.y > start.y + .3f && hero.Feet.z > start.z + 2.2f,
                $"running jump {hero.Feet}");
            Shot("04b-jump");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return new WaitForSeconds(.66f);
            yield return Press(Key.Q);
            yield return new WaitForSeconds(.65f);
            Check(hero.Limp, $"trip {hero.Feet}");
            Shot("04c-tumble");
            yield return new WaitForSeconds(1.85f);
            Check(!hero.Limp && !hero.Rising && hero.Grounded && hero.Skull.y > hero.Chest.y &&
                hero.Feet.z > start.z + 1, $"recovered {hero.Feet}");
            Shot("04d-recover");
        }

        IEnumerator Start()
        {
            started = Time.realtimeSinceStartup;
            rate = Application.targetFrameRate;
            Application.targetFrameRate = 60;
            if (!Application.isEditor) Application.runInBackground = true;
            // Unity routes queued keys to the Editor while the Game tab is unfocused.
            // Use the same routing as MeadowRun for the lifetime of the synthetic devices.
            focusPolicy = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            inputPolicy = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            ValleyKeys.TestDevice = keyboard = InputSystem.AddDevice<Keyboard>();
            Check(true, $"{Application.unityVersion} {Application.platform} {Screen.width}x{Screen.height}");
            yield return new WaitForSeconds(.3f);
            if (route != Route.Valley)
            {
                if (route == Route.Drive) yield return DriveRoute();
                else if (route == Route.Edges) yield return EdgesRoute();
                else yield return ThrowsRoute();
                Finish();
                yield break;
            }
            if (Application.isEditor) yield return Press(Key.F1);
            float wait = Time.realtimeSinceStartup + 5;
            while (!FindAnyObjectByType<ValleyPlay>() && Time.realtimeSinceStartup < wait) yield return null;
            yield return new WaitForSeconds(1f);
            var play = FindAnyObjectByType<ValleyPlay>();
            Check(play && play.Reveal < 0, "FirstKick active");
            if (!play) { Finish(); yield break; }
            var hero = FindAnyObjectByType<ExplorerRagdoll>();
            var hands = FindAnyObjectByType<MeadowGrip>();
            var ball = hands.Props[0];
            var contact = ball.GetComponent<ContactForces>();
            Shot("01-hall");
            Check(hero.Grounded && !hands.Active, $"ready {hero.Feet} ball {ball.Centre}");
            yield return Press(Key.G);
            yield return new WaitForSeconds(.63f);
            Shot("02-colour");
            Check(hero.BootHits == 1 && play.Reveal > 0 && play.Reveal < 1, $"kick {hero.BootHits} reveal {play.Reveal} ball {ball.Centre}");
            yield return new WaitForSeconds(1.52f);
            Shot("03-wave");
            yield return new WaitForSeconds(2.9f);
            Check(play.Reveal == 1 && hands.Props[1].isActiveAndEnabled, "full colour and restored props");
            Shot("04-meadow");
            yield return RunAndRecover(hero);
            yield return Press(Key.R);
            yield return new WaitForSeconds(.55f);
            Check(play.Reveal < 0 && hands.KickOnly, $"R rearmed, reveal {play.Reveal} feet {hero.Feet}");
            yield return Press(Key.V);
            yield return new WaitForSeconds(.61f);
            yield return Press(Key.C);
            yield return new WaitForSeconds(.14f);
            Check(play.Inspecting && play.ShowingForces && play.Reveal < 0 && contact.Supported &&
                Mathf.Abs(contact.Support.y + ball.Body.mass * Physics.gravity.y) < 1 && contact.Actor.magnitude < .02f,
                $"side view, rest support {contact.Support}, friction {contact.Friction}");
            Shot("05-forces");
            yield return Press(Key.C);
            yield return Press(Key.G);
            yield return new WaitForSeconds(.36f);
            Check(!play.ShowingForces && hero.BootHits == 2 && !contact.Supported && ball.Body.linearVelocity.z > 1,
                $"in flight, kick {hero.BootHits} feet {hero.Feet} ball {ball.Centre} v {ball.Body.linearVelocity} N {contact.Support}");
            Shot("06-flight");
            yield return new WaitForSeconds(.45f);
            yield return Press(Key.V);
            yield return new WaitForSeconds(.57f);
            Check(!play.Inspecting && !Camera.main.GetComponent<OrbitCamera>().HoldHeading,
                "back to perspective");
            yield return Press(Key.F2);
            yield return new WaitForSeconds(.56f);
            play = FindAnyObjectByType<ValleyPlay>();
            hands = FindAnyObjectByType<MeadowGrip>();
            Check(play && play.Reveal == 1 && FindObjectsByType<MeadowMovementTest>().Length == 1, "F2 single Meadow");
            yield return Press(Key.E);
            yield return new WaitForSeconds(.88f);
            Check(hands && hands.Active && hands.Item.Held, "grab after re-entry");
            yield return Press(Key.V);
            yield return Press(Key.C);
            yield return new WaitForSeconds(.64f);
            Shot("07-hold");
            rig = FindAnyObjectByType<OrbitCamera>();
            var pair = FindAnyObjectByType<MeadowPair>();
            Check(hands && hands.HandForce.y > 0 && play.ShowingForces, $"hand force {hands.HandForce}");
            pad = InputSystem.AddDevice<Gamepad>();
            rig.AssignedPad = pad;
            InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.RightShoulder));
            yield return new WaitForSeconds(.88f);
            InputSystem.QueueStateEvent(pad, new GamepadState());
            yield return new WaitForSeconds(.19f);
            Check(hands.Throws == 1 && pair.InFlight && hands.HandForce.sqrMagnitude == 0 &&
                Vector3.Dot(hands.LastAim, Vector3.forward) > .999f, $"side throw {hands.LastAim} paired {pair.Releases}");
            Shot("07b-flight-force");
            yield return new WaitForSecondsRealtime(.42f);
            Check(pair.Finished == 1 && pair.DropTime > 0 && pair.FlyTime > 0 &&
                Mathf.Abs(pair.DropTime - pair.FlyTime) <= Time.fixedDeltaTime + .0001f,
                $"landing {pair.FlyTime:F3}s vs {pair.DropTime:F3}s on marks {pair.LastMatch}");
            rig.AssignedPad = null;
            InputSystem.RemoveDevice(pad);
            pad = null;
            yield return Screening(hands.Replay, pair, play);
            yield return Press(Key.F3);
            yield return new WaitForSeconds(.6f);
            var driver = FindAnyObjectByType<PassDriver>();
            var bridge = FindAnyObjectByType<RopePass>();
            Check(driver && driver.Truck && bridge, "F3 driver and bridge");
            if (!driver || !driver.Truck || !bridge) { Finish(); yield break; }
            var truck = driver.Truck;
            Shot("08-pass");
            var sound = truck.GetComponent<PassSound>();
            Check(sound && sound.DeckKnocks == 0, "no timber knocks at spawn");
            Check(truck.GroundedWheels == 4, $"spawn {truck.Body.position} grounded {truck.GroundedWheels}");
            int frames = 0, low = 4;
            float peak = 0, begin = Time.time, real = Time.realtimeSinceStartup;
            bool middle = false;
            driver.SmokeDrive(7);
            while (Time.time - begin < 7.5f && truck.Body.position.z < 25)
            {
                if (truck.Body.position.z > -2) low = Mathf.Min(low, truck.GroundedWheels);
                peak = Mathf.Max(peak, bridge.Sag);
                if (!middle && truck.Body.position.z > 9) { Shot("09-span"); middle = true; }
                ++frames;
                yield return null;
            }
            float fps = frames / (Time.realtimeSinceStartup - real);
            Check(middle && low == 4 && peak > .04f && peak < .14f && truck.Body.position.z > 23.77f && truck.GroundedWheels == 4,
                $"cross {truck.Body.position} peak {peak:F4}m min wheels {low}, {fps:F1} fps capped, {frames} frames");
            Check(sound && sound.DeckKnocks >= 4 && sound.DeckKnocks < 30, $"timber joints {sound?.DeckKnocks}");
            Shot("10-bank");
            yield return Press(Key.R);
            yield return new WaitForSeconds(.62f);
            Check(bridge.Sag < .005f && Mathf.Abs(truck.Body.position.z + 19) < .3f, $"bridge reset {truck.Body.position}");
            yield return Press(Key.F1);
            yield return new WaitForSeconds(1.12f);
            play = FindAnyObjectByType<ValleyPlay>();
            Check(play && play.Reveal < 0 && FindObjectsByType<Camera>().Length == 1, "F1 single prologue camera");
            Finish();
        }

        void Update()
        {
            if (!done && Time.realtimeSinceStartup - started > 48) { Check(false, "timeout"); Finish(); }
        }

        void Finish()
        {
            done = true;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (movie) movie.Flush();
#endif
            File.WriteAllText(Path.Combine(folder, "end.txt"), $"errors {errors}");
            if (!Application.isEditor) Application.Quit(errors == 0 ? 0 : 1);
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (rig && rig.AssignedPad == pad) rig.AssignedPad = null;
            if (pad != null && pad.added) InputSystem.RemoveDevice(pad);
            if (ValleyKeys.TestDevice == keyboard) ValleyKeys.TestDevice = null;
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.backgroundBehavior = focusPolicy;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = inputPolicy;
#endif
            Application.targetFrameRate = rate;
        }
    }
}
