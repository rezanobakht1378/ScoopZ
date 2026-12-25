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
        }

        [SerializeField] private KeyboardKeyBindings keyBindings;

        public Vector2 Movement { get; private set; }
        public bool PickupPressed { get; private set; }
        public bool ShootPressed { get; private set; }
        public float RotationAxis { get; private set; }

        public void Configure(KeyboardKeyBindings bindings)
        {
            keyBindings = bindings;
        }

        public void ReadInput()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                Movement = Vector2.zero;
                PickupPressed = false;
                ShootPressed = false;
                RotationAxis = 0f;
                return;
            }

            float horizontal = GetAxis(keyboard, keyBindings.left, keyBindings.right);
            float vertical = GetAxis(keyboard, keyBindings.backward, keyBindings.forward);
            Movement = Vector2.ClampMagnitude(new Vector2(horizontal, vertical), 1f);
            PickupPressed = keyboard[keyBindings.pickup].wasPressedThisFrame;
            ShootPressed = keyboard[keyBindings.shoot].wasPressedThisFrame;
            RotationAxis = GetAxis(
                keyboard,
                keyBindings.rotateLeft,
                keyBindings.rotateRight);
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
