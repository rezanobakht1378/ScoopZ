using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class FullIceCreamPickup : MonoBehaviour
    {
        [SerializeField] private IceCreamRecipe recipe;

        public IceCreamRecipe Recipe => recipe;

        public void Configure(IceCreamRecipe iceCreamRecipe)
        {
            recipe = iceCreamRecipe;
        }

        public bool TryCollect(WeaponController weapon)
        {
            if (recipe == null || weapon == null)
            {
                return false;
            }

            if (!weapon.TryGiveReadyRecipe(recipe))
            {
                return false;
            }

            Destroy(gameObject);
            return true;
        }
    }
}
