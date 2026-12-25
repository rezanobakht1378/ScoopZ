using System.Collections.Generic;
using UnityEngine;

namespace ScoopZ
{
    [CreateAssetMenu(
        fileName = "RecipeBook",
        menuName = "ScoopZ/Recipe Book")]
    public sealed class RecipeBook : ScriptableObject
    {
        [SerializeField] private List<IceCreamRecipe> recipes =
            new List<IceCreamRecipe>();

        public IReadOnlyList<IceCreamRecipe> Recipes => recipes;

        public void Configure(IEnumerable<IceCreamRecipe> recipeList)
        {
            recipes.Clear();
            recipes.AddRange(recipeList);
        }

        public bool TryGetRecipe(
            IngredientDefinition baseIngredient,
            IngredientDefinition topping,
            out IceCreamRecipe recipe)
        {
            recipe = null;

            foreach (IceCreamRecipe candidate in recipes)
            {
                if (candidate != null &&
                    candidate.Matches(baseIngredient, topping))
                {
                    recipe = candidate;
                    return true;
                }
            }

            return false;
        }
    }
}
