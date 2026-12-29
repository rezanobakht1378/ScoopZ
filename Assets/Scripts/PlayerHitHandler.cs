using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class PlayerHitHandler : MonoBehaviour
    {
        [SerializeField] private IngredientSpawner ingredientSpawner;
        [SerializeField] private ArenaGround arenaGround;
        [SerializeField] private AudioController audioController;
        [SerializeField] private float dropDistance = 3f;
        [SerializeField] private float iceCreamStunDuration = 5f;
        [SerializeField] private float dropHeight = 0.6f;

        public void Configure(
            IngredientSpawner spawner,
            ArenaGround ground,
            AudioController audio,
            float distance,
            float stunDuration,
            float height)
        {
            ingredientSpawner = spawner;
            arenaGround = ground;
            audioController = audio;
            dropDistance = Mathf.Max(0.5f, distance);
            iceCreamStunDuration = Mathf.Max(0.1f, stunDuration);
            dropHeight = height;
        }

        public void ResolveHit(
            PlayerController shooter,
            PlayerController victim,
            IceCreamRecipe recipe,
            IngredientDefinition rawIngredient)
        {
            if (shooter == null || victim == null)
            {
                return;
            }

            Vector3 dropPosition = GetDropPosition(shooter, victim);
            WeaponController victimWeapon =
                victim.GetComponent<WeaponController>();
            PlayerInventory victimInventory =
                victim.GetComponent<PlayerInventory>();

            if (recipe != null)
            {
                DropVictimHoldings(
                    victimWeapon,
                    victimInventory,
                    dropPosition);
                victim.ApplyIceCreamHit(recipe, iceCreamStunDuration);
                PlayHitAudio(audioController == null
                    ? null
                    : (System.Action)audioController.PlayHitByIceCream);
                return;
            }

            if (rawIngredient == null)
            {
                return;
            }

            DropReadyIceCream(victimWeapon, dropPosition);
            if (rawIngredient.Category == IngredientCategory.Topping)
            {
                DropIngredient(
                    victimInventory == null
                        ? null
                        : victimInventory.TakeTopping(),
                    dropPosition);
                if (victimInventory != null)
                {
                    victimInventory.SetTopping(rawIngredient);
                }

                PlayHitAudio(audioController == null
                    ? null
                    : (System.Action)audioController.PlayToppingHit);
                return;
            }

            DropIngredient(
                victimInventory == null
                    ? null
                    : victimInventory.TakeBase(),
                dropPosition);
            if (victimInventory != null)
            {
                victimInventory.SetBase(rawIngredient);
            }

            PlayHitAudio(audioController == null
                ? null
                : (System.Action)audioController.PlaySwatchHit);
        }

        private void DropVictimHoldings(
            WeaponController weapon,
            PlayerInventory inventory,
            Vector3 dropPosition)
        {
            DropReadyIceCream(weapon, dropPosition);
            if (inventory == null)
            {
                return;
            }

            DropIngredient(inventory.TakeBase(), dropPosition);
            DropIngredient(inventory.TakeTopping(), dropPosition);
        }

        private void DropReadyIceCream(
            WeaponController weapon,
            Vector3 dropPosition)
        {
            if (weapon == null)
            {
                return;
            }

            IceCreamRecipe recipe = weapon.TakeReadyRecipe();
            if (recipe == null)
            {
                return;
            }

            GameObject prefab =
                GameController.Instance == null
                    ? null
                    : GameController.Instance.GetRecipeDisplayPrefab(recipe);
            Vector3 position = SnapDrop(dropPosition);
            if (prefab != null)
            {
                GameObject dropped = Instantiate(
                    prefab,
                    position,
                    Quaternion.identity);
                dropped.name = recipe.DisplayName;
                FullIceCreamPickup pickup =
                    dropped.GetComponent<FullIceCreamPickup>();
                if (pickup == null)
                {
                    pickup = dropped.AddComponent<FullIceCreamPickup>();
                }

                pickup.Configure(recipe);
                return;
            }

            DropIngredient(recipe.BaseIngredient, position);
            DropIngredient(recipe.Topping, OffsetDrop(position, 0.45f));
        }

        private void DropIngredient(
            IngredientDefinition definition,
            Vector3 dropPosition)
        {
            if (definition == null || ingredientSpawner == null)
            {
                return;
            }

            ingredientSpawner.DropIngredient(
                definition,
                SnapDrop(dropPosition));
        }

        private Vector3 GetDropPosition(
            PlayerController shooter,
            PlayerController victim)
        {
            Vector3 direction =
                victim.transform.position - shooter.transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude <= 0.0001f)
            {
                direction = victim.transform.forward;
                direction.y = 0f;
            }

            if (direction.sqrMagnitude <= 0.0001f)
            {
                direction = Vector3.forward;
            }

            return victim.transform.position +
                direction.normalized * dropDistance;
        }

        private Vector3 SnapDrop(Vector3 position)
        {
            if (arenaGround != null)
            {
                return arenaGround.SnapToGround(position, dropHeight);
            }

            position.y = dropHeight;
            return position;
        }

        private static Vector3 OffsetDrop(Vector3 position, float offset)
        {
            position.x += offset;
            return position;
        }

        private static void PlayHitAudio(System.Action play)
        {
            play?.Invoke();
        }
    }
}
