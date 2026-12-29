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
        [SerializeField] private float dashSpeedMultiplier = 6f;
        [SerializeField] private float dashDuration = 0.18f;
        [SerializeField] private float dashCooldown = 1.2f;
        [SerializeField] private int maxDashCharges = 3;
        [SerializeField] private int playerId = 1;
        [SerializeField] private MinimapFieldMap fieldMap;
        [SerializeField] private Vector2 arenaMin = new Vector2(-18f, -18f);
        [SerializeField] private Vector2 arenaMax = new Vector2(18f, 18f);

        private CharacterController characterController;
        private float verticalVelocity;
        private float dashTimer;
        private float dashRechargeTimer;
        private int dashCharges;
        private float stunTimer;
        private float hitDebuffTimer;
        private IngredientDefinition dirtySwatch;
        private bool splashWaitingForPanAttack;

        public bool IsDashing => dashTimer > 0f;
        public bool IsHitDebuffed => hitDebuffTimer > 0f;
        public bool IsStunned => stunTimer > 0f;
        public bool ShowsDirtyOverlay =>
            !splashWaitingForPanAttack &&
            (hitDebuffTimer > 0f || stunTimer > 0f);
        public IngredientDefinition DirtySwatch => dirtySwatch;
        public int PlayerId => playerId;
        public int DashCharges => dashCharges;
        public int MaxDashCharges => maxDashCharges;
        public float DashCharge01 =>
            maxDashCharges <= 0
                ? 1f
                : Mathf.Clamp01(
                    (dashCharges +
                     (dashCooldown <= 0f
                         ? 1f
                         : 1f - dashRechargeTimer / dashCooldown)) /
                    maxDashCharges);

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

        public void ConfigureArena(
            MinimapFieldMap map,
            Vector2 minimum,
            Vector2 maximum)
        {
            fieldMap = map;
            arenaMin = minimum;
            arenaMax = maximum;
        }

        public void ApplyMoveSpeed(float speed)
        {
            movementSpeed = speed;
        }

        public void ApplyStun(float duration)
        {
            stunTimer = Mathf.Max(stunTimer, duration);
        }

        public void ApplyHitDebuff(float duration)
        {
            hitDebuffTimer = Mathf.Max(hitDebuffTimer, duration);
        }

        public void ApplyIceCreamHit(
            IceCreamRecipe recipe,
            float duration)
        {
            ApplyIceCreamHit(recipe, duration, false);
        }

        public void ApplyIceCreamHit(
            IceCreamRecipe recipe,
            float duration,
            bool waitForPanAttack)
        {
            ApplyStun(duration);
            ApplyHitDebuff(duration);
            dirtySwatch = recipe == null ? null : recipe.BaseIngredient;
            splashWaitingForPanAttack =
                waitForPanAttack &&
                GameController.Instance != null &&
                GameController.Instance.IsPanAttackPlaying;
        }

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            if (inputHandler == null)
            {
                inputHandler = GetComponent<PlayerInputHandler>();
            }

            dashCharges = Mathf.Max(1, maxDashCharges);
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

            if (GameController.Instance == null ||
                !GameController.Instance.IsMatchActive)
            {
                return;
            }

            stunTimer = Mathf.Max(0f, stunTimer - Time.deltaTime);
            hitDebuffTimer =
                Mathf.Max(0f, hitDebuffTimer - Time.deltaTime);
            if (splashWaitingForPanAttack &&
                (GameController.Instance == null ||
                 !GameController.Instance.IsPanAttackPlaying))
            {
                splashWaitingForPanAttack = false;
            }

            if (inputHandler.DashPressed &&
                dashCharges > 0 &&
                stunTimer <= 0f &&
                inputHandler.Movement.sqrMagnitude > 0.01f)
            {
                dashTimer = dashDuration;
                dashCharges--;
                if (dashCharges < maxDashCharges &&
                    dashRechargeTimer <= 0f)
                {
                    dashRechargeTimer = dashCooldown;
                }
            }

            dashTimer = Mathf.Max(0f, dashTimer - Time.deltaTime);
            if (dashCharges < maxDashCharges)
            {
                dashRechargeTimer =
                    Mathf.Max(
                        0f,
                        dashRechargeTimer - Time.deltaTime);
                if (dashRechargeTimer <= 0f)
                {
                    dashCharges++;
                    if (dashCharges < maxDashCharges)
                    {
                        dashRechargeTimer = dashCooldown;
                    }
                }
            }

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
            KeepInsideArena();
        }

        private void KeepInsideArena()
        {
            Vector3 position = transform.position;
            Vector3 clamped = position;
            if (fieldMap != null &&
                fieldMap.TryClampToArea(position, 1f, out Vector3 fieldClamped))
            {
                clamped = fieldClamped;
            }
            else
            {
                clamped.x = Mathf.Clamp(position.x, arenaMin.x, arenaMax.x);
                clamped.z = Mathf.Clamp(position.z, arenaMin.y, arenaMax.y);
            }

            Vector3 correction = clamped - position;
            correction.y = 0f;
            if (correction.sqrMagnitude <= 0.000001f)
            {
                return;
            }

            characterController.Move(correction);
        }
    }
}
