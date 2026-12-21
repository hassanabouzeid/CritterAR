// CritterAR - turns touch, gamepad and keyboard input into creature commands.
//
// Movement is camera-relative: pushing the stick "up" moves the creature away from the phone,
// whichever way you're standing. Sources are combined, so a Bluetooth controller works alongside
// the on-screen controls (and keyboard works in the Editor).

using CritterAR.Character;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CritterAR.Controls
{
    public class CritterInputHub : MonoBehaviour
    {
        public Camera arCamera;
        public VirtualJoystick joystick;
        public HoldButton jumpButton;
        public HoldButton runButton;
        public HoldButton actionButton;

        public CritterMotor Target { get; set; }

        private void Update()
        {
            if (Target == null || arCamera == null) return;

            Vector2 stick = joystick != null ? joystick.Value : Vector2.zero;
            bool run = runButton != null && runButton.IsHeld;
            bool jump = jumpButton != null && jumpButton.ConsumePress();
            bool action = actionButton != null && actionButton.ConsumePress();

            var pad = Gamepad.current;
            if (pad != null)
            {
                Vector2 ps = pad.leftStick.ReadValue();
                if (ps.sqrMagnitude > stick.sqrMagnitude) stick = ps;
                run |= pad.rightTrigger.isPressed || pad.leftShoulder.isPressed;
                jump |= pad.buttonSouth.wasPressedThisFrame;
                action |= pad.buttonWest.wasPressedThisFrame;
            }

            var kb = Keyboard.current; // Editor testing
            if (kb != null)
            {
                Vector2 k = new(
                    (kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0),
                    (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0));
                if (k.sqrMagnitude > stick.sqrMagnitude) stick = k.normalized;
                run |= kb.leftShiftKey.isPressed;
                jump |= kb.spaceKey.wasPressedThisFrame;
                action |= kb.eKey.wasPressedThisFrame;
            }

            Target.SetInput(CameraRelative(stick), run, jump, action);
        }

        private Vector3 CameraRelative(Vector2 stick)
        {
            Transform cam = arCamera.transform;
            Vector3 forward = Vector3.ProjectOnPlane(cam.forward, Vector3.up);
            if (forward.sqrMagnitude < 1e-4f) forward = Vector3.ProjectOnPlane(cam.up, Vector3.up); // looking straight down
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            return right * stick.x + forward * stick.y;
        }
    }
}
