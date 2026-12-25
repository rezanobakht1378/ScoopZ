using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] private PlayerInputHandler inputHandler;
        [SerializeField] private float movementSpeed = 5f;
        [SerializeField] private float gravityMultiplier = 2f;

        private CharacterController characterController;
        private float verticalVelocity;

        public void Configure(PlayerInputHandler handler, float speed, float gravity)
        {
            inputHandler = handler;
            movementSpeed = speed;
            gravityMultiplier = gravity;
        }

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            if (inputHandler == null)
            {
                inputHandler = GetComponent<PlayerInputHandler>();
            }
        }

        private void Update()
        {
            if (inputHandler == null)
            {
                Debug.LogError($"PlayerController on '{name}' requires a PlayerInputHandler.", this);
                enabled = false;
                return;
            }

            inputHandler.ReadInput();

            Vector3 horizontalVelocity = transform.TransformDirection(
                new Vector3(inputHandler.Movement.x, 0f, inputHandler.Movement.y));
            horizontalVelocity *= movementSpeed;

            if (characterController.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            verticalVelocity += Physics.gravity.y * gravityMultiplier * Time.deltaTime;
            Vector3 velocity = horizontalVelocity + Vector3.up * verticalVelocity;
            characterController.Move(velocity * Time.deltaTime);
        }
    }
}
