#if PHYSGAME_TRIALS
#if PHYS_ALINE
using System.Reflection;
using Drawing;
using Meadow.Demo;
using Meadow.Movement;
using Meadow.Ui;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Physgame.Trials
{
    // Apply the display choice after WindTrial (250), before BoxDemo.LateUpdate.
    [DefaultExecutionOrder(260), DisallowMultipleComponent]
    public sealed class VectorTrial : MonoBehaviour
    {
        const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
        static readonly FieldInfo Playing = typeof(WindTrial).GetField("playing", Private);
        static readonly FieldInfo View = typeof(BoxDemo).GetField("mode", Private);
        const int Motion = 1, Off = 3;
        static readonly Color Mint = new Color32(0x65, 0xff, 0xeb, 255);
        static readonly Color Shadow = new Color32(12, 28, 40, 255);
        WindTrial wind;
        BoxDemo demo;
        OrbitCamera orbit;
        bool active, aline = true, visible = true;

        void OnEnable()
        {
            active = false;
            wind = GetComponent<WindTrial>();
            demo = FindAnyObjectByType<BoxDemo>();
            orbit = FindAnyObjectByType<OrbitCamera>();
            if (!wind || !demo || !orbit || Playing == null || View == null)
            {
                Debug.LogError("VectorTrial needs Meadow's wind trial, crate, camera and view controls.");
                enabled = false;
            }
        }

        void Update()
        {
            bool wasActive = active;
            active = wind && wind.isActiveAndEnabled && demo && demo.Box && orbit && (bool)Playing.GetValue(wind);
            if (!active) return; // WindTrial restores the original view on slopes and on exit.

            var keys = Keyboard.current;
            var pad = Gamepad.current;
            bool toggle = (keys != null && keys.vKey.wasPressedThisFrame) ||
                          (pad != null && pad.leftShoulder.wasPressedThisFrame);
            bool compare = keys != null && keys.nKey.wasPressedThisFrame;
            if (toggle) visible = !visible;
            if (compare) { aline = !aline; visible = true; }
            if (!wasActive || toggle || compare)
                View.SetValue(demo, visible && !aline ? Motion : Off);
        }

        void LateUpdate()
        {
            if (!active || !visible || !aline || !demo || !demo.Box || !orbit) return;
            var box = demo.Box;
            var v = box.linearVelocity;
            float speed = v.magnitude;
            if (speed <= .15f) return;

            // Same threshold, height, scale and cap as BoxDemo. Both legs share the cap.
            var origin = box.transform.position + Vector3.up * .9f;
            var span = Vector3.ClampMagnitude(v * .28f, 2.2f);
            var tip = origin + span;
            var normal = orbit.transform.position - origin;
            float head = Mathf.Min(.15f, span.magnitude * .32f);
            float scale = Mathf.Max(1f, Screen.height / 900f);
            ref var draw = ref Draw.ingame;
            if (Mathf.Abs(span.z) > .06f && new Vector2(span.x, span.y).magnitude > .06f)
            {
                var elbow = tip - Vector3.forward * span.z;
                using (draw.WithLineWidth(2f * scale))
                {
                    draw.Line(origin, elbow, MeadowUi.Paper);
                    draw.Arrow(elbow, tip, normal, Mathf.Min(.09f, Mathf.Abs(span.z) * .35f), MeadowUi.Amber);
                }
            }
            using (draw.WithLineWidth(8f * scale))
                draw.Arrow(origin, tip, normal, head, Shadow);
            using (draw.WithLineWidth(4f * scale))
                draw.Arrow(origin, tip, normal, head, Mint);

            string text = $"v  {speed:0.0} m/s";
            var anchor = v.y < 0 ? LabelAlignment.TopCenter : LabelAlignment.BottomCenter;
            float offset = (v.y < 0 ? -14f : 14f) * scale;
            draw.Label2D(tip, text, 17f * scale, anchor.withPixelOffset(scale, offset - scale), Shadow);
            draw.Label2D(tip, text, 17f * scale, anchor.withPixelOffset(0, offset), Mint);
        }

        void OnGUI()
        {
            if (!active) return;
            MeadowUi.Begin(out float width, out _);
            var bar = new Rect(width - 354, 128, 340, 32);
            MeadowUi.Fill(bar, MeadowUi.Ink);
            string label = !visible ? "Motion off" : aline ? "ALINE" : "Meadow";
            string hint = !visible ? "V   Show motion" : aline ? "N   Try Meadow" : "N   Try ALINE";
            MeadowUi.Head(new Rect(bar.x + 13, 132, 96, 25), label, 19, visible ? Mint : MeadowUi.Muted);
            if (visible && aline)
                MeadowUi.Text(new Rect(bar.x + 89, 134, 104, 22), "Gold = drift", 16, MeadowUi.Amber);
            MeadowUi.Text(new Rect(bar.x + 185, 128, 142, 32), hint, 16, MeadowUi.Paper, TextAnchor.MiddleRight);
        }
    }
}
#endif

#endif
