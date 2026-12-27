using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class PlayerPickupController : MonoBehaviour
    {
        [SerializeField] private PlayerInputHandler inputHandler;
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private Camera playerCamera;
        [SerializeField] private float pickupDistance = 5f;

        public bool CanCollect { get; private set; }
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
            CanCollect = FindCollectable() != null;
            if (!inputHandler.PickupPressed)
            {
                return;
            }

            IngredientPickup pickup = FindCollectable();
            if (pickup == null)
            {
                return;
            }

            pickup.TryCollect(inventory);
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
    }
}
