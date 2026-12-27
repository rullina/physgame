using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Meadow.Movement
{
    /// <summary>Free orbit camera. Gentle follow only after manual input has stopped.</summary>
    public sealed class OrbitCamera : MonoBehaviour
    {
        const float MouseDegreesPerPixel = .12f, StickDegreesPerSecond = 160, FollowDelay = 2.5f;

        public float Yaw { get; private set; }
        public bool Meadow { get; set; }
        public bool AutoFollow { get; set; } = true;
        /// <summary>Something to keep in frame with the explorer while it is nearby.</summary>
        public Transform Subject { get; set; }
        public float Distance { set => distance = shown = Mathf.Clamp(value, 2.5f, 9); }

        ExplorerRagdoll target;
        HashSet<Collider> blockers;
        readonly RaycastHit[] hits = new RaycastHit[16];
        float lift, shoulder;
        float pitch = 10, distance = 4.6f, shown = 4.6f, sinceManual, focusY;

        public void Follow(ExplorerRagdoll explorer, HashSet<Collider> solid)
        {
            target = explorer;
            blockers = solid;
        }

        public void Snap(float yaw, float startPitch)
        {
            Yaw = yaw;
            pitch = startPitch;
            sinceManual = 0;
            focusY = target.Feet.y;
            lift = shoulder = 0;
            shown = distance;
        }

        void Update()
        {
            var mouse = Mouse.current;
            var keyboard = Keyboard.current;
            var look = Vector2.zero;
            if (mouse != null)
            {
                if (mouse.leftButton.wasPressedThisFrame) Lock(true);
                if (Cursor.lockState == CursorLockMode.Locked) look += mouse.delta.ReadValue() * MouseDegreesPerPixel;
                float wheel = mouse.scroll.ReadValue().y;
                if (wheel != 0) distance = Mathf.Clamp(distance - Mathf.Sign(wheel) * .5f, 2.5f, 9);
            }
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) Lock(false);
            if (Gamepad.current != null)
                look += Gamepad.current.rightStick.ReadValue() * (StickDegreesPerSecond * (Meadow ? Mathf.Min(.1f, Time.unscaledDeltaTime) : Time.unscaledDeltaTime));
            if (look.sqrMagnitude > 0)
            {
                Yaw += look.x;
                pitch = Mathf.Clamp(pitch - look.y, Meadow ? -6 : -20, Meadow ? 52 : 65);
                sinceManual = 0;
            }
            else sinceManual += Time.deltaTime;
        }

        static void Lock(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        void LateUpdate()
        {
            if (!target) return;
            var velocity = target.Velocity;
            velocity.y = 0;
            if (AutoFollow && sinceManual > FollowDelay && velocity.magnitude > 1.5f &&
                (!Meadow || target.Wish.sqrMagnitude < .04f))
            {
                float travel = Mathf.Atan2(velocity.x, velocity.z) * Mathf.Rad2Deg;
                // Running toward the camera must not swing it around.
                if (Mathf.Abs(Mathf.DeltaAngle(Yaw, travel)) < 120)
                    Yaw = Mathf.LerpAngle(Yaw, travel, 1 - Mathf.Exp(-.8f * Time.deltaTime));
            }

            if (Meadow)
            {
                FrameExplorer();
                return;
            }

            var feet = target.Feet;
            focusY = Mathf.Lerp(focusY, feet.y, 1 - Mathf.Exp(-12 * Time.deltaTime));
            var focus = new Vector3(feet.x, focusY + 1.1f, feet.z);
            var back = Quaternion.Euler(pitch, Yaw, 0) * Vector3.back;
            float wanted = distance;
            if (Subject)
            {
                // Look between the two and step back. Let go gradually as it gets far away.
                var gap = Subject.position - feet;
                gap.y = 0;
                float near = 1 - Mathf.InverseLerp(5, 8, gap.magnitude);
                focus += gap * (.5f * near);
                wanted += gap.magnitude * .45f * near;
            }

            float free = wanted;
            int found = Physics.SphereCastNonAlloc(focus, .2f, back, hits, wanted,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < found; i++)
                if (hits[i].distance > 0 && blockers.Contains(hits[i].collider))
                    free = Mathf.Min(free, hits[i].distance);
            // Pull in at once, ease back out.
            shown = free < shown ? free : Mathf.Lerp(shown, free, 1 - Mathf.Exp(-4 * Time.deltaTime));
            transform.SetPositionAndRotation(focus + back * shown, Quaternion.Euler(pitch, Yaw, 0));
        }

        // Aim stays under the player's control. Only the camera boom deflects around scenery.
        void FrameExplorer()
        {
            var torso = target.Chest;
            var head = target.Skull;
            var focus = Vector3.Lerp(torso, head, .52f) + Vector3.up * (target.Limp ? .17f : .09f);
            float dt = Time.unscaledDeltaTime;
            focusY = Mathf.Clamp(Mathf.Lerp(focusY, focus.y, 1 - Mathf.Exp(-12 * dt)),
                focus.y - .14f, focus.y + .14f);
            focus.y = focusY;
            float min = Mathf.Min(2.95f, distance);
            float best = -1000, nextLift = 0, nextSide = 0;
            float room = 0;

            bool Try(float vertical, float side)
            {
                float angle = Mathf.Min(68, pitch + vertical);
                var back = Quaternion.Euler(angle, Yaw + side, 0) * Vector3.back;
                float space = Clearance(focus, back, distance);
                var end = focus + back * space;
                if (Blocked(torso, end) || Blocked(end, torso) || Blocked(end, head)) return false;
                float cost = Mathf.Abs(side) * .017f + (angle - pitch) * .012f + Mathf.Abs(side - shoulder) * .006f;
                float score = Mathf.Min(space, min) - cost;
                if (space < 2.2f) score -= 4;
                if (score > best)
                {
                    best = score;
                    nextLift = angle - pitch;
                    nextSide = side;
                    room = space;
                }
                return space >= min;
            }

            if (!Try(0, 0))
            {
                for (int i = 1; i <= 6 && room < min; i++)
                    if (Try(9 * i, 0)) break;
                for (int i = 1; i <= 5 && room < min; i++)
                {
                    Try(10, 28 * i);
                    Try(10, -28 * i);
                }
                if (room < 2.2f) Try(80, 0);
            }

            // Return softly. Always recheck the blended pose, including back-facing mesh triangles.
            float blend = 1 - Mathf.Exp(-6 * dt);
            lift = nextLift > lift ? Mathf.MoveTowards(lift, nextLift, 130 * dt) : Mathf.Lerp(lift, nextLift, blend);
            shoulder = Mathf.Lerp(shoulder, nextSide, blend);
            var rotation = Quaternion.Euler(Mathf.Min(74, pitch + lift), Yaw + shoulder, 0);
            var dir = rotation * Vector3.back;
            float free = Clearance(focus, dir, distance);
            var cameraPoint = focus + dir * free;
            if (free < Mathf.Min(room, 2.48f) || Blocked(torso, cameraPoint) ||
                Blocked(cameraPoint, torso) || Blocked(cameraPoint, head))
            {
                // Prefer the smallest safe correction to a full jump to the next preset.
                if (Mathf.Abs(nextSide - shoulder) < .5f && nextLift > lift + 4)
                {
                    float high = nextLift, low = lift;
                    for (int i = 0; i < 4; ++i)
                    {
                        float mid = (low + high) * .5f;
                        var ray = Quaternion.Euler(pitch + mid, Yaw + nextSide, 0) * Vector3.back;
                        float length = Clearance(focus, ray, distance);
                        var eye = focus + ray * length;
                        if (length >= 2.65f && !Blocked(eye, torso) && !Blocked(torso, eye) && !Blocked(eye, head))
                            high = mid;
                        else low = mid;
                    }
                    nextLift = high;
                }
                lift = nextLift;
                shoulder = nextSide;
                rotation = Quaternion.Euler(pitch + lift, Yaw + shoulder, 0);
                free = Clearance(focus, rotation * Vector3.back, distance);
            }
            free = Mathf.Max(1.45f, free);
            shown = Mathf.Min(free, Mathf.Lerp(shown, free, blend));
            transform.SetPositionAndRotation(focus + rotation * Vector3.back * shown, rotation);
        }

        float Clearance(Vector3 origin, Vector3 direction, float length)
        {
            int count = Physics.SphereCastNonAlloc(origin, .19f, direction, hits, length,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; ++i)
                if (blockers.Contains(hits[i].collider))
                    length = Mathf.Min(length, Mathf.Max(0, hits[i].distance - .04f));
            return length;
        }

        bool Blocked(Vector3 from, Vector3 to)
        {
            var path = to - from;
            int count = Physics.RaycastNonAlloc(from, path.normalized, hits, path.magnitude - .035f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; ++i)
                if (blockers.Contains(hits[i].collider)) return true;
            return false;
        }

        void OnDisable() => Lock(false);
    }
}
