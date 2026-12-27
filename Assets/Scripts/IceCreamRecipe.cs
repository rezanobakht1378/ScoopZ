using UnityEngine;

namespace ScoopZ
{
    [CreateAssetMenu(
        fileName = "IceCreamRecipe",
        menuName = "ScoopZ/Ice Cream Recipe")]
    public sealed class IceCreamRecipe : ScriptableObject
    {
        [SerializeField] private string recipeId;
        [SerializeField] private string displayName;
        [SerializeField] private IngredientDefinition baseIngredient;
        [SerializeField] private IngredientDefinition topping;
        [SerializeField] private Sprite icon;

        public string RecipeId => recipeId;
        public string DisplayName => displayName;
        public IngredientDefinition BaseIngredient => baseIngredient;
        public IngredientDefinition Topping => topping;
        public Sprite Icon => icon;

        public void Configure(
            string id,
            string name,
            IngredientDefinition baseDefinition,
            IngredientDefinition toppingDefinition)
        {
            recipeId = id;
            displayName = name;
            baseIngredient = baseDefinition;
            topping = toppingDefinition;
        }

        public bool Matches(
            IngredientDefinition requestedBase,
            IngredientDefinition requestedTopping)
        {
            return baseIngredient == requestedBase &&
                   topping == requestedTopping;
        }
    }
}
