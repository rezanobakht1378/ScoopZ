using System;

namespace ScoopZ
{
    [Serializable]
    public struct CustomerOrder
    {
        public IceCreamRecipe Recipe;

        public bool IsValid =>
            Recipe != null &&
            Recipe.BaseIngredient != null &&
            Recipe.Topping != null;

        public string DisplayName =>
            IsValid ? Recipe.DisplayName : "No Order";
    }
}
