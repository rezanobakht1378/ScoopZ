using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace ScoopZ
{
    [DefaultExecutionOrder(-50)]
    [DisallowMultipleComponent]
    public sealed class PlayerInputHandler : MonoBehaviour
    {
        [Serializable]
        public struct KeyboardKeyBindings
        {
            public Key forward;
            public Key backward;
            public Key left;
            public Key right;
            public Key pickup;
            public Key shoot;
            public Key rotateLeft;
            public Key rotateRight;
        }

        [SerializeField] private KeyboardKeyBindings keyBindings;
        [SerializeField] private int playerId = 1;
        [SerializeField] private float stickDeadzone = 0.2f;

        private int lastReadFrame = -1;
        private Vector2 lookRest;
        private bool lookRestCaptured;
        private bool lookUsesCentered01;

        public Vector2 Movement { get; private set; }
        public Vector2 Look { get; private set; }
        public bool PickupPressed { get; private set; }
        public bool ShootPressed { get; private set; }
        public bool DashPressed { get; private set; }
        public string PickupKeyName =>
            keyBindings.pickup == Key.None
                ? "E"
                : keyBindings.pickup.ToString();

        public void Configure(KeyboardKeyBindings bindings)
        {
            keyBindings = bindings;
        }

        public void ConfigurePlayerId(int id)
        {
            playerId = id;
        }

        private void Awake()
        {
            PlayerController controller = GetComponent<PlayerController>();
            if (controller != null)
            {
                playerId = controller.PlayerId;
            }
        }

        private void Update()
        {
            ReadInput();
        }

        public void ReadInput()
        {
            if (lastReadFrame == Time.frameCount)
            {
                return;
            }

            lastReadFrame = Time.frameCount;

            float horizontal = 0f;
            float vertical = 0f;
            float yaw = 0f;
            float pitch = 0f;
            PickupPressed = false;
            ShootPressed = false;
            DashPressed = false;

            ReadKeyboard(
                ref horizontal,
                ref vertical,
                ref yaw);
            ReadAssignedController(
                ref horizontal,
                ref vertical,
                ref yaw,
                ref pitch);

            Movement = Vector2.ClampMagnitude(
                new Vector2(horizontal, vertical),
                1f);
            Look = Vector2.ClampMagnitude(
                new Vector2(yaw, pitch),
                1f);
        }

        private void ReadKeyboard(
            ref float horizontal,
            ref float vertical,
            ref float yaw)
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            horizontal += GetAxis(
                keyboard,
                keyBindings.left,
                keyBindings.right);
            vertical += GetAxis(
                keyboard,
                keyBindings.backward,
                keyBindings.forward);
            yaw += GetAxis(
                keyboard,
                keyBindings.rotateLeft,
                keyBindings.rotateRight);

            PickupPressed |= WasPressed(keyboard, keyBindings.pickup);
            ShootPressed |= WasPressed(keyboard, keyBindings.shoot);
        }

        private void ReadAssignedController(
            ref float horizontal,
            ref float vertical,
            ref float yaw,
            ref float pitch)
        {
            int slot = Mathf.Max(0, playerId - 1);
            InputDevice device = GetControllerDevice(slot);
            if (device == null)
            {
                return;
            }

            if (device is Gamepad gamepad)
            {
                Vector2 move = ApplyDeadzone(gamepad.leftStick.ReadValue());
                Vector2 rawLook = gamepad.rightStick.ReadValue();
                if (rawLook.sqrMagnitude <= 0.0001f)
                {
                    rawLook = ReadDeviceLook(gamepad);
                }

                Vector2 gamepadLook =
                    ApplyDeadzone(NormalizeLook(rawLook));

                horizontal += move.x;
                vertical += move.y;
                yaw += gamepadLook.x;
                pitch += gamepadLook.y;
                PickupPressed |= gamepad.buttonSouth.wasPressedThisFrame;
                ShootPressed |=
                    gamepad.buttonEast.wasPressedThisFrame ||
                    gamepad.buttonWest.wasPressedThisFrame;
                DashPressed |= gamepad.rightShoulder.wasPressedThisFrame;
                return;
            }

            if (device is not Joystick joystick)
            {
                return;
            }

            Vector2 stick = ApplyDeadzone(ReadStick(joystick));
            horizontal += stick.x;
            vertical += stick.y;

            Vector2 joystickLook = ReadJoystickLook(joystick);
            yaw += joystickLook.x;
            pitch += joystickLook.y;

            PickupPressed |= WasPressed(FindButton(joystick, "button2"));
            ShootPressed |= WasJoystickShootPressed(joystick);
            DashPressed |= WasJoystickDashPressed(joystick);
        }

        private Vector2 ReadJoystickLook(Joystick joystick)
        {
            float z = ReadAxis(FindAxis(joystick, "z"));
            float rz = ReadAxis(FindAxis(joystick, "rz"));
            Vector2 stickLook = new Vector2(z, rz);
            if (stickLook.sqrMagnitude <= 0.0001f)
            {
                stickLook = ReadAnalogLookAxes(joystick);
            }

            Vector2 corrected = new Vector2(stickLook.y, -stickLook.x);
            return ApplyDeadzone(corrected);
        }

        private static Vector2 ReadAnalogLookAxes(Joystick joystick)
        {
            AxisControl first = null;
            AxisControl second = null;
            foreach (InputControl control in joystick.allControls)
            {
                if (control is ButtonControl ||
                    control is not AxisControl axis ||
                    axis.synthetic ||
                    IsMoveOrHatAxis(joystick, axis))
                {
                    continue;
                }

                if (first == null)
                {
                    first = axis;
                    continue;
                }

                second = axis;
                break;
            }

            if (first == null || second == null)
            {
                return Vector2.zero;
            }

            return new Vector2(first.ReadValue(), second.ReadValue());
        }

        private static AxisControl FindAxis(
            InputDevice device,
            string controlName)
        {
            return device == null
                ? null
                : device.TryGetChildControl<AxisControl>(controlName);
        }

        private static Vector2 ReadDeviceLook(InputDevice device)
        {
            if (device == null)
            {
                return Vector2.zero;
            }

            Vector2 best = Vector2.zero;
            bool found = false;
            ConsiderLook(device, "rightStick", ref best, ref found);
            ConsiderLook(device, "rx", "ry", ref best, ref found);
            ConsiderLook(device, "z", "rz", ref best, ref found);
            ConsiderLook(device, "rotationX", "rotationY", ref best, ref found);
            ConsiderLook(device, "look", ref best, ref found);
            if (found)
            {
                return best;
            }

            return ScanUnusedLookAxes(device);
        }

        private Vector2 NormalizeLook(Vector2 rawLook)
        {
            if (!lookRestCaptured &&
                rawLook.x > 0.25f &&
                rawLook.x < 0.75f &&
                rawLook.y > 0.25f &&
                rawLook.y < 0.75f)
            {
                lookRest = rawLook;
                lookUsesCentered01 = true;
                lookRestCaptured = true;
            }

            if (!lookUsesCentered01)
            {
                return rawLook;
            }

            return new Vector2(
                (rawLook.x - lookRest.x) * 2f,
                (rawLook.y - lookRest.y) * 2f);
        }

        private static void ConsiderLook(
            InputDevice device,
            string stickName,
            ref Vector2 best,
            ref bool found)
        {
            if (!TryReadNamedLook(device, stickName, out Vector2 look))
            {
                return;
            }

            found = true;
            if (Mathf.Abs(look.x) > Mathf.Abs(best.x))
            {
                best.x = look.x;
            }

            if (Mathf.Abs(look.y) > Mathf.Abs(best.y))
            {
                best.y = look.y;
            }
        }

        private static void ConsiderLook(
            InputDevice device,
            string xName,
            string yName,
            ref Vector2 best,
            ref bool found)
        {
            if (!TryReadNamedLook(device, xName, yName, out Vector2 look))
            {
                return;
            }

            found = true;
            if (Mathf.Abs(look.x) > Mathf.Abs(best.x))
            {
                best.x = look.x;
            }

            if (Mathf.Abs(look.y) > Mathf.Abs(best.y))
            {
                best.y = look.y;
            }
        }

        private static bool TryReadNamedLook(
            InputDevice device,
            string stickName,
            out Vector2 look)
        {
            look = Vector2.zero;
            StickControl stick =
                device.TryGetChildControl<StickControl>(stickName);
            if (stick == null)
            {
                return false;
            }

            look = stick.ReadValue();
            return true;
        }

        private static bool TryReadNamedLook(
            InputDevice device,
            string xName,
            string yName,
            out Vector2 look)
        {
            look = Vector2.zero;
            AxisControl lookX =
                device.TryGetChildControl<AxisControl>(xName);
            AxisControl lookY =
                device.TryGetChildControl<AxisControl>(yName);
            if (lookX == null || lookY == null)
            {
                return false;
            }

            if (device is Joystick joystick &&
                joystick.twist != null &&
                (lookX == joystick.twist || lookY == joystick.twist) &&
                xName != "rx")
            {
                return false;
            }

            look = new Vector2(
                lookX.ReadValue(),
                lookY.ReadValue());
            return true;
        }

        private static Vector2 ScanUnusedLookAxes(InputDevice device)
        {
            AxisControl first = null;
            AxisControl second = null;
            foreach (InputControl control in device.allControls)
            {
                if (control is ButtonControl ||
                    control is not AxisControl axis ||
                    axis.synthetic ||
                    IsMoveOrHatAxis(device, axis))
                {
                    continue;
                }

                if (first == null)
                {
                    first = axis;
                    continue;
                }

                second = axis;
                break;
            }

            if (first == null || second == null)
            {
                return Vector2.zero;
            }

            return new Vector2(first.ReadValue(), second.ReadValue());
        }

        private static bool IsMoveOrHatAxis(
            InputDevice device,
            AxisControl axis)
        {
            string path = axis.path;
            if (path.IndexOf("/stick/", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                path.IndexOf("/hat", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                path.IndexOf("/leftStick/", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                path.IndexOf("/rightStick/", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            if (device is Joystick joystick)
            {
                if (joystick.stick != null &&
                    (axis == joystick.stick.x || axis == joystick.stick.y))
                {
                    return true;
                }

                if (joystick.hatswitch != null &&
                    (axis == joystick.hatswitch.x ||
                     axis == joystick.hatswitch.y))
                {
                    return true;
                }
            }

            return false;
        }

        private static InputDevice GetControllerDevice(int slot)
        {
            if (slot < 0)
            {
                return null;
            }

            int found = 0;
            for (int i = 0; i < Gamepad.all.Count; i++)
            {
                if (found == slot)
                {
                    return Gamepad.all[i];
                }

                found++;
            }

            for (int i = 0; i < InputSystem.devices.Count; i++)
            {
                InputDevice device = InputSystem.devices[i];
                if (device is not Joystick joystick || device is Gamepad)
                {
                    continue;
                }

                if (found == slot)
                {
                    return joystick;
                }

                found++;
            }

            return null;
        }

        private static bool WasJoystickShootPressed(Joystick joystick)
        {
            return
                WasPressed(joystick.trigger) ||
                WasPressed(FindButton(joystick, "button1")) ||
                WasPressed(FindButton(joystick, "button3")) ||
                WasPressed(FindButton(joystick, "x")) ||
                WasPressed(FindButton(joystick, "buttonWest"));
        }

        private static bool WasJoystickDashPressed(Joystick joystick)
        {
            return
                WasPressed(FindButton(joystick, "rightShoulder")) ||
                WasPressed(FindButton(joystick, "r1")) ||
                WasPressed(FindButton(joystick, "button6"));
        }

        private Vector2 ApplyDeadzone(Vector2 value)
        {
            return value.magnitude < stickDeadzone
                ? Vector2.zero
                : value;
        }

        private float ApplyDeadzone(float value)
        {
            return Mathf.Abs(value) < stickDeadzone ? 0f : value;
        }

        private static Vector2 ReadStick(Joystick joystick)
        {
            return joystick.stick != null
                ? joystick.stick.ReadValue()
                : Vector2.zero;
        }

        private static Vector2 ReadHat(Joystick joystick)
        {
            return joystick.hatswitch != null
                ? joystick.hatswitch.ReadValue()
                : Vector2.zero;
        }

        private static float ReadAxis(AxisControl axis)
        {
            return axis != null ? axis.ReadValue() : 0f;
        }

        private static ButtonControl FindButton(
            Joystick joystick,
            string controlName)
        {
            return joystick.TryGetChildControl<ButtonControl>(controlName);
        }

        private static bool WasPressed(ButtonControl button)
        {
            return button != null && button.wasPressedThisFrame;
        }

        private static bool WasPressed(Keyboard keyboard, Key key)
        {
            return key != Key.None && keyboard[key].wasPressedThisFrame;
        }

        private static float GetAxis(
            Keyboard keyboard,
            Key negative,
            Key positive)
        {
            float value = 0f;
            if (negative != Key.None && keyboard[negative].isPressed)
            {
                value -= 1f;
            }

            if (positive != Key.None && keyboard[positive].isPressed)
            {
                value += 1f;
            }

            return value;
        }
    }
}
