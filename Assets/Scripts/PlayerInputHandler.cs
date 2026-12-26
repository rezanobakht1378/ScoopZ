using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ScoopZ
{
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
            public Key dash;
        }

        [SerializeField] private KeyboardKeyBindings keyBindings;

        public Vector2 Movement { get; private set; }
        public bool PickupPressed { get; private set; }
        public bool ShootPressed { get; private set; }
        public bool DashPressed { get; private set; }
        public float RotationAxis { get; private set; }
        public string PickupKeyName =>
            keyBindings.pickup == Key.None
                ? "E"
                : keyBindings.pickup.ToString();

        public void Configure(KeyboardKeyBindings bindings)
        {
            keyBindings = bindings;
        }

        public void ReadInput()
        {
            Keyboard keyboard = Keyboard.current;
            Gamepad gamepad = Gamepad.current;
            Joystick joystick = Joystick.current;

            float horizontal = 0f;
            float vertical = 0f;
            float rotation = 0f;

            if (keyboard != null)
            {
                horizontal = GetAxis(
                    keyboard,
                    keyBindings.left,
                    keyBindings.right);
                vertical = GetAxis(
                    keyboard,
                    keyBindings.backward,
                    keyBindings.forward);
                rotation = GetAxis(
                    keyboard,
                    keyBindings.rotateLeft,
                    keyBindings.rotateRight);

                PickupPressed =
                    keyboard[keyBindings.pickup].wasPressedThisFrame;
                ShootPressed =
                    keyboard[keyBindings.shoot].wasPressedThisFrame;
                DashPressed =
                    keyBindings.dash != Key.None &&
                    keyboard[keyBindings.dash].wasPressedThisFrame;
            }
            else
            {
                PickupPressed = false;
                ShootPressed = false;
                DashPressed = false;
            }

            if (gamepad != null)
            {
                Vector2 gamepadMovement =
                    gamepad.leftStick.ReadValue();
                horizontal += gamepadMovement.x;
                vertical += gamepadMovement.y;
                rotation += gamepad.rightStick.ReadValue().x;
                PickupPressed |=
                    gamepad.buttonSouth.wasPressedThisFrame;
                ShootPressed |=
                    gamepad.buttonEast.wasPressedThisFrame;
                DashPressed |=
                    gamepad.buttonWest.wasPressedThisFrame;
            }

            if (joystick != null)
            {
                Vector2 joystickMovement =
                    joystick.stick.ReadValue();
                horizontal += joystickMovement.x;
                vertical += joystickMovement.y;
                rotation += joystick.twist.ReadValue();
                float hatVertical =
                    joystick.hatswitch.y.ReadValue();
                PickupPressed |=
                    hatVertical > 0.5f;
                ShootPressed |=
                    hatVertical < -0.5f;
                DashPressed |=
                    joystick.trigger.wasPressedThisFrame;
            }

            Movement = Vector2.ClampMagnitude(
                new Vector2(horizontal, vertical),
                1f);
            RotationAxis = Mathf.Clamp(rotation, -1f, 1f);
        }

        private static float GetAxis(Keyboard keyboard, Key negative, Key positive)
        {
            float value = 0f;
            if (keyboard[negative].isPressed)
            {
                value -= 1f;
            }

            if (keyboard[positive].isPressed)
            {
                value += 1f;
            }

            return value;
        }
    }
}
