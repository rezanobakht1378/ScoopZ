using System;
using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class PlayerInventory : MonoBehaviour
    {
        [SerializeField] private IngredientDefinition baseIngredient;
        [SerializeField] private IngredientDefinition topping;

        public IngredientDefinition BaseIngredient => baseIngredient;
        public IngredientDefinition Topping => topping;
        public bool IsEmpty => baseIngredient == null && topping == null;
        public bool HasBoth =>
            baseIngredient != null && topping != null;

        public event Action InventoryChanged;

        public bool CanAdd(IngredientDefinition ingredient)
        {
            if (ingredient == null)
            {
                return false;
            }

            return ingredient.Category == IngredientCategory.Base
                ? baseIngredient == null
                : topping == null;
        }

        public bool TryAdd(IngredientDefinition ingredient)
        {
            if (!CanAdd(ingredient))
            {
                return false;
            }

            if (ingredient.Category == IngredientCategory.Base)
            {
                if (baseIngredient != null)
                {
                    return false;
                }

                baseIngredient = ingredient;
            }
            else
            {
                if (topping != null)
                {
                    return false;
                }

                topping = ingredient;
            }

            InventoryChanged?.Invoke();
            return true;
        }

        public void Clear()
        {
            if (IsEmpty)
            {
                return;
            }

            baseIngredient = null;
            topping = null;
            InventoryChanged?.Invoke();
        }

        public IngredientDefinition TakeBase()
        {
            IngredientDefinition taken = baseIngredient;
            if (taken == null)
            {
                return null;
            }

            baseIngredient = null;
            InventoryChanged?.Invoke();
            return taken;
        }

        public IngredientDefinition TakeTopping()
        {
            IngredientDefinition taken = topping;
            if (taken == null)
            {
                return null;
            }

            topping = null;
            InventoryChanged?.Invoke();
            return taken;
        }

        public void SetBase(IngredientDefinition ingredient)
        {
            if (ingredient == null ||
                ingredient.Category != IngredientCategory.Base)
            {
                return;
            }

            baseIngredient = ingredient;
            InventoryChanged?.Invoke();
        }

        public void SetTopping(IngredientDefinition ingredient)
        {
            if (ingredient == null ||
                ingredient.Category != IngredientCategory.Topping)
            {
                return;
            }

            topping = ingredient;
            InventoryChanged?.Invoke();
        }

        public void ReplaceWith(IngredientDefinition ingredient)
        {
            if (ingredient == null)
            {
                return;
            }

            baseIngredient = null;
            topping = null;
            if (ingredient.Category == IngredientCategory.Base)
            {
                baseIngredient = ingredient;
            }
            else
            {
                topping = ingredient;
            }

            InventoryChanged?.Invoke();
        }
    }
}
