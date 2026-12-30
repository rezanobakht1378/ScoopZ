using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class FullIceCreamPickup : MonoBehaviour
    {
        [SerializeField] private IceCreamRecipe recipe;
        private float spoilRemaining;

        public IceCreamRecipe Recipe => recipe;

        public void Configure(IceCreamRecipe iceCreamRecipe)
        {
            recipe = iceCreamRecipe;
        }

        private void OnEnable()
        {
            spoilRemaining = GameController.Instance == null
                ? 20f
                : GameController.Instance.FullIceCreamSpoilSeconds;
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
            if (spoilRemaining <= 0f)
            {
                Destroy(gameObject);
            }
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
