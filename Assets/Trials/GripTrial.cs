#if PHYSGAME_TRIALS
using Meadow.Demo;
using Meadow.Movement;
using Meadow.Ui;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Physgame.Trials
{
    // Runs after movement writes the walking pose and after the demo's normal input order.
    [DefaultExecutionOrder(200)]
    public sealed class GripTrial : MonoBehaviour
    {
        const float GripLimit = 265f, LiftLimit = 205f, Reach = 1.12f;
        static readonly Color Mint = new Color(.396f, 1f, .922f);
        ExplorerRagdoll hero;
        Rigidbody box, torso;
        BoxDemo demo;
        Camera view;
        VectorArrow speedArrow, forceArrow;
        Vector3 heading, handForce;
        float push, charge, noticeUntil;
        int spot;
        string notice;
        bool held, blocked, drag, pushing, kick, winding, launch, help = true, vectors, slow;
#if PHYS_FIK
        readonly HandIKTrial hands = new HandIKTrial();
        bool useFinalIK;

        public void SetFinalIK(bool active)
        {
            useFinalIK = active;
            if (!active) hands.Restore();
            Debug.Log("[Grip] Final IK " + (active ? "on" : "off"));
        }
#endif

        void Start()
        {
            hero = FindAnyObjectByType<ExplorerRagdoll>();
            demo = FindAnyObjectByType<BoxDemo>();
            view = Camera.main;
            if (hero) torso = hero.transform.Find("Torso")?.GetComponent<Rigidbody>();
            if (!hero || !torso || !demo || !demo.Box || !view)
            {
                Debug.LogError("Grip trial requires the Meadow explorer, camera and crate.");
                enabled = false;
                return;
            }
            box = demo.Box;
            // The stock force split assumes 10 kg and would count our grip as a ground reaction.
            demo.enabled = false;
            foreach (Transform child in demo.transform)
                if (child != box.transform) child.gameObject.SetActive(false);
            speedArrow = new VectorArrow("Grip velocity", demo.transform, Mint);
            forceArrow = new VectorArrow("Grip force", demo.transform, MeadowUi.Amber);
            Restart();
        }

        void Restart()
        {
            Release(false);
            kick = false;
            push = noticeUntil = 0;
            demo.Place(spot);
            // Start within arm's reach for immediate comparisons on the same patch.
            Vector3 start = box.position + (spot == 2 ? Vector3.right : Vector3.left) * .87f;
            var ground = GameObject.Find("Pasture")?.GetComponent<MeshCollider>();
            if (ground && ground.Raycast(new Ray(start + Vector3.up * 4, Vector3.down), out var hit, 8))
                hero.Teleport(hit.point, spot == 2 ? -90 : 90);
        }

        void Release(bool wait)
        {
            blocked = wait;
            held = winding = launch = false;
            charge = 0;
            handForce = Vector3.zero;
        }

        void Notice(string message)
        {
            notice = message;
            noticeUntil = Time.time + .85f;
        }

        void OnApplicationFocus(bool focused)
        {
            if (focused) return;
            Release(true);
            pushing = kick = false;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
        bool Available => !hero.Limp && !hero.Rising;
        bool Near => Available && Flat(box.position - torso.position).sqrMagnitude <= Reach * Reach
                     && Mathf.Abs(box.position.y - torso.position.y) < .83f;

        void Update()
        {
            var k = Keyboard.current;
            var p = Gamepad.current;
            var m = Mouse.current;
            bool retry = p != null && p.selectButton.wasPressedThisFrame;
            bool swap = k != null && k.mKey.wasPressedThisFrame;
            if (k != null)
            {
                if (k.digit1Key.wasPressedThisFrame) { spot = 0; retry = true; }
                if (k.digit2Key.wasPressedThisFrame) { spot = 1; retry = true; }
                if (k.digit3Key.wasPressedThisFrame) { spot = 2; retry = true; }
                retry |= k.rKey.wasPressedThisFrame;
                if (k.hKey.wasPressedThisFrame) help = !help;
#if PHYS_FIK
                if (k.kKey.wasPressedThisFrame) SetFinalIK(!useFinalIK);
#endif
            }
            if (swap) box.mass = box.mass < 20 ? 30 : 10;
            var at = box.position;
            if (swap || retry || at.y < -2.8f || Mathf.Abs(at.x) > 18.5f || at.z < -13.5f || at.z > 17)
            {
                Restart();
                return;
            }
            if ((k != null && k.iKey.wasPressedThisFrame) || (p != null && p.dpad.up.wasPressedThisFrame))
                demo.SetSlippery(!demo.Slippery);
            if ((k != null && k.tKey.wasPressedThisFrame) || (p != null && p.dpad.down.wasPressedThisFrame))
            {
                slow = !slow;
                Time.timeScale = slow ? .25f : 1;
            }
            if ((k != null && k.vKey.wasPressedThisFrame) || (p != null && p.leftShoulder.wasPressedThisFrame))
                vectors = !vectors;

            bool grip = (m != null && m.rightButton.isPressed) || (k != null && k.jKey.isPressed)
                        || (p != null && p.leftTrigger.isPressed);
            bool action = (k != null && k.gKey.wasPressedThisFrame) || (p != null && p.rightShoulder.wasPressedThisFrame);
            bool down = (k != null && k.gKey.isPressed) || (p != null && p.rightShoulder.isPressed);
            drag = (k != null && (k.leftCtrlKey.isPressed || k.rightCtrlKey.isPressed)) ||
                   (p != null && p.rightStickButton.isPressed);
            pushing = (k != null && k.eKey.isPressed) || (p != null && p.buttonWest.isPressed);
            if (!grip && !launch) Release(false);
            if (grip && !blocked && !held && Near)
            {
                heading = Flat(box.position - torso.position).normalized;
                held = heading.sqrMagnitude > .5f;
                noticeUntil = 0;
            }
            if (!held)
            {
                if (action && Available && Flat(box.position - torso.position).magnitude < 1.7f &&
                    Mathf.Abs(box.position.y - torso.position.y) < 1) kick = true;
                return;
            }
            // MeadowMovementTest refreshes Wish each frame. Preserve strafing and backing away.
            hero.Wish *= box.mass > 20 ? .47f : .83f;
            if (action) winding = true;
            if (winding && !down) launch = true;
        }

        void Pair(Vector3 effort, ForceMode mode)
        {
            box.AddForce(effort, mode);
            torso.AddForce(-effort, mode);
        }

        void FixedUpdate()
        {
            if (!box || !torso) return;
            var gap = box.position - torso.position;
            var flat = Flat(gap);
            var away = flat.normalized;
            float dt = Time.fixedDeltaTime;
            handForce = Vector3.zero;
            bool close = Available && flat.sqrMagnitude < 1.7f * 1.7f && Mathf.Abs(gap.y) < 1.0f;
            if (held && (!close || Vector3.Dot(flat, heading) < .22f))
            {
                Notice("SLIPPED");
                Release(true);
            }
            if (kick && close && !held)
            {
                var impulse = demo.Slippery ? away * 40 : away * 35 + Vector3.up * 50;
                Pair(impulse, ForceMode.Impulse);
            }
            kick = false;
            push = !held && close && pushing ? Mathf.MoveTowards(push, 100, dt * 35) : 0;
            if (push > 0) Pair(away * push, ForceMode.Force);
            if (!held) return;

            hero.ReachForTrialCrate(away, gap.y);
            if (launch)
            {
                // Same impulse at either mass. Leave the crate's incoming momentum intact.
                Pair((away * .8f + Vector3.up * .6f) * Mathf.Lerp(43, 81, charge), ForceMode.Impulse);
                Notice("THROWN");
                Release(true);
                return;
            }
            if (winding) charge = Mathf.Min(1, charge + dt / .7f);
            // A damped two-hand pull acts at the center. Vertical effort has a separate limit
            // so a box too heavy to lift still gets some horizontal traction.
            var offset = heading * (.84f - .10f * charge) + Vector3.up * (drag ? -.11f : .46f - .17f * charge);
            var error = offset - gap;
            var relative = hero.Velocity - box.linearVelocity;
            float up = Mathf.Clamp(error.y * 810 + relative.y * 145 + (drag ? 0 : 98.1f), -130, LiftLimit);
            var pull = Flat(error * 1150 + relative * 172);
            handForce = Vector3.ClampMagnitude(pull, Mathf.Sqrt(GripLimit * GripLimit - up * up)) + Vector3.up * up;
            Pair(handForce, ForceMode.Force);
        }

        void LateUpdate()
        {
            if (!box) return;
#if PHYS_FIK
            if (useFinalIK) hands.Pose(hero.TrialGripModel, box.transform, held);
#endif
            var center = box.transform.position;
            var eye = view.transform.position;
            var v = box.linearVelocity;
            if (vectors && v.magnitude > .22f)
            {
                var origin = center + Vector3.up * .57f;
                speedArrow.Set(origin, origin + Vector3.ClampMagnitude(v * .28f, 2.2f), .045f, eye);
            }
            else speedArrow.Show(false);
            if (vectors && handForce.magnitude > 12)
                forceArrow.Set(center, center + handForce * .005f, .045f, eye);
            else forceArrow.Show(false);
        }

        void OnGUI()
        {
            if (!box || !help) return;
            var matrix = GUI.matrix;
            var font = GUI.skin.font;
            MeadowUi.Begin(out float w, out float h);
            string state = winding ? "RELEASE G" : held ? (drag ? "LOW GRIP" : "GRIPPING") :
                Time.time < noticeUntil ? notice : blocked ? "RELEASE GRIP" : Near ? "READY" : "MOVE CLOSER";
            float width = Mathf.Min(495, w - 28);
            var plate = new Rect(14, h - 104, width, 90);
#if PHYS_FIK
            plate.y -= 24;
            plate.height += 24;
#endif
            MeadowUi.Plate(plate);
            float y = plate.y + 7;
            MeadowUi.Head(new Rect(26, y, 206, 25), $"{box.mass:0} kg     {state}", 21, MeadowUi.Paper);
            MeadowUi.Head(new Rect(237, y, 132, 25), $"Grip  {handForce.magnitude:0} N", 19, MeadowUi.Amber);
            MeadowUi.Head(new Rect(366, y, 120, 25), $"{box.linearVelocity.magnitude:0.0} m/s", 19, Mint);
            MeadowUi.Text(new Rect(26, y + 29, width - 20, 50),
                "Hold RMB or J to lift   ·   Ctrl to lower   ·   Release grip to drop\n" +
                "Hold G then release to throw   ·   M swap mass   ·   R reset   ·   V vectors", 15, MeadowUi.Paper);
#if PHYS_FIK
            MeadowUi.Head(new Rect(26, y + 78, width - 20, 23),
                useFinalIK ? "K    FINAL IK ON     " + hands.Status : "K    FINAL IK OFF     Native arms",
                17, useFinalIK ? MeadowUi.Green : MeadowUi.Muted);
#endif
            GUI.matrix = matrix;
            GUI.skin.font = font;
        }

        void OnDisable()
        {
#if PHYS_FIK
            hands.Restore();
#endif
            if (!box || !demo) return;
            Release(false);
            speedArrow?.Show(false);
            forceArrow?.Show(false);
            box.mass = 10;
            Time.timeScale = 1;
            demo.enabled = true;
        }
    }
}

namespace Meadow.Movement
{
    public sealed partial class ExplorerRagdoll
    {
#if PHYS_FIK
        internal Transform TrialGripModel => shown ? shown.transform : null;
#endif
        // Override only the walking arm targets. The same physical joints drive both skins.
        internal void ReachForTrialCrate(Vector3 direction, float centerAboveHips)
        {
            Facing = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            float reach = Mathf.Clamp(85 + (centerAboveHips - .43f) * 88, 38, 110);
            foreach (var part in parts)
            {
                if (part.Leg || !part.Joint || part.Side == 0) continue;
                var pose = part.Lower ? Quaternion.AngleAxis(-15, Vector3.right) :
                    Quaternion.AngleAxis(-reach, Vector3.right) *
                    Quaternion.AngleAxis(-part.Side * 25, Vector3.forward);
                part.Joint.targetRotation = Quaternion.Inverse(pose);
                part.Joint.slerpDrive = new JointDrive
                {
                    positionSpring = part.Lower ? 28 : 68,
                    positionDamper = part.Lower ? 2 : 5,
                    maximumForce = 65
                };
            }
        }
    }
}

#endif
