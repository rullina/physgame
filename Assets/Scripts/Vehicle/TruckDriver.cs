using Meadow.Ui;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Meadow.Vehicle
{
    /// <summary>
    /// Keyboard and gamepad for the truck, its follow camera and the controls hint.
    /// Does nothing while TruckController.ExternalControl is set.
    /// </summary>
    public sealed class TruckDriver : MonoBehaviour
    {
        TruckController truck;
        TruckCamera view;
        bool help = true;

        public void Build(TruckController owner) => truck = owner;

        void Update()
        {
            if (truck.ExternalControl)
            {
                if (view) view.enabled = false;
                return;
            }
            if (!view) view = TruckCamera.Attach(truck);
            view.enabled = true;

            var keys = Keyboard.current;
            var pad = Gamepad.current;
            float throttle = 0, steer = 0;
            bool handbrake = false, right = false;
            if (keys != null)
            {
                if (keys.wKey.isPressed || keys.upArrowKey.isPressed) throttle += 1;
                if (keys.sKey.isPressed || keys.downArrowKey.isPressed) throttle -= 1;
                if (keys.dKey.isPressed || keys.rightArrowKey.isPressed) steer += 1;
                if (keys.aKey.isPressed || keys.leftArrowKey.isPressed) steer -= 1;
                handbrake = keys.spaceKey.isPressed;
                right = keys.rKey.wasPressedThisFrame;
                if (keys.hKey.wasPressedThisFrame) help = !help;
            }
            if (pad != null)
            {
                var stick = pad.leftStick.ReadValue();
                if (Mathf.Abs(stick.x) > Mathf.Abs(steer)) steer = stick.x;
                float pedals = pad.rightTrigger.ReadValue() - pad.leftTrigger.ReadValue();
                if (Mathf.Abs(pedals) > Mathf.Abs(throttle)) throttle = pedals;
                handbrake |= pad.buttonSouth.isPressed;
                right |= pad.selectButton.wasPressedThisFrame;
            }
            truck.Drive(throttle, steer, handbrake);
            if (right) truck.RightTruck();
        }

        void OnGUI()
        {
            if (!truck || truck.ExternalControl) return;
            GUI.skin.font = MeadowUi.Body;
            string text = $"Truck   {Mathf.Abs(truck.Speed) * 3.6f:0} km/h" +
                          (truck.Speed < -.3f ? "   reversing" : "") +
                          $"   {truck.GroundedWheels} wheels down" +
                          (truck.Holding ? "   holding" : "") +
                          (truck.Tipped ? "   tipped over: press R" : "");
            if (help)
                text += "\nWASD or arrows drive, S brakes then reverses, Space handbrake" +
                        "\nClick to look with the mouse, Esc to release, wheel to zoom" +
                        "\nR right the truck, H hide this";
            var style = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.UpperLeft, fontSize = 15, padding = new RectOffset(10, 10, 8, 8)
            };
            var content = new GUIContent(text);
            var size = style.CalcSize(content);
            GUI.Box(new Rect(12, 12, size.x, size.y), content, style);
        }
    }
}
