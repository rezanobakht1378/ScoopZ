using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] private PlayerInputHandler inputHandler;
        [SerializeField] private Animator visualAnimator;
        [SerializeField] private RuntimeAnimatorController walkController;
        [SerializeField] private float movementSpeed = 5f;
        [SerializeField] private float animationDampTime = 0.08f;
        [SerializeField] private float moveAnimationThreshold = 0.05f;
        [SerializeField] private float gravityMultiplier = 2f;
        [SerializeField] private float dashSpeedMultiplier = 6f;
        [SerializeField] private float dashDuration = 0.18f;
        [SerializeField] private float dashCooldown = 1.2f;
        [SerializeField] private int maxDashCharges = 3;
        [SerializeField] private int playerId = 1;
        [SerializeField] private MinimapFieldMap fieldMap;
        [SerializeField] private Vector2 arenaMin = new Vector2(-18f, -18f);
        [SerializeField] private Vector2 arenaMax = new Vector2(18f, 18f);

        private static readonly int HorId = Animator.StringToHash("Hor");
        private static readonly int VertId = Animator.StringToHash("Vert");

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

        public void ConfigureVisual(
            Animator animator,
            RuntimeAnimatorController controller)
        {
            visualAnimator = animator;
            walkController = controller;
            PrepareVisualAnimator();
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

        public void ResetForNewMatch()
        {
            dashTimer = 0f;
            dashRechargeTimer = 0f;
            dashCharges = Mathf.Max(1, maxDashCharges);
            stunTimer = 0f;
            hitDebuffTimer = 0f;
            dirtySwatch = null;
            splashWaitingForPanAttack = false;
            verticalVelocity = 0f;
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
                UpdateVisualAnimation(Vector2.zero);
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

            float warmupMultiplier =
                GameController.Instance == null
                    ? 1f
                    : GameController.Instance.WarmupPlayerSpeedMultiplier;
            float currentMovementSpeed =
                movementSpeed *
                warmupMultiplier *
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
            UpdateVisualAnimation(
                stunTimer > 0f ? Vector2.zero : inputHandler.Movement);
        }

        private void PrepareVisualAnimator()
        {
            if (visualAnimator == null)
            {
                return;
            }

            visualAnimator.applyRootMotion = false;
            visualAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            visualAnimator.updateMode = AnimatorUpdateMode.Normal;
            if (walkController != null)
            {
                visualAnimator.runtimeAnimatorController = walkController;
            }

            visualAnimator.enabled =
                visualAnimator.runtimeAnimatorController != null;
            visualAnimator.speed = 1f;
            if (visualAnimator.enabled)
            {
                visualAnimator.Rebind();
                visualAnimator.Update(0f);
            }
        }

        private void UpdateVisualAnimation(Vector2 movement)
        {
            if (visualAnimator == null)
            {
                Transform visual = transform.Find("Player Visual");
                if (visual != null)
                {
                    visualAnimator = visual.GetComponent<Animator>();
                    PrepareVisualAnimator();
                }
            }

            if (visualAnimator == null)
            {
                return;
            }

            if (!visualAnimator.enabled ||
                visualAnimator.runtimeAnimatorController == null)
            {
                PrepareVisualAnimator();
            }

            if (!visualAnimator.enabled)
            {
                return;
            }

            if (movement.sqrMagnitude <=
                moveAnimationThreshold * moveAnimationThreshold)
            {
                movement = Vector2.zero;
            }

            visualAnimator.speed = 1f;
            visualAnimator.SetFloat(
                HorId,
                movement.x,
                animationDampTime,
                Time.deltaTime);
            visualAnimator.SetFloat(
                VertId,
                movement.y,
                animationDampTime,
                Time.deltaTime);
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
