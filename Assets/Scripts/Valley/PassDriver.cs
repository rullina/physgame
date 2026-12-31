using Meadow.Vehicle;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Meadow.Movement
{
    [DisallowMultipleComponent]
    internal sealed class PassDriver : MonoBehaviour
    {
        internal TruckController Truck { get; private set; }

        Vector3 spawn;
        TruckCamera view;
        OrbitCamera previous;
        float smokeUntil;

        internal void BuildFromPrefab(Camera cam, GameObject prefab)
        {
            if (Truck) return;
            // TruckCamera.Attach targets Camera.main and creates a camera if none exists.
            if (!cam || cam != Camera.main)
            {
                Debug.LogError("PassDriver needs the active MainCamera.", this);
                return;
            }
            if (!prefab || !prefab.activeSelf || !prefab.TryGetComponent<TruckController>(out var source))
            {
                Debug.LogError("PassDriver needs the active TruckController prefab from the RopePass scene.", this);
                return;
            }

            // The pivot is at tyre contact. Keep the initial clearance within suspension travel.
            spawn = new Vector3(0f, .08f, -19f);
            Physics.SyncTransforms();
            if (Physics.Raycast(new Vector3(0f, 4f, -19f), Vector3.down, out var hit, 8f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                (!hit.rigidbody || hit.rigidbody.isKinematic))
                spawn.y += hit.point.y;

            Truck = Instantiate(source, spawn, Quaternion.identity);
            Truck.ExternalControl = true;
            Truck.GetComponent<TruckDriver>().enabled = false;
            Truck.gameObject.AddComponent<PassSound>().Begin(Truck, GetComponent<TimberDeck>());
            if (cam.TryGetComponent<OrbitCamera>(out var orbit) && orbit.enabled)
            {
                previous = orbit;
                previous.enabled = false;
            }
            view = TruckCamera.Attach(Truck);
            view.ScriptedDrive = ValleyKeys.TestDevice != null;
            view.enabled = true;
        }

        internal void ResetTruck()
        {
            if (!Truck) return;
            smokeUntil = 0f;
            Truck.Drive(0f, 0f, false);
            Truck.Teleport(spawn, 0f);
            // Rebind once to snap heading and focus height after the fall.
            var main = Camera.main;
            if (view && main && main.gameObject == view.gameObject) TruckCamera.Attach(Truck);
        }

        // One call runs the normal drivetrain for a bounded interval. R still cancels it.
        internal void SmokeDrive(float seconds = 2f, float throttle = 1f, float steer = 0f)
        {
            if (!Truck || !isActiveAndEnabled || !(seconds > 0f)) return;
            smokeUntil = Time.time + Mathf.Min(seconds, 8f);
            Truck.Drive(throttle, steer, false);
        }

        void Update()
        {
            if (!Truck) return;
            var keys = ValleyKeys.Keys;
            var pad = ValleyKeys.TestDevice == null ? Gamepad.current : null;
            if (Truck.Body.position.y < spawn.y - 6f ||
                (keys != null && keys.rKey.wasPressedThisFrame) ||
                (pad != null && pad.selectButton.wasPressedThisFrame))
            {
                ResetTruck();
                return;
            }
            if (Time.time < smokeUntil) return;

            float throttle = 0f, steer = 0f;
            bool brake = false;
            if (keys != null)
            {
                if (keys.wKey.isPressed || keys.upArrowKey.isPressed) throttle++;
                if (keys.sKey.isPressed || keys.downArrowKey.isPressed) throttle--;
                if (keys.dKey.isPressed || keys.rightArrowKey.isPressed) steer++;
                if (keys.aKey.isPressed || keys.leftArrowKey.isPressed) steer--;
                brake = keys.spaceKey.isPressed;
            }
            if (pad != null)
            {
                if (steer == 0f) steer = pad.leftStick.ReadValue().x;
                if (throttle == 0f) throttle = pad.rightTrigger.ReadValue() - pad.leftTrigger.ReadValue();
                brake |= pad.buttonSouth.isPressed;
            }
            Truck.Drive(throttle, steer, brake);
        }

        void OnEnable()
        {
            if (previous) previous.enabled = false;
            if (view) view.enabled = true;
        }

        void OnDisable()
        {
            smokeUntil = 0f;
            if (Truck) Truck.Drive(0f, 0f, false);
            if (view) view.enabled = false;
            if (previous) previous.enabled = true;
        }

        void OnDestroy()
        {
            if (Truck) Destroy(Truck.gameObject);
        }
    }
}
