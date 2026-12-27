using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class OrderGenerator : MonoBehaviour
    {
        [SerializeField] private RecipeBook recipeBook;

        public void Configure(RecipeBook book)
        {
            recipeBook = book;
        }

        public bool TryGenerate(out CustomerOrder order)
        {
            order = default;

            if (GameController.Instance != null)
            {
                return GameController.Instance.TryCreateOrder(out order);
            }

            if (recipeBook == null ||
                recipeBook.Recipes.Count == 0)
            {
                Debug.LogError(
                    "OrderGenerator requires a non-empty RecipeBook.",
                    this);
                return false;
            }

            IceCreamRecipe recipe =
                recipeBook.Recipes[
                    Random.Range(0, recipeBook.Recipes.Count)];

            if (recipe == null)
            {
                Debug.LogError(
                    "RecipeBook contains a null recipe.",
                    this);
                return false;
            }

            order = new CustomerOrder
            {
                Recipe = recipe
            };
            return order.IsValid;
        }
    }
}
