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
        [SerializeField] private float dashSpeedMultiplier = 2f;
        [SerializeField] private float dashDuration = 0.18f;
        [SerializeField] private float dashCooldown = 1.2f;
        [SerializeField] private int playerId = 1;

        private CharacterController characterController;
        private float verticalVelocity;
        private float dashTimer;
        private float dashCooldownTimer;
        private float stunTimer;
        private float hitDebuffTimer;

        public bool IsDashing => dashTimer > 0f;
        public bool IsHitDebuffed => hitDebuffTimer > 0f;
        public int PlayerId => playerId;
        public float DashCharge01 =>
            dashCooldown <= 0f
                ? 1f
                : Mathf.Clamp01(
                    1f - dashCooldownTimer / dashCooldown);

        public void Configure(PlayerInputHandler handler, float speed, float gravity)
        {
            inputHandler = handler;
            movementSpeed = speed;
            gravityMultiplier = gravity;
        }

        public void ConfigurePlayerId(int id)
        {
            playerId = id;
        }

        public void ApplyStun(float duration)
        {
            stunTimer = Mathf.Max(stunTimer, duration);
        }

        public void ApplyHitDebuff(float duration)
        {
            hitDebuffTimer = Mathf.Max(hitDebuffTimer, duration);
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

            stunTimer = Mathf.Max(0f, stunTimer - Time.deltaTime);
            hitDebuffTimer =
                Mathf.Max(0f, hitDebuffTimer - Time.deltaTime);

            if (inputHandler.DashPressed &&
                dashCooldownTimer <= 0f &&
                inputHandler.Movement.sqrMagnitude > 0.01f)
            {
                dashTimer = dashDuration;
                dashCooldownTimer = dashCooldown;
            }

            dashTimer = Mathf.Max(0f, dashTimer - Time.deltaTime);
            dashCooldownTimer =
                Mathf.Max(0f, dashCooldownTimer - Time.deltaTime);

            float currentMovementSpeed =
                movementSpeed *
                (IsDashing ? dashSpeedMultiplier : 1f) *
                (IsHitDebuffed ? 0.35f : 1f) *
                (stunTimer > 0f ? 0f : 1f);
            Vector3 horizontalVelocity = transform.TransformDirection(
                new Vector3(inputHandler.Movement.x, 0f, inputHandler.Movement.y));
            horizontalVelocity *= currentMovementSpeed;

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
