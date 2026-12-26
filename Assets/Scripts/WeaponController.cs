using UnityEngine;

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

        private State state;
        private IceCreamRecipe readyRecipe;
        private IngredientDefinition rawIngredient;

        public State CurrentState => state;
        public IceCreamRecipe ReadyRecipe => readyRecipe;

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

            UpdateState();
        }

        private void OnDestroy()
        {
            if (inventory != null)
            {
                inventory.InventoryChanged -= UpdateState;
            }
        }

        private void Update()
        {
            if (inputHandler == null)
            {
                return;
            }

            inputHandler.ReadInput();
            if (inputHandler.ShootPressed)
            {
                TryShoot();
            }
        }

        private void TryShoot()
        {
            if (projectilePrefab == null ||
                playerCamera == null)
            {
                return;
            }

            bool hasRecipe = state == State.ReadyToShoot &&
                              readyRecipe != null;
            bool hasRawIngredient = !hasRecipe &&
                                    inventory != null &&
                                    !inventory.IsEmpty;

            if (!hasRecipe && !hasRawIngredient)
            {
                return;
            }

            ProjectileController projectile =
                Instantiate(
                    projectilePrefab,
                    playerCamera.transform.position +
                    playerCamera.transform.forward * 1.2f,
                    playerCamera.transform.rotation);
            rawIngredient =
                hasRecipe
                    ? null
                    : inventory.BaseIngredient ??
                      inventory.Topping;
            projectile.Initialize(
                hasRecipe ? readyRecipe : null,
                playerId,
                deliveryHandler,
                projectileSpeed,
                projectileLifetime,
                playerCamera.transform.forward,
                rawIngredient);

            inventory.Clear();
            readyRecipe = null;
            UpdateState();
        }

        private void UpdateState()
        {
            readyRecipe = null;

            if (inventory == null)
            {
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
                    out readyRecipe))
            {
                state = State.ReadyToShoot;
            }
            else if (hasBase)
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
