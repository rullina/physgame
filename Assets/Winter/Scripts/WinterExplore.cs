using System.Collections.Generic;
using Meadow.Movement;
using Meadow.Ui;
using Meadow.Vehicle;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Meadow.Winter
{
    /// <summary>
    /// Puts the explorer and the truck on the winter map when Play starts. E gets into the truck and out
    /// again. Walking uses the movement test's controls; the truck reads its own.
    /// </summary>
    public sealed class WinterExplore : MonoBehaviour
    {
        const float Reach = 4, ParkHeight = 500, ExitSpeed = 1.5f;

        WinterMap map;
        ExplorerRagdoll explorer;
        OrbitCamera orbit;
        TruckController truck;
        readonly List<Renderer> hidden = new List<Renderer>();
        int place;
        bool driving, help = true;

#if !PHYSGAME_TRIALS
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
#endif
        internal static void Boot()
        {
            var map = FindAnyObjectByType<WinterMap>();
            if (map) map.gameObject.AddComponent<WinterExplore>().map = map;
        }

        void Start()
        {
            var view = Camera.main;
            if (!map || !map.Root || !view || !map.explorerPaint)
            {
                Debug.LogError("Winter exploring needs the built map, its camera and the explorer material.");
                enabled = false;
                return;
            }

            var solid = new HashSet<Collider>(map.Ground.GetComponentsInChildren<Collider>());
            Physics.SyncTransforms();
            var camp = WinterLayout.Places[0];
            // Beside the parked truck, on the cabin side of the road.
            var feet = OnGround(camp.Position + Quaternion.Euler(0, camp.Facing, 0) * new Vector3(-2.6f, 0, .4f));
            Park(camp);
            // The rigged explorer takes its material from the object it replaces.
            var stand = new GameObject("Explorer start");
            stand.transform.position = feet;
            var mark = new GameObject("Paint");
            mark.transform.SetParent(stand.transform, false);
            mark.AddComponent<MeshRenderer>().sharedMaterial = map.explorerPaint;
            explorer = new GameObject("Explorer").AddComponent<ExplorerRagdoll>();
            explorer.Build(stand.transform, feet);
            explorer.Teleport(feet, camp.Facing);
            orbit = view.gameObject.AddComponent<OrbitCamera>();
            orbit.Follow(explorer, solid);
            orbit.Snap(camp.Facing, 14);
        }

        void Park(Place camp)
        {
            if (!map.truck)
            {
                Debug.LogWarning("Winter map has no truck prefab, so there is only walking.");
                return;
            }
            var item = Instantiate(map.truck, camp.Position + Vector3.up * .1f, Quaternion.Euler(0, camp.Facing, 0));
            truck = item.GetComponent<TruckController>();
            // Parked: its own input, camera and hint stay off until the explorer gets in.
            truck.ExternalControl = true;
            truck.Drive(0, 0, true);
        }

        // The surface under a point near the road.
        static Vector3 OnGround(Vector3 at) =>
            Physics.Raycast(at + Vector3.up * 4, Vector3.down, out var hit, 12)
                ? hit.point + Vector3.up * .05f
                : at + Vector3.up * .5f;

        void Go(int index)
        {
            place = index;
            var to = WinterLayout.Places[index];
            if (driving) truck.Teleport(to.Position + Vector3.up * .3f, to.Facing);
            else
            {
                explorer.Teleport(OnGround(to.Position), to.Facing);
                orbit.Snap(to.Facing, 14);
            }
        }

        bool Near => truck && Vector3.Distance(explorer.Feet, truck.transform.position) < Reach;

        void GetIn()
        {
            driving = true;
            explorer.enabled = false;
            hidden.Clear();
            foreach (var item in explorer.GetComponentsInChildren<Renderer>())
                if (item.enabled)
                {
                    item.enabled = false;
                    hidden.Add(item);
                }
            // Move the bodies out of the way, then hold them still. Disabling the objects or colliders instead
            // would lose the ragdoll's joint frames and ignored collision pairs.
            explorer.Teleport(truck.transform.position + Vector3.up * ParkHeight, truck.transform.eulerAngles.y);
            foreach (var body in explorer.GetComponentsInChildren<Rigidbody>())
            {
                body.collisionDetectionMode = CollisionDetectionMode.Discrete;
                body.detectCollisions = false;
                body.isKinematic = true;
            }
            orbit.enabled = false;
            truck.ExternalControl = false;
        }

        void GetOut()
        {
            var car = truck.transform;
            var side = Vector3.ProjectOnPlane(car.right, Vector3.up).normalized * 2.2f;
            // Left of the truck, else right, else on top: never through a wall of the gorge or off a drop.
            if (!Beside(car.position - side, out var feet) && !Beside(car.position + side, out feet))
                feet = car.position + Vector3.up * 2.6f;

            driving = false;
            truck.ExternalControl = true;
            truck.Drive(0, 0, true);
            foreach (var body in explorer.GetComponentsInChildren<Rigidbody>())
            {
                body.isKinematic = false;
                body.detectCollisions = true;
                body.collisionDetectionMode = CollisionDetectionMode.Continuous;
            }
            foreach (var item in hidden)
                if (item) item.enabled = true;
            explorer.enabled = true;
            float facing = car.eulerAngles.y;
            explorer.Teleport(feet, facing);
            orbit.enabled = true;
            orbit.Snap(facing, 14);
        }

        static bool Beside(Vector3 at, out Vector3 feet)
        {
            bool found = Physics.Raycast(at + Vector3.up * 2.5f, Vector3.down, out var hit, 4) &&
                         Mathf.Abs(hit.point.y - at.y) < 1.2f;
            feet = found ? hit.point + Vector3.up * .05f : at;
            return found;
        }

        void Update()
        {
            if (!explorer) return;
            var keys = Keyboard.current;
            var pad = Gamepad.current;
            var move = Vector2.zero;
            bool sprint = false, jump = false, flop = false, reset = false, use = false;
            if (keys != null)
            {
                if (keys.wKey.isPressed || keys.upArrowKey.isPressed) move.y += 1;
                if (keys.sKey.isPressed || keys.downArrowKey.isPressed) move.y -= 1;
                if (keys.dKey.isPressed || keys.rightArrowKey.isPressed) move.x += 1;
                if (keys.aKey.isPressed || keys.leftArrowKey.isPressed) move.x -= 1;
                move = Vector2.ClampMagnitude(move, 1);
                sprint = keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed;
                jump = keys.spaceKey.wasPressedThisFrame;
                flop = keys.qKey.wasPressedThisFrame;
                reset = keys.rKey.wasPressedThisFrame;
                use = keys.eKey.wasPressedThisFrame;
                if (keys.digit1Key.wasPressedThisFrame) Go(0);
                if (keys.digit2Key.wasPressedThisFrame) Go(1);
                if (keys.digit3Key.wasPressedThisFrame) Go(2);
                if (keys.digit4Key.wasPressedThisFrame) Go(3);
                if (keys.digit5Key.wasPressedThisFrame) Go(4);
                if (keys.hKey.wasPressedThisFrame && !driving) help = !help;
                if (keys.cKey.wasPressedThisFrame && !driving) explorer.NextExplorer();
                if (keys.xKey.wasPressedThisFrame && !driving) explorer.NextOutfit();
            }
            if (pad != null)
            {
                var stick = pad.leftStick.ReadValue();
                if (stick.sqrMagnitude > move.sqrMagnitude) move = stick;
                sprint |= pad.rightTrigger.isPressed || pad.leftStickButton.isPressed;
                jump |= pad.buttonSouth.wasPressedThisFrame;
                flop |= pad.buttonEast.wasPressedThisFrame;
                reset |= pad.selectButton.wasPressedThisFrame;
                use |= pad.buttonWest.wasPressedThisFrame;
            }

            // In the truck, TruckDriver reads the pedals, the wheel and R.
            if (driving)
            {
                if (use && Mathf.Abs(truck.Speed) < ExitSpeed) GetOut();
                return;
            }
            if (use && Near)
            {
                GetIn();
                return;
            }

            explorer.Wish = Quaternion.Euler(0, orbit.Yaw, 0) * new Vector3(move.x, 0, move.y);
            explorer.Sprint = sprint;
            if (jump) explorer.RequestJump();
            if (flop) explorer.Flop();

            // Off the map, or somehow under it.
            var at = explorer.Feet;
            if (reset || at.y < -40 || Mathf.Abs(at.x) > WinterLayout.Half || Mathf.Abs(at.z) > WinterLayout.Half)
                Go(place);
        }

        void OnGUI()
        {
            if (!explorer) return;
            GUI.skin.font = MeadowUi.Body;
            var style = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.UpperLeft, fontSize = 15, padding = new RectOffset(10, 10, 8, 8)
            };
            // The truck's own hint takes the top corner, so this one moves to the bottom while driving.
            string text = driving ? "E get out (when slow), 1 to 5 move the truck"
                : (help ? "WASD move, Shift sprint, Space jump, Q flop, R back" +
                          "\n1 to 5 visit places, click to look, H hide this" : "") +
                  (Near ? (help ? "\n" : "") + "E drive the truck" : "");
            if (text.Length == 0) return;
            var content = new GUIContent(text);
            var size = style.CalcSize(content);
            GUI.Box(new Rect(12, driving ? Screen.height - size.y - 12 : 12, size.x, size.y), content, style);
        }
    }
}
