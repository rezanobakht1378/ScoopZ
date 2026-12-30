using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class PlayerPickupController : MonoBehaviour
    {
        [SerializeField] private PlayerInputHandler inputHandler;
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private Camera playerCamera;
        [SerializeField] private float pickupDistance = 5f;
        [SerializeField] private float pickupPromptHeight = 0.45f;
        [SerializeField] private Sprite keyboardPromptSprite;
        [SerializeField] private Sprite joystickPromptSprite;
        [SerializeField] private Sprite slashPromptSprite;
        [SerializeField] private float promptIconSize = 0.55f;
        [SerializeField] private float promptSlashSize = 0.42f;
        [SerializeField] private float promptIconSpacing = 0.62f;

        private Transform promptRoot;
        private SpriteRenderer keyboardPrompt;
        private SpriteRenderer slashPrompt;
        private SpriteRenderer joystickPrompt;

        public bool CanCollect { get; private set; }
        public IngredientPickup CurrentCollectable { get; private set; }
        public FullIceCreamPickup CurrentIceCream { get; private set; }
        public event System.Action<IngredientDefinition> IngredientCollected;
        public event System.Action<IceCreamRecipe> IceCreamCollected;
        public string PickupKeyName =>
            inputHandler == null
                ? "E"
                : inputHandler.PickupKeyName;

        public void Configure(
            PlayerInputHandler handler,
            PlayerInventory playerInventory,
            Camera camera,
            float distance)
        {
            inputHandler = handler;
            inventory = playerInventory;
            playerCamera = camera;
            pickupDistance = distance;
        }

        public void ApplyPickupDistance(float distance)
        {
            pickupDistance = distance;
        }

        public void ApplyPromptHeight(float height)
        {
            pickupPromptHeight = Mathf.Max(0.05f, height);
        }

        public void ApplyPromptSprites(
            Sprite keyboardSprite,
            Sprite joystickSprite,
            Sprite slashSprite)
        {
            if (keyboardSprite != null)
            {
                keyboardPromptSprite = keyboardSprite;
            }

            if (joystickSprite != null)
            {
                joystickPromptSprite = joystickSprite;
            }

            if (slashSprite != null)
            {
                slashPromptSprite = slashSprite;
            }

            ApplyPromptVisuals();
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

            if (playerController == null)
            {
                playerController = GetComponent<PlayerController>();
            }

            if (playerCamera == null)
            {
                playerCamera = GetComponentInChildren<Camera>();
            }

            EnsurePrompt();
            HidePrompt();
        }

        private void Update()
        {
            if (inputHandler == null ||
                inventory == null ||
                playerCamera == null)
            {
                return;
            }

            if (GameController.Instance == null ||
                !GameController.Instance.IsMatchActive)
            {
                HidePrompt();
                CurrentCollectable = null;
                CurrentIceCream = null;
                CanCollect = false;
                return;
            }

            inputHandler.ReadInput();
            FindCollectables();
            CanCollect =
                CurrentCollectable != null || CurrentIceCream != null;
            RefreshWorldPrompt();
            if (!inputHandler.PickupPressed)
            {
                return;
            }

            if (CurrentIceCream != null)
            {
                WeaponController weapon =
                    GetComponent<WeaponController>();
                IceCreamRecipe recipe = CurrentIceCream.Recipe;
                if (CurrentIceCream.TryCollect(weapon))
                {
                    IceCreamCollected?.Invoke(recipe);
                }

                return;
            }

            if (CurrentCollectable == null)
            {
                return;
            }

            IngredientDefinition collected =
                CurrentCollectable.Definition;
            if (CurrentCollectable.TryCollect(inventory))
            {
                IngredientCollected?.Invoke(collected);
            }
        }

        private void LateUpdate()
        {
            Transform target = CurrentIceCream != null
                ? CurrentIceCream.transform
                : CurrentCollectable == null
                    ? null
                    : CurrentCollectable.transform;
            if (promptRoot == null ||
                !promptRoot.gameObject.activeSelf ||
                target == null)
            {
                return;
            }

            PlacePrompt(target);
        }

        private void OnDisable()
        {
            HidePrompt();
        }

        private void FindCollectables()
        {
            CurrentCollectable = null;
            CurrentIceCream = null;
            Collider[] colliders =
                Physics.OverlapSphere(
                    transform.position,
                    pickupDistance,
                    ~0,
                    QueryTriggerInteraction.Collide);
            float nearestDistance = float.MaxValue;
            WeaponController weapon = GetComponent<WeaponController>();

            foreach (Collider collider in colliders)
            {
                IngredientPickup pickup =
                    collider.GetComponentInParent<IngredientPickup>();
                if (pickup != null)
                {
                    IngredientIdentity identity =
                        pickup.GetComponent<IngredientIdentity>();
                    if (identity != null &&
                        inventory.CanAdd(identity.Definition))
                    {
                        float distance =
                            (pickup.transform.position -
                             transform.position).sqrMagnitude;
                        if (distance < nearestDistance)
                        {
                            nearestDistance = distance;
                            CurrentCollectable = pickup;
                            CurrentIceCream = null;
                        }
                    }
                }

                FullIceCreamPickup iceCream =
                    collider.GetComponentInParent<FullIceCreamPickup>();
                if (iceCream != null &&
                    iceCream.Recipe != null &&
                    weapon != null &&
                    weapon.CanTakeReadyRecipe())
                {
                    float distance =
                        (iceCream.transform.position -
                         transform.position).sqrMagnitude;
                    if (distance < nearestDistance)
                    {
                        nearestDistance = distance;
                        CurrentIceCream = iceCream;
                        CurrentCollectable = null;
                    }
                }
            }
        }

        private void RefreshWorldPrompt()
        {
            Transform target = CurrentIceCream != null
                ? CurrentIceCream.transform
                : CurrentCollectable == null
                    ? null
                    : CurrentCollectable.transform;
            if (target == null)
            {
                HidePrompt();
                return;
            }

            EnsurePrompt();
            ApplyPromptVisuals();
            if (promptRoot != null)
            {
                ApplyPromptLayer(promptRoot.gameObject);
            }

            PlacePrompt(target);
            if (promptRoot != null)
            {
                promptRoot.gameObject.SetActive(true);
            }
        }

        private void EnsurePrompt()
        {
            if (promptRoot != null &&
                keyboardPrompt != null &&
                slashPrompt != null &&
                joystickPrompt != null)
            {
                return;
            }

            GameObject promptObject =
                new GameObject($"Player {PlayerId} Pickup Prompt");
            promptRoot = promptObject.transform;
            promptRoot.SetParent(transform, false);
            keyboardPrompt = CreatePromptIcon("Keyboard Pickup");
            slashPrompt = CreatePromptIcon("Pickup Slash");
            joystickPrompt = CreatePromptIcon("Joystick Pickup");
            ApplyPromptLayer(promptObject);
            ApplyPromptVisuals();
        }

        private SpriteRenderer CreatePromptIcon(string iconName)
        {
            GameObject iconObject = new GameObject(iconName);
            iconObject.transform.SetParent(promptRoot, false);
            SpriteRenderer renderer =
                iconObject.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = 20;
            return renderer;
        }

        private void ApplyPromptVisuals()
        {
            ApplyPromptSprite(
                keyboardPrompt,
                keyboardPromptSprite,
                promptIconSize,
                new Vector3(-promptIconSpacing, 0f, 0f));
            ApplyPromptSprite(
                slashPrompt,
                slashPromptSprite,
                promptSlashSize,
                Vector3.zero);
            ApplyPromptSprite(
                joystickPrompt,
                joystickPromptSprite,
                promptIconSize,
                new Vector3(promptIconSpacing, 0f, 0f));
        }

        private void ApplyPromptSprite(
            SpriteRenderer renderer,
            Sprite sprite,
            float iconSize,
            Vector3 localPosition)
        {
            if (renderer == null)
            {
                return;
            }

            renderer.sprite = sprite;
            renderer.enabled = sprite != null;
            renderer.transform.localPosition = localPosition;
            if (sprite == null)
            {
                return;
            }

            Vector2 size = sprite.bounds.size;
            float largest = Mathf.Max(size.x, size.y);
            float scale = largest <= 0.0001f
                ? iconSize
                : iconSize / largest;
            renderer.transform.localScale = Vector3.one * scale;
        }

        private void PlacePrompt(Transform pickup)
        {
            if (promptRoot == null || pickup == null)
            {
                return;
            }

            promptRoot.SetParent(transform, true);
            promptRoot.position = GetPromptWorldPosition(pickup);
            promptRoot.rotation = playerCamera.transform.rotation;
            promptRoot.localScale = Vector3.one;
        }

        private Vector3 GetPromptWorldPosition(Transform pickup)
        {
            Bounds bounds = new Bounds(pickup.position, Vector3.one);
            Renderer[] renderers =
                pickup.GetComponentsInChildren<Renderer>();
            bool hasBounds = false;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null ||
                    renderers[i] is ParticleSystemRenderer)
                {
                    continue;
                }

                if (!hasBounds)
                {
                    bounds = renderers[i].bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(renderers[i].bounds);
                }
            }

            Vector3 position = hasBounds
                ? bounds.center
                : pickup.transform.position;
            position.y = (hasBounds ? bounds.max.y : pickup.position.y) +
                pickupPromptHeight;
            return position;
        }

        private void HidePrompt()
        {
            if (promptRoot != null)
            {
                promptRoot.gameObject.SetActive(false);
            }
        }

        private void ApplyPromptLayer(GameObject promptObject)
        {
            int layer = LayerMask.NameToLayer(
                PlayerId == 2 ? "Player 2 Prompt" : "Player 1 Prompt");
            if (layer < 0 || promptObject == null)
            {
                return;
            }

            SetLayerRecursively(promptObject.transform, layer);
        }

        private static void SetLayerRecursively(Transform root, int layer)
        {
            root.gameObject.layer = layer;
            for (int i = 0; i < root.childCount; i++)
            {
                SetLayerRecursively(root.GetChild(i), layer);
            }
        }

        private int PlayerId =>
            playerController == null ? 1 : playerController.PlayerId;
    }
}
