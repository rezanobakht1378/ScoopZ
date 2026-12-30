using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(IngredientIdentity))]
    public sealed class IngredientPickup : MonoBehaviour
    {
        private System.Action<IngredientPickup> releaseAction;
        private float spoilRemaining;

        public IngredientDefinition Definition
        {
            get
            {
                IngredientIdentity identity =
                    GetComponent<IngredientIdentity>();
                return identity == null ? null : identity.Definition;
            }
        }

        public void ConfigurePool(
            System.Action<IngredientPickup> release)
        {
            releaseAction = release;
        }

        private void OnEnable()
        {
            spoilRemaining = GameController.Instance == null
                ? 20f
                : GameController.Instance.IngredientSpoilSeconds;
        }

        private void Update()
        {
            if (GameController.Instance == null ||
                !GameController.Instance.IsMatchActive)
            {
                return;
            }

            spoilRemaining -= Time.deltaTime *
                GameController.Instance.SpoilSpeedMultiplier;
            if (spoilRemaining > 0f)
            {
                return;
            }

            Spoil();
        }

        public bool TryCollect(PlayerInventory inventory)
        {
            IngredientIdentity identity =
                GetComponent<IngredientIdentity>();
            if (identity == null ||
                identity.Definition == null ||
                inventory == null)
            {
                return false;
            }

            if (!inventory.TryAdd(identity.Definition))
            {
                return false;
            }

            if (releaseAction != null)
            {
                releaseAction(this);
            }
            else
            {
                Destroy(gameObject);
            }

            return true;
        }

        private void Spoil()
        {
            if (releaseAction != null)
            {
                releaseAction(this);
                return;
            }

            Destroy(gameObject);
        }
    }
}
