using UnityEngine;
using UnityEngine.Serialization;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class WeaponController : MonoBehaviour
    {
        public enum State
        {
            Empty,
            HoldingBaseIngredient,
            HoldingTopping,
            Mixing,
            ReadyToShoot
        }

        [SerializeField] private PlayerInputHandler inputHandler;
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private Camera playerCamera;
        [SerializeField] private RecipeBook recipeBook;
        [SerializeField] private ProjectileController projectilePrefab;
        [SerializeField] private DeliveryHandler deliveryHandler;
        [SerializeField] private int playerId;
        [SerializeField] private float projectileSpeed = 18f;
        [SerializeField] private float projectileLifetime = 5f;
        [SerializeField] private float gunMaxCharge = 100f;
        [FormerlySerializedAs("gunBaseCharge")]
        [SerializeField] private float gunChargeRate = 8f;
        [SerializeField] private float gunChargeRange = 6f;
        [SerializeField] private float ingredientShotCost = 12f;
        [SerializeField] private float iceCreamShotCost = 28f;
        [SerializeField] private float mixDuration = 1.5f;
        [SerializeField] private float ingredientShotScale = 0.7f;
        [SerializeField] private float iceCreamShotScale = 0.35f;
        [SerializeField] private Transform chargeBase;

        private State state;
        private IceCreamRecipe readyRecipe;
        private IceCreamRecipe pendingRecipe;
        private float gunCharge;
        private float mixTimer;
        private bool lowChargeWarningArmed = true;
        private const float ChargeEndedThreshold01 = 0.1f;

        public State CurrentState => state;
        public IceCreamRecipe ReadyRecipe => readyRecipe;
        public IceCreamRecipe PendingRecipe => pendingRecipe;
        public IceCreamRecipe DisplayRecipe =>
            readyRecipe != null ? readyRecipe : pendingRecipe;
        public float MixDuration => mixDuration;
        public float MixProgress01 =>
            state != State.Mixing || mixDuration <= 0f
                ? (state == State.ReadyToShoot ? 1f : 0f)
                : Mathf.Clamp01(1f - mixTimer / mixDuration);
        public float GunCharge => gunCharge;
        public float GunMaxCharge => gunMaxCharge;
        public float GunCharge01 =>
            gunMaxCharge <= 0f
                ? 0f
                : Mathf.Clamp01(gunCharge / gunMaxCharge);
        public bool IsMixing => state == State.Mixing;
        public bool IsReady =>
            state == State.ReadyToShoot && readyRecipe != null;
        public bool IsCharging =>
            gunCharge < gunMaxCharge &&
            gunChargeRate > 0f &&
            IsNearChargeBase();

        public IceCreamRecipe TakeReadyRecipe()
        {
            IceCreamRecipe recipe = readyRecipe;
            if (recipe == null)
            {
                return null;
            }

            readyRecipe = null;
            UpdateState();
            return recipe;
        }

        public bool CanTakeReadyRecipe()
        {
            return state != State.Mixing &&
                   state != State.ReadyToShoot;
        }

        public bool TryGiveReadyRecipe(IceCreamRecipe recipe)
        {
            if (recipe == null || !CanTakeReadyRecipe())
            {
                return false;
            }

            pendingRecipe = null;
            mixTimer = 0f;
            readyRecipe = recipe;
            if (inventory != null)
            {
                inventory.Clear();
            }

            state = State.ReadyToShoot;
            return true;
        }

        public void Configure(
            PlayerInputHandler handler,
            PlayerInventory playerInventory,
            Camera camera,
            RecipeBook book,
            ProjectileController prefab,
            DeliveryHandler handlerForDelivery,
            int id)
        {
            inputHandler = handler;
            inventory = playerInventory;
            playerCamera = camera;
            recipeBook = book;
            projectilePrefab = prefab;
            deliveryHandler = handlerForDelivery;
            playerId = id;

            if (inventory != null)
            {
                inventory.InventoryChanged -= UpdateState;
                inventory.InventoryChanged += UpdateState;
            }

            UpdateState();
        }

        public void ApplyProjectileSpeed(float speed)
        {
            projectileSpeed = speed;
        }

        public void ApplyGunSettings(
            float maxCharge,
            float chargeRate,
            float chargeRange,
            float ingredientCost,
            float iceCreamCost,
            float mixTime)
        {
            gunMaxCharge = Mathf.Max(1f, maxCharge);
            gunChargeRate = Mathf.Max(0f, chargeRate);
            gunChargeRange = Mathf.Max(0f, chargeRange);
            ingredientShotCost = Mathf.Max(0f, ingredientCost);
            iceCreamShotCost = Mathf.Max(0f, iceCreamCost);
            mixDuration = Mathf.Max(0f, mixTime);
            gunCharge = gunMaxCharge;
        }

        public void ConfigureChargeBase(Transform playerBase)
        {
            chargeBase = playerBase;
        }

        public void ResetForNewMatch()
        {
            readyRecipe = null;
            pendingRecipe = null;
            mixTimer = 0f;
            gunCharge = gunMaxCharge;
            lowChargeWarningArmed = true;
            StopChargeAudio();
            StopChargeEndedAudio();
            if (inventory != null)
            {
                inventory.Clear();
            }

            UpdateState();
        }

        private void Awake()
        {
            if (inputHandler == null)
            {
                inputHandler = GetComponent<PlayerInputHandler>();
            }

            if (inventory == null)
            {
                inventory = GetComponent<PlayerInventory>();
            }

            if (playerCamera == null)
            {
                playerCamera = GetComponentInChildren<Camera>();
            }

            if (inventory != null)
            {
                inventory.InventoryChanged += UpdateState;
            }

            gunCharge = gunMaxCharge;
            UpdateState();
        }

        private void OnDestroy()
        {
            StopChargeAudio();
            StopChargeEndedAudio();
            if (inventory != null)
            {
                inventory.InventoryChanged -= UpdateState;
            }
        }

        private void Update()
        {
            if (GameController.Instance == null ||
                !GameController.Instance.IsMatchActive)
            {
                StopChargeAudio();
                StopChargeEndedAudio();
                return;
            }

            RechargeGun();
            TickMix();

            if (inputHandler != null)
            {
                inputHandler.ReadInput();
                if (inputHandler.ShootPressed)
                {
                    TryShoot();
                }
            }

            UpdateChargeAudio();
        }

        private void RechargeGun()
        {
            bool canCharge =
                gunCharge < gunMaxCharge &&
                gunChargeRate > 0f &&
                IsNearChargeBase();
            if (!canCharge)
            {
                gunCharge = Mathf.Min(gunCharge, gunMaxCharge);
                return;
            }

            float chargeRate = gunChargeRate;
            if (GameController.Instance != null)
            {
                chargeRate *= GameController.Instance.WarmupChargeMultiplier;
            }

            gunCharge = Mathf.Min(
                gunMaxCharge,
                gunCharge + chargeRate * Time.deltaTime);
        }

        private void UpdateChargeAudio()
        {
            if (IsCharging)
            {
                lowChargeWarningArmed = true;
                StopChargeEndedAudio();
                if (AudioController.Instance != null)
                {
                    AudioController.Instance.StartPowerCharge(playerId);
                }

                return;
            }

            StopChargeAudio();
            if (GunCharge01 >= ChargeEndedThreshold01)
            {
                lowChargeWarningArmed = true;
                return;
            }

            if (!lowChargeWarningArmed)
            {
                return;
            }

            lowChargeWarningArmed = false;
            if (AudioController.Instance != null)
            {
                AudioController.Instance.PlayChargeEnded(playerId);
            }
        }

        private void StopChargeAudio()
        {
            if (AudioController.Instance != null)
            {
                AudioController.Instance.StopPowerCharge(playerId);
            }
        }

        private void StopChargeEndedAudio()
        {
            if (AudioController.Instance != null)
            {
                AudioController.Instance.StopChargeEnded(playerId);
            }
        }

        private bool IsNearChargeBase()
        {
            if (chargeBase == null || gunChargeRange <= 0f)
            {
                return false;
            }

            Vector3 offset = transform.position - chargeBase.position;
            offset.y = 0f;
            return offset.sqrMagnitude <=
                gunChargeRange * gunChargeRange;
        }

        private void TickMix()
        {
            if (state != State.Mixing)
            {
                return;
            }

            mixTimer -= Time.deltaTime;
            if (mixTimer > 0f)
            {
                return;
            }

            readyRecipe = pendingRecipe;
            pendingRecipe = null;
            mixTimer = 0f;
            if (readyRecipe != null && inventory != null)
            {
                inventory.Clear();
            }

            state = readyRecipe != null
                ? State.ReadyToShoot
                : State.Empty;
        }

        private void TryShoot()
        {
            if (projectilePrefab == null ||
                playerCamera == null ||
                state == State.Mixing)
            {
                return;
            }

            bool hasRecipe = IsReady;
            bool hasRawIngredient =
                !hasRecipe &&
                inventory != null &&
                !inventory.IsEmpty;
            if (!hasRecipe && !hasRawIngredient)
            {
                return;
            }

            float shotCost = hasRecipe
                ? iceCreamShotCost
                : ingredientShotCost;
            if (gunCharge < shotCost)
            {
                return;
            }

            ProjectileController projectile =
                Instantiate(
                    projectilePrefab,
                    playerCamera.transform.position +
                    playerCamera.transform.forward * 1.2f,
                    playerCamera.transform.rotation);
            IngredientDefinition rawIngredient =
                hasRecipe
                    ? null
                    : inventory.BaseIngredient ??
                      inventory.Topping;
            GameObject visualPrefab = null;
            float visualScale = 1f;
            if (hasRecipe && GameController.Instance != null)
            {
                visualPrefab =
                    GameController.Instance.GetRecipeDisplayPrefab(
                        readyRecipe);
                visualScale = iceCreamShotScale;
            }
            else if (rawIngredient != null &&
                     GameController.Instance != null &&
                     GameController.Instance.Ingredients != null)
            {
                IngredientPickup pickupPrefab =
                    GameController.Instance.Ingredients.GetPrefab(
                        rawIngredient);
                visualPrefab =
                    pickupPrefab == null
                        ? null
                        : pickupPrefab.gameObject;
                visualScale = ingredientShotScale;
            }

            projectile.Initialize(
                hasRecipe ? readyRecipe : null,
                playerId,
                deliveryHandler,
                projectileSpeed,
                projectileLifetime,
                playerCamera.transform.forward,
                rawIngredient,
                visualPrefab,
                visualScale);

            if (AudioController.Instance != null)
            {
                AudioController.Instance.PlayShoot();
            }

            gunCharge = Mathf.Max(0f, gunCharge - shotCost);
            if (hasRecipe)
            {
                readyRecipe = null;
            }
            else
            {
                inventory.Clear();
            }

            pendingRecipe = null;
            UpdateState();
        }

        private void UpdateState()
        {
            if (readyRecipe != null)
            {
                pendingRecipe = null;
                mixTimer = 0f;
                state = State.ReadyToShoot;
                return;
            }

            if (inventory == null)
            {
                pendingRecipe = null;
                mixTimer = 0f;
                state = State.Empty;
                return;
            }

            bool hasBase = inventory.BaseIngredient != null;
            bool hasTopping = inventory.Topping != null;

            if (hasBase && hasTopping &&
                recipeBook != null &&
                recipeBook.TryGetRecipe(
                    inventory.BaseIngredient,
                    inventory.Topping,
                    out IceCreamRecipe recipe))
            {
                if (mixDuration <= 0f)
                {
                    readyRecipe = recipe;
                    pendingRecipe = null;
                    inventory.Clear();
                    state = State.ReadyToShoot;
                    return;
                }

                if (state == State.Mixing && pendingRecipe == recipe)
                {
                    return;
                }

                pendingRecipe = recipe;
                mixTimer = mixDuration;
                state = State.Mixing;
                if (AudioController.Instance != null)
                {
                    AudioController.Instance.PlayMix();
                }

                return;
            }

            pendingRecipe = null;
            mixTimer = 0f;
            if (hasBase)
            {
                state = State.HoldingBaseIngredient;
            }
            else if (hasTopping)
            {
                state = State.HoldingTopping;
            }
            else
            {
                state = State.Empty;
            }
        }
    }
}
