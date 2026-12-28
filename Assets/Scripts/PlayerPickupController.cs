using TMPro;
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
        [SerializeField] private TMP_FontAsset pickupPromptFont;
        [SerializeField] private float pickupPromptHeight = 0.45f;
        [SerializeField] private float pickupPromptFontSize = 3.2f;
        [SerializeField] private Color pickupPromptColor =
            new Color(1f, 0.97f, 0.82f, 1f);

        private Transform promptRoot;
        private TextMeshPro promptText;

        public bool CanCollect { get; private set; }
        public IngredientPickup CurrentCollectable { get; private set; }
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

        public void ApplyPromptSettings(
            TMP_FontAsset font,
            float height,
            float fontSize,
            Color color)
        {
            pickupPromptFont = font;
            pickupPromptHeight = Mathf.Max(0.05f, height);
            pickupPromptFontSize = Mathf.Max(0.5f, fontSize);
            pickupPromptColor = color;
            ApplyPromptStyle();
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

            inputHandler.ReadInput();
            CurrentCollectable = FindCollectable();
            CanCollect = CurrentCollectable != null;
            RefreshWorldPrompt();
            if (!inputHandler.PickupPressed)
            {
                return;
            }

            if (CurrentCollectable == null)
            {
                return;
            }

            CurrentCollectable.TryCollect(inventory);
        }

        private void LateUpdate()
        {
            if (promptRoot == null ||
                !promptRoot.gameObject.activeSelf ||
                CurrentCollectable == null)
            {
                return;
            }

            PlacePrompt(CurrentCollectable);
        }

        private void OnDisable()
        {
            HidePrompt();
        }

        private IngredientPickup FindCollectable()
        {
            Collider[] colliders =
                Physics.OverlapSphere(
                    playerCamera.transform.position,
                    pickupDistance);
            IngredientPickup nearestPickup = null;
            float nearestDistance = float.MaxValue;

            foreach (Collider collider in colliders)
            {
                IngredientPickup pickup =
                    collider.GetComponentInParent<IngredientPickup>();
                if (pickup == null)
                {
                    continue;
                }

                IngredientIdentity identity =
                    pickup.GetComponent<IngredientIdentity>();
                if (identity == null ||
                    !inventory.CanAdd(identity.Definition))
                {
                    continue;
                }

                float distance =
                    (pickup.transform.position -
                     playerCamera.transform.position).sqrMagnitude;
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearestPickup = pickup;
                }
            }

            return nearestPickup;
        }

        private void RefreshWorldPrompt()
        {
            if (CurrentCollectable == null)
            {
                HidePrompt();
                return;
            }

            EnsurePrompt();
            ApplyPromptStyle();
            if (promptRoot != null)
            {
                ApplyPromptLayer(promptRoot.gameObject);
            }

            if (promptText != null)
            {
                promptText.text = BuildPromptText(CurrentCollectable);
            }

            PlacePrompt(CurrentCollectable);
            if (promptRoot != null)
            {
                promptRoot.gameObject.SetActive(true);
            }
        }

        private void EnsurePrompt()
        {
            if (promptRoot != null && promptText != null)
            {
                return;
            }

            GameObject promptObject =
                new GameObject($"Player {PlayerId} Pickup Prompt");
            promptText = promptObject.AddComponent<TextMeshPro>();
            promptRoot = promptText.transform;
            promptRoot.SetParent(transform, false);
            ApplyPromptLayer(promptObject);
            promptText.alignment = TextAlignmentOptions.Center;
            promptText.textWrappingMode = TextWrappingModes.Normal;
            promptText.overflowMode = TextOverflowModes.Overflow;
            promptText.rectTransform.sizeDelta = new Vector2(6f, 2.2f);
            promptText.outlineWidth = 0.2f;
            promptText.outlineColor = Color.black;
            ApplyPromptStyle();
        }

        private void ApplyPromptStyle()
        {
            if (promptText == null)
            {
                return;
            }

            promptText.fontSize = pickupPromptFontSize;
            promptText.color = pickupPromptColor;
            if (pickupPromptFont != null)
            {
                promptText.font = pickupPromptFont;
            }
            else if (TMP_Settings.defaultFontAsset != null)
            {
                promptText.font = TMP_Settings.defaultFontAsset;
            }
        }

        private void PlacePrompt(IngredientPickup pickup)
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

        private Vector3 GetPromptWorldPosition(IngredientPickup pickup)
        {
            Bounds bounds = new Bounds(pickup.transform.position, Vector3.one);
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
            position.y = (hasBounds ? bounds.max.y : pickup.transform.position.y) +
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

        private string BuildPromptText(IngredientPickup pickup)
        {
            return $"{GetIngredientName(pickup)}\nPress {PickupKeyName} to collect";
        }

        private static string GetIngredientName(IngredientPickup pickup)
        {
            if (pickup == null)
            {
                return "Ingredient";
            }

            IngredientDefinition definition = pickup.Definition;
            if (definition != null &&
                !string.IsNullOrWhiteSpace(definition.DisplayName))
            {
                return definition.DisplayName;
            }

            return pickup.name;
        }
    }
}
