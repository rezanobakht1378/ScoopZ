using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(IngredientIdentity))]
    public sealed class IngredientPickup : MonoBehaviour
    {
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

            Destroy(gameObject);
            return true;
        }
    }
}
