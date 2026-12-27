#if UNITY_EDITOR
using System.Collections.Generic;
using ScoopZ;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ScoopZ.Editor
{
    [InitializeOnLoad]
    public static class OrderSystemSetup
    {
        private const string DataFolder =
            "Assets/ART/Data";

        static OrderSystemSetup()
        {
            EditorApplication.delayCall += Setup;
        }

        [MenuItem("ScoopZ/Setup Order System")]
        public static void Setup()
        {
            if (GameObject.Find("GameController") != null)
            {
                return;
            }

            RecipeBook recipeBook =
                AssetDatabase.LoadAssetAtPath<RecipeBook>(
                    $"{DataFolder}/RecipeBook.asset");
            if (recipeBook != null &&
                GameObject.Find("Order Generator") != null)
            {
                return;
            }

            Dictionary<string, IngredientDefinition> ingredients =
                CreateIngredients();
            recipeBook = CreateRecipeBook(ingredients);

            GameObject generatorObject =
                new GameObject("Order Generator");
            OrderGenerator generator =
                generatorObject.AddComponent<OrderGenerator>();
            generator.Configure(recipeBook);

            CustomerSpawner spawner =
                GameObject.Find("Customer Spawner")
                    ?.GetComponent<CustomerSpawner>();
            if (spawner != null)
            {
                spawner.ConfigureOrderGenerator(generator);
            }

            EditorSceneManager.MarkSceneDirty(
                EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
        }

        private static Dictionary<string, IngredientDefinition>
            CreateIngredients()
        {
            Dictionary<string, IngredientDefinition> ingredients =
                new Dictionary<string, IngredientDefinition>();
            EnsureFolder("Assets/ART", "Data");

            AddIngredient(
                ingredients,
                "Banana",
                "Banana Ice Cream",
                IngredientCategory.Base,
                new Color(1f, 0.86f, 0.22f));
            AddIngredient(
                ingredients,
                "Chocolate",
                "Chocolate Ice Cream",
                IngredientCategory.Base,
                new Color(0.32f, 0.12f, 0.05f));
            AddIngredient(
                ingredients,
                "Strawberry",
                "Strawberry Ice Cream",
                IngredientCategory.Base,
                new Color(1f, 0.35f, 0.45f));
            AddIngredient(
                ingredients,
                "ChocolateBar",
                "ChocolateBar",
                IngredientCategory.Topping,
                new Color(0.18f, 0.06f, 0.02f));
            AddIngredient(
                ingredients,
                "Cherry",
                "Cherry",
                IngredientCategory.Topping,
                new Color(0.72f, 0.52f, 0.3f));
            AddIngredient(
                ingredients,
                "Sprinkels",
                "Sprinkels",
                IngredientCategory.Topping,
                new Color(1f, 0.2f, 0.7f));

            return ingredients;
        }

        private static void AddIngredient(
            Dictionary<string, IngredientDefinition> ingredients,
            string id,
            string displayName,
            IngredientCategory category,
            Color color)
        {
            string path = $"{DataFolder}/{id}.asset";
            IngredientDefinition ingredient =
                AssetDatabase.LoadAssetAtPath<IngredientDefinition>(path);
            if (ingredient == null)
            {
                ingredient =
                    ScriptableObject.CreateInstance<IngredientDefinition>();
                ingredient.name = displayName;
                AssetDatabase.CreateAsset(ingredient, path);
            }

            ingredient.Configure(id, displayName, category, color);
            EditorUtility.SetDirty(ingredient);
            ingredients[id] = ingredient;
        }

        private static RecipeBook CreateRecipeBook(
            Dictionary<string, IngredientDefinition> ingredients)
        {
            string path = $"{DataFolder}/RecipeBook.asset";
            RecipeBook recipeBook =
                AssetDatabase.LoadAssetAtPath<RecipeBook>(path);
            if (recipeBook == null)
            {
                recipeBook =
                    ScriptableObject.CreateInstance<RecipeBook>();
                recipeBook.name = "RecipeBook";
                AssetDatabase.CreateAsset(recipeBook, path);
            }

            List<IceCreamRecipe> recipes =
                new List<IceCreamRecipe>();
            string[] bases = { "Banana", "Chocolate", "Strawberry" };
            string[] toppings =
            {
                "ChocolateBar",
                "Cherry",
                "Sprinkels"
            };

            foreach (string baseId in bases)
            {
                foreach (string toppingId in toppings)
                {
                    string recipeId =
                        BuildRecipeName(baseId, toppingId);
                    string recipePath =
                        $"{DataFolder}/{recipeId}.asset";
                    IceCreamRecipe recipe =
                        AssetDatabase.LoadAssetAtPath<IceCreamRecipe>(
                            recipePath);
                    if (recipe == null)
                    {
                        recipe =
                            ScriptableObject.CreateInstance<IceCreamRecipe>();
                        recipe.name = recipeId;
                        AssetDatabase.CreateAsset(recipe, recipePath);
                    }

                    recipe.Configure(
                        recipeId,
                        recipeId,
                        ingredients[baseId],
                        ingredients[toppingId]);
                    EditorUtility.SetDirty(recipe);
                    recipes.Add(recipe);
                }
            }

            recipeBook.Configure(recipes);
            EditorUtility.SetDirty(recipeBook);
            return recipeBook;
        }

        private static string BuildRecipeName(
            string baseId,
            string toppingId)
        {
            string toppingName = toppingId == "Cherry"
                ? (baseId == "Chocolate" ? "Cherry" : "Chery")
                : toppingId;
            return $"{baseId}-{toppingName}";
        }

        private static void EnsureFolder(string parent, string child)
        {
            string path = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }
    }
}
#endif
