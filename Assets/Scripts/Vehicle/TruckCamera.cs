using UnityEngine;
using UnityEngine.InputSystem;

namespace Meadow.Vehicle
{
    /// <summary>Follow camera that the mouse or right stick can orbit. It swings behind the truck again.</summary>
    [DefaultExecutionOrder(200)] // Wins over another camera controller on the same camera.
    public sealed class TruckCamera : MonoBehaviour
    {
        const float MouseDegreesPerPixel = .12f, StickDegreesPerSecond = 160, FollowDelay = 1.5f;

        internal bool ScriptedDrive { get; set; }
        TruckController truck;
        readonly RaycastHit[] hits = new RaycastHit[16];
        float yaw, pitch = 16, distance = 9, shown = 9, sinceManual = FollowDelay, focusY;

        public static TruckCamera Attach(TruckController truck)
        {
            var eye = Camera.main;
            if (!eye)
            {
                var item = new GameObject("Main Camera") { tag = "MainCamera" };
                eye = item.AddComponent<Camera>();
                item.AddComponent<AudioListener>();
            }
            var view = eye.GetComponent<TruckCamera>();
            if (!view) view = eye.gameObject.AddComponent<TruckCamera>();
            view.truck = truck;
            view.yaw = truck.transform.eulerAngles.y;
            view.focusY = truck.transform.position.y;
            return view;
        }

        void LateUpdate()
        {
            if (!truck) return;
            var mouse = ScriptedDrive ? null : Mouse.current;
            var keyboard = ScriptedDrive ? null : Keyboard.current;
            var look = Vector2.zero;
            if (mouse != null)
            {
                if (mouse.leftButton.wasPressedThisFrame) Lock(true);
                if (Cursor.lockState == CursorLockMode.Locked) look += mouse.delta.ReadValue() * MouseDegreesPerPixel;
                float wheel = mouse.scroll.ReadValue().y;
                if (wheel != 0) distance = Mathf.Clamp(distance - Mathf.Sign(wheel), 5, 16);
            }
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) Lock(false);
            if (!ScriptedDrive && Gamepad.current != null)
                look += Gamepad.current.rightStick.ReadValue() * (StickDegreesPerSecond * Time.deltaTime);
            if (look.sqrMagnitude > 0)
            {
                yaw += look.x;
                pitch = Mathf.Clamp(pitch - look.y, -5, 65);
                sinceManual = 0;
            }
            else sinceManual += Time.deltaTime;

            var car = truck.transform;
            var nose = car.forward;
            if (sinceManual > FollowDelay && Mathf.Abs(truck.Speed) > 1 && nose.x * nose.x + nose.z * nose.z > .2f)
            {
                // Behind the nose, also when reversing, so backing up does not spin the view.
                float heading = Mathf.Atan2(nose.x, nose.z) * Mathf.Rad2Deg;
                yaw = Mathf.LerpAngle(yaw, heading, 1 - Mathf.Exp(-2 * Time.deltaTime));
            }

            var at = car.position;
            focusY = Mathf.Lerp(focusY, at.y, 1 - Mathf.Exp(-10 * Time.deltaTime));
            var focus = new Vector3(at.x, focusY + 1.9f, at.z);
            var back = Quaternion.Euler(pitch, yaw, 0) * Vector3.back;

            // Only fixed scenery pulls the camera in, so crates and posts do not make it jump.
            float free = distance;
            int found = Physics.SphereCastNonAlloc(focus, .3f, back, hits, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < found; i++)
                if (hits[i].distance > 0 && !hits[i].rigidbody) free = Mathf.Min(free, hits[i].distance);
            shown = free < shown ? free : Mathf.Lerp(shown, free, 1 - Mathf.Exp(-4 * Time.deltaTime));
            transform.SetPositionAndRotation(focus + back * shown, Quaternion.Euler(pitch, yaw, 0));
        }

        static void Lock(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        void OnDisable() => Lock(false);
    }
}
