using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(IngredientIdentity))]
    public sealed class IngredientPickup : MonoBehaviour
    {
        private System.Action<IngredientPickup> releaseAction;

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
    }
}
