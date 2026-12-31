using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Meadow.Movement
{
    /// <summary>Free orbit camera. Gentle follow only after manual input has stopped.</summary>
    public sealed class OrbitCamera : MonoBehaviour
    {
        const float MouseDegreesPerPixel = .12f, StickDegreesPerSecond = 160, FollowDelay = 2.5f;

        internal float AimPitch => pitch;
        public float Yaw { get; private set; }
        internal float FirstLook { get; set; }
        internal bool HoldHeading { get; set; }
        public bool Meadow { get; set; }
        public bool AutoFollow { get; set; } = true;
        /// <summary>Something to keep in frame with the explorer while it is nearby.</summary>
        public Transform Subject { get; set; }
        public float Distance { set => distance = shown = Mathf.Clamp(value, 2.5f, 9); }

        // A scripted run can reserve one pad without taking mouse or keyboard ownership from
        // another window. With no reservation, preserve normal device switching.
        internal Gamepad AssignedPad { get; set; }
        internal Gamepad Pad => AssignedPad ?? (ValleyKeys.TestDevice == null ? Gamepad.current : null);
        internal Keyboard Keys => AssignedPad == null ? ValleyKeys.Keys : null;
        internal Mouse Pointer => AssignedPad == null && ValleyKeys.TestDevice == null ? Mouse.current : null;
        internal Renderer Foliage { get; set; }
        MaterialPropertyBlock foliageProperties;
        ExplorerRagdoll target;
        HashSet<Collider> blockers;
        readonly RaycastHit[] hits = new RaycastHit[16];
        float lift, shoulder, carrying, plankView, weight, pairView;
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
            lift = shoulder = carrying = plankView = weight = pairView = 0;
            shown = distance;
        }

        void Update()
        {
            if (target && target.Grip && target.Grip.InReplay)
            {
                if (Keys != null && Keys.escapeKey.wasPressedThisFrame) Lock(false);
                return;
            }
            var mouse = Pointer;
            var keyboard = Keys;
            var look = Vector2.zero;
            if (mouse != null)
            {
                if (mouse.leftButton.wasPressedThisFrame) Lock(true);
                if (Cursor.lockState == CursorLockMode.Locked) look += mouse.delta.ReadValue() * MouseDegreesPerPixel;
                float wheel = mouse.scroll.ReadValue().y;
                if (wheel != 0) distance = Mathf.Clamp(distance - Mathf.Sign(wheel) * .5f, 2.5f, 9);
            }
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) Lock(false);
            var pad = Pad;
            if (pad != null)
            {
                float dt = Meadow ? Mathf.Min(.1f, Time.unscaledDeltaTime) : Time.unscaledDeltaTime;
                look += pad.rightStick.ReadValue() * (StickDegreesPerSecond * dt);
            }
            if (!HoldHeading && look.sqrMagnitude > 0)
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
            if (!target || (target.Grip && target.Grip.InReplay)) return;
            var velocity = target.Velocity;
            velocity.y = 0;
            if (AutoFollow && !HoldHeading && sinceManual > FollowDelay && velocity.magnitude > 1.5f &&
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
            float dt = Mathf.Min(Time.unscaledDeltaTime, .1f);
            focusY = Mathf.Clamp(Mathf.Lerp(focusY, focus.y, 1 - Mathf.Exp(-12 * dt)),
                focus.y - .14f, focus.y + .14f);
            focus.y = focusY;
            // Show the hands and the first bounce beside the backpack. Aim stays in world space.
            var grip = target.Grip;
            bool framing = grip && (grip.Active || grip.ShoulderTime > 0);
            // Short reaches can finish before the camera has cleared the backpack.
            bool barrel = grip && grip.Active && grip.Item.Kind == PropKind.Barrel;
            bool plank = grip && grip.Active && grip.Item.Kind == PropKind.Plank;
            float enter = barrel ? 4.25f : 2.65f;
            carrying = Mathf.MoveTowards(carrying, framing ? 1 : 0, dt * (framing ? enter : 1.55f));
            float bias = Mathf.SmoothStep(0, 1, carrying);
            // Keep broad loads clear of the coat while leaving the ball's aim untouched.
            float load = grip && grip.Active ? grip.Item.Kind switch
            {
                PropKind.Crate => .25f,
                PropKind.Barrel => .72f,
                PropKind.Stone => 1.55f,
                _ => 0
            } : 0;
            if (!framing || load > 0 || grip.Active)
                weight = Mathf.MoveTowards(weight, load, dt * 3);
            float sideView = grip && grip.Pair && grip.Pair.Framing ? 1 : 0;
            pairView = Mathf.MoveTowards(pairView, sideView, dt * (sideView > pairView ? 1.38f : 1.15f));
            float pair = Mathf.SmoothStep(0, 1, pairView);
            // Stay to the side until the plank has cleared both knees. This changes only the boom.
            bool lookDown = plank && (grip.State == MeadowGrip.Phase.Reaching ||
                grip.Item.Centre.y < torso.y - .22f);
            plankView = Mathf.MoveTowards(plankView, lookDown ? 1 : 0, dt * (lookDown ? 2.5f : 1.38f));
            // Ease over the first and last fifth. Constant speed through the middle
            // limits the peak turn when the normal shoulder blend is also fastest.
            float ramp = Mathf.Min(plankView, 1 - plankView);
            float ease = ramp < .2f ? 3.125f * ramp * ramp : (ramp - .1f) / .8f;
            float extra = plankView < .5f ? ease : 1 - ease;
            float boomYaw = Yaw - (27 + 12 * weight) * bias - 56 * extra - pair * 61 - FirstLook * 43;
            float boomPitch = Mathf.Lerp(pitch, Mathf.Min(pitch + 9 + 6 * weight + 5 * pair, 55), bias);
            boomPitch = Mathf.Lerp(boomPitch, Mathf.Max(48, boomPitch), extra);
            var offset = Quaternion.Euler(0, boomYaw, 0) * Vector3.right * (((1.10f + .34f * pair) * bias + .55f * FirstLook) * Mathf.Min(1, shown / 3.6f));
            if (bias > 0 || FirstLook > 0) focus += offset.normalized * Clearance(focus, offset.normalized, offset.magnitude);
            // Keep the two drop sites and both hands in a single broadside shot.
            // The horizontal bearing and elevation still come from the player's controls.
            float width = Screen.width / (float)Mathf.Max(1, Screen.height);
            float framed = Mathf.Lerp(distance, Mathf.Max(Mathf.Max(distance, 4.82f), 9.35f / Mathf.Max(1, width)), pair);
            float min = Mathf.Min(2.95f, framed);
            float best = -1000, nextLift = 0, nextSide = 0;
            float room = 0;
            var motion = target.Velocity;
            motion.y = 0;
            var lead = Vector3.ClampMagnitude(motion * .105f, .58f);
            bool anticipate = lead.sqrMagnitude > .025f;

            bool Try(float vertical, float side)
            {
                float angle = Mathf.Clamp(boomPitch + vertical, -10, 68);
                var back = Quaternion.Euler(angle, boomYaw + side, 0) * Vector3.back;
                float space = Clearance(focus, back, framed);
                if (space < 1.6f) return false;
                var end = focus + back * space;
                if (Blocked(torso, end) || Blocked(end, torso) || Blocked(end, head)) return false;
                float cost = Mathf.Abs(side) * .010f + Mathf.Abs(angle - boomPitch) * .012f +
                             Mathf.Abs(Mathf.DeltaAngle(shoulder, side)) * .023f +
                             Mathf.Abs(angle - boomPitch - lift) * .018f;
                // Start the detour before the explorer runs underneath a branch. Clearance at
                // the current pose is authoritative, even when the predicted path is clear.
                float ahead = anticipate ? Clearance(focus + lead, back, min) : min;
                float score = Mathf.Min(space, min) - cost - .52f * Mathf.Max(0, min - ahead);
                score -= Mathf.InverseLerp(2.45f, 1.70f, space) * 3;
                if (score > best)
                {
                    best = score;
                    nextLift = angle - boomPitch;
                    nextSide = side;
                    room = space;
                }
                return space >= min && ahead >= min - .06f;
            }

            if (!Try(0, 0))
            {
                // Prefer a short slide along the current side of an obstacle. Switching sides
                // just because the other side offers a longer boom flips the view abruptly.
                Try(lift, shoulder);
                for (int i = 1; i <= 3 && room < 2.55f; ++i)
                {
                    Try(lift, Mathf.Clamp(shoulder - i * 12, -90, 90));
                    Try(lift, Mathf.Clamp(shoulder + i * 12, -90, 90));
                    Try(lift + i * 9, shoulder);
                    Try(lift - i * 9, shoulder);
                }
                // Test above and below the requested view before looking farther to either side.
                for (int i = 1; i <= 6 && (room < min || best < min - .18f); i++)
                {
                    if (boomPitch + i * 9 <= 72) Try(i * 9, 0);
                    if (boomPitch - i * 9 >= -12) Try(-i * 9, 0);
                }
                for (int i = 1; i <= 4 && room < 2.57f; i++)
                {
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        float side = sign * i * 24;
                        Try(0, side);
                        Try(7 - boomPitch, side);
                        Try(34 - boomPitch, side);
                    }
                }
                if (room < 2.3f)
                {
                    Try(68 - boomPitch, 0);
                    Try(48 - boomPitch, shoulder < 0 ? -110 : 110);
                }
            }

            // Return softly. Always recheck the blended pose, including back-facing mesh triangles.
            float blend = 1 - Mathf.Exp(-6 * dt);
            lift = Mathf.Abs(nextLift) > Mathf.Abs(lift)
                ? Mathf.MoveTowards(lift, nextLift, 185 * dt)
                : Mathf.Lerp(lift, nextLift, blend);
            shoulder = Mathf.MoveTowards(shoulder, Mathf.Lerp(shoulder, nextSide, blend), 165 * dt);
            var rotation = Quaternion.Euler(Mathf.Clamp(boomPitch + lift, -10, 68), boomYaw + shoulder, 0);
            var dir = rotation * Vector3.back;
            float free = Clearance(focus, dir, framed);
            var cameraPoint = focus + dir * free;
            if (free < Mathf.Min(room, 2.15f) || Blocked(torso, cameraPoint) ||
                Blocked(cameraPoint, torso) || Blocked(cameraPoint, head))
            {
                // Prefer the smallest safe correction to a full jump to the next preset.
                if (Mathf.Abs(nextSide - shoulder) < .5f && nextLift > lift + 4)
                {
                    float high = nextLift, low = lift;
                    for (int i = 0; i < 4; ++i)
                    {
                        float mid = (low + high) * .5f;
                        var ray = Quaternion.Euler(boomPitch + mid, boomYaw + nextSide, 0) * Vector3.back;
                        float length = Clearance(focus, ray, framed);
                        var eye = focus + ray * length;
                        if (length >= 2.65f && !Blocked(eye, torso) && !Blocked(torso, eye) && !Blocked(eye, head))
                            high = mid;
                        else low = mid;
                    }
                    nextLift = high;
                }
                lift = nextLift;
                shoulder = nextSide;
                rotation = Quaternion.Euler(boomPitch + lift, boomYaw + shoulder, 0);
                free = Clearance(focus, rotation * Vector3.back, framed);
            }
            // Check the actual relaxed distance, not just the point at the end of the boom.
            free = Mathf.Max(1.45f, free);
            shown = Mathf.Min(free, Mathf.Lerp(shown, free, blend));
            var point = focus + rotation * Vector3.back * shown;
            if (shown < free && (Blocked(point, torso) || Blocked(torso, point) || Blocked(point, head)))
            {
                shown = free;
                point = focus + rotation * Vector3.back * shown;
            }
            transform.SetPositionAndRotation(point, rotation);
            ShowFoliage(focus);
        }

        internal void ShowFoliage(Vector3 focus)
        {
            if (Foliage)
            {
                foliageProperties ??= new MaterialPropertyBlock();
                foliageProperties.SetVector("_MeadowSight", new Vector4(focus.x, focus.y, focus.z, 1));
                Foliage.SetPropertyBlock(foliageProperties);
            }
        }

        float Clearance(Vector3 origin, Vector3 direction, float length)
        {
            int count = Physics.SphereCastNonAlloc(origin, .19f, direction, hits, length,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; ++i)
                if (hits[i].distance > .015f && blockers.Contains(hits[i].collider))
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
