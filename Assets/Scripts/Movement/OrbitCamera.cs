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
        public bool AutoFollow { get; set; } = true;
        /// <summary>Something to keep in frame with the explorer while it is nearby.</summary>
        public Transform Subject { get; set; }
        public float Distance { set => distance = shown = Mathf.Clamp(value, 2.5f, 9); }

        ExplorerRagdoll target;
        HashSet<Collider> blockers;
        readonly RaycastHit[] hits = new RaycastHit[16];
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
                look += Gamepad.current.rightStick.ReadValue() * (StickDegreesPerSecond * Time.unscaledDeltaTime);
            if (look.sqrMagnitude > 0)
            {
                Yaw += look.x;
                pitch = Mathf.Clamp(pitch - look.y, -20, 65);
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
            if (AutoFollow && sinceManual > FollowDelay && velocity.magnitude > 1.5f)
            {
                float travel = Mathf.Atan2(velocity.x, velocity.z) * Mathf.Rad2Deg;
                // Running toward the camera must not swing it around.
                if (Mathf.Abs(Mathf.DeltaAngle(Yaw, travel)) < 120)
                    Yaw = Mathf.LerpAngle(Yaw, travel, 1 - Mathf.Exp(-.8f * Time.deltaTime));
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

        void OnDisable() => Lock(false);
    }
}
