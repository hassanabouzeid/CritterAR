// CritterAR - turns touch, gamepad and keyboard input into one InputFrame per frame.
//
// Movement is camera-relative: pushing the stick "up" moves away from the phone, whichever way you
// stand. Sources are combined, so a Bluetooth controller works alongside the on-screen controls
// (and keyboard works in the Editor). ModeController reads `Current` and routes it to the robot on
// the ground or to the hover-tug in the air.

using UnityEngine;
using UnityEngine.InputSystem;

namespace CritterAR.Controls
{
    /// <summary>One frame of player intent. "Pressed" fields are true for one frame only.</summary>
    public struct InputFrame
    {
        public Vector3 Move;   // camera-relative, on the ground plane, magnitude 0..1
        public bool Run;       // held (toggle on touch)
        public bool Jump;      // pressed
        public bool Attack;    // pressed: belly-bump on the ground, ground-pound in the air
        public bool Fire;      // pressed: foam cannon
        public bool Roll;      // pressed
        public bool Shield;    // held
        public bool Up;        // held (flight)
        public bool Down;      // held (flight)
        public bool Boost;     // held (flight)
    }

    [DefaultExecutionOrder(-50)] // before ModeController and the motors
    public class CritterInputHub : MonoBehaviour
    {
        public Camera arCamera;
        public VirtualJoystick joystick;

        [Header("Ground buttons")]
        public HoldButton jumpButton;
        public HoldButton runButton;
        public HoldButton attackButton;
        public HoldButton fireButton;
        public HoldButton rollButton;
        public HoldButton shieldButton;

        [Header("Flight buttons")]
        public HoldButton upButton;
        public HoldButton downButton;
        public HoldButton boostButton;
        public HoldButton flightFireButton;

        public InputFrame Current { get; private set; }

        private void Update()
        {
            if (arCamera == null) return;
            var f = new InputFrame();

            Vector2 stick = joystick != null ? joystick.Value : Vector2.zero;
            f.Run = Held(runButton);
            f.Jump = Pressed(jumpButton);
            f.Attack = Pressed(attackButton);
            f.Fire = Pressed(fireButton) | Pressed(flightFireButton);
            f.Roll = Pressed(rollButton);
            f.Shield = Held(shieldButton);
            f.Up = Held(upButton);
            f.Down = Held(downButton);
            f.Boost = Held(boostButton);

            var pad = Gamepad.current;
            if (pad != null)
            {
                Vector2 ps = pad.leftStick.ReadValue();
                if (ps.sqrMagnitude > stick.sqrMagnitude) stick = ps;
                f.Run |= pad.leftShoulder.isPressed;
                f.Boost |= pad.leftShoulder.isPressed;
                f.Jump |= pad.buttonSouth.wasPressedThisFrame;
                f.Up |= pad.buttonSouth.isPressed;
                f.Down |= pad.buttonEast.isPressed;
                f.Attack |= pad.buttonWest.wasPressedThisFrame;
                f.Fire |= pad.rightTrigger.wasPressedThisFrame;
                f.Roll |= pad.buttonEast.wasPressedThisFrame;
                f.Shield |= pad.leftTrigger.isPressed;
            }

            var kb = Keyboard.current; // Editor testing
            if (kb != null)
            {
                Vector2 k = new(
                    (kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0),
                    (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0));
                if (k.sqrMagnitude > stick.sqrMagnitude) stick = k.normalized;
                f.Run |= kb.leftShiftKey.isPressed;
                f.Boost |= kb.leftShiftKey.isPressed;
                f.Jump |= kb.spaceKey.wasPressedThisFrame;
                f.Up |= kb.spaceKey.isPressed;
                f.Down |= kb.leftCtrlKey.isPressed;
                f.Attack |= kb.bKey.wasPressedThisFrame;
                f.Fire |= kb.fKey.wasPressedThisFrame;
                f.Roll |= kb.rKey.wasPressedThisFrame;
                f.Shield |= kb.gKey.isPressed;
            }

            f.Move = CameraRelative(stick);
            Current = f;
        }

        private static bool Held(HoldButton b) => b != null && b.isActiveAndEnabled && b.IsHeld;
        private static bool Pressed(HoldButton b) => b != null && b.isActiveAndEnabled && b.ConsumePress();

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
