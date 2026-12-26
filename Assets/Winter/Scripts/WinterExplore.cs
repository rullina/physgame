using System.Collections.Generic;
using Meadow.Movement;
using Meadow.Ui;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Meadow.Winter
{
    /// <summary>Puts the explorer on the winter map when Play starts, with the movement test's controls.</summary>
    public sealed class WinterExplore : MonoBehaviour
    {
        WinterMap map;
        ExplorerRagdoll explorer;
        OrbitCamera orbit;
        int place;
        bool help = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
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
            var feet = Feet(0);
            // The rigged explorer takes its material from the object it replaces.
            var stand = new GameObject("Explorer start");
            stand.transform.position = feet;
            var mark = new GameObject("Paint");
            mark.transform.SetParent(stand.transform, false);
            mark.AddComponent<MeshRenderer>().sharedMaterial = map.explorerPaint;
            explorer = new GameObject("Explorer").AddComponent<ExplorerRagdoll>();
            explorer.Build(stand.transform, feet);
            explorer.Teleport(feet, WinterLayout.Places[0].Facing);
            orbit = view.gameObject.AddComponent<OrbitCamera>();
            orbit.Follow(explorer, solid);
            orbit.Snap(WinterLayout.Places[0].Facing, 14);
        }

        // Just above the road at a place.
        static Vector3 Feet(int index)
        {
            var at = WinterLayout.Places[index].Position;
            return Physics.Raycast(at + Vector3.up * 6, Vector3.down, out var hit, 20)
                ? hit.point + Vector3.up * .05f
                : at + Vector3.up * .5f;
        }

        void Go(int index)
        {
            place = index;
            explorer.Teleport(Feet(index), WinterLayout.Places[index].Facing);
            orbit.Snap(WinterLayout.Places[index].Facing, 14);
        }

        void Update()
        {
            if (!explorer) return;
            var keys = Keyboard.current;
            var pad = Gamepad.current;
            var move = Vector2.zero;
            bool sprint = false, jump = false, flop = false, reset = false;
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
                if (keys.digit1Key.wasPressedThisFrame) Go(0);
                if (keys.digit2Key.wasPressedThisFrame) Go(1);
                if (keys.digit3Key.wasPressedThisFrame) Go(2);
                if (keys.digit4Key.wasPressedThisFrame) Go(3);
                if (keys.digit5Key.wasPressedThisFrame) Go(4);
                if (keys.hKey.wasPressedThisFrame) help = !help;
                if (keys.cKey.wasPressedThisFrame) explorer.NextExplorer();
                if (keys.xKey.wasPressedThisFrame) explorer.NextOutfit();
            }
            if (pad != null)
            {
                var stick = pad.leftStick.ReadValue();
                if (stick.sqrMagnitude > move.sqrMagnitude) move = stick;
                sprint |= pad.rightTrigger.isPressed || pad.leftStickButton.isPressed;
                jump |= pad.buttonSouth.wasPressedThisFrame;
                flop |= pad.buttonEast.wasPressedThisFrame;
                reset |= pad.selectButton.wasPressedThisFrame;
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
            if (!explorer || !help) return;
            GUI.skin.font = MeadowUi.Body;
            var style = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.UpperLeft, fontSize = 15, padding = new RectOffset(10, 10, 8, 8)
            };
            var content = new GUIContent("WASD move, Shift sprint, Space jump, Q flop, R back" +
                                         "\n1 to 5 visit places, click to look, H hide this");
            var size = style.CalcSize(content);
            GUI.Box(new Rect(12, 12, size.x, size.y), content, style);
        }
    }
}
