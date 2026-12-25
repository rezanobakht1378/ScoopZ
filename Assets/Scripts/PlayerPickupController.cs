using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class PlayerPickupController : MonoBehaviour
    {
        [SerializeField] private PlayerInputHandler inputHandler;
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private Camera playerCamera;
        [SerializeField] private float pickupDistance = 3f;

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
            if (!inputHandler.PickupPressed)
            {
                return;
            }

            if (!Physics.Raycast(
                    playerCamera.transform.position,
                    playerCamera.transform.forward,
                    out RaycastHit hit,
                    pickupDistance))
            {
                return;
            }

            IngredientPickup pickup =
                hit.collider.GetComponentInParent<IngredientPickup>();
            if (pickup != null)
            {
                pickup.TryCollect(inventory);
            }
        }
    }
}
