using UnityEngine;

namespace ScoopZ
{
    public enum IngredientCategory
    {
        Base,
        Topping
    }

    [CreateAssetMenu(
        fileName = "Ingredient",
        menuName = "ScoopZ/Ingredient Definition")]
    public sealed class IngredientDefinition : ScriptableObject
    {
        [SerializeField] private string ingredientId;
        [SerializeField] private string displayName;
        [SerializeField] private IngredientCategory category;
        [SerializeField] private Color color = Color.white;
        [SerializeField] private Texture2D icon;

        public string IngredientId => ingredientId;
        public string DisplayName => displayName;
        public IngredientCategory Category => category;
        public Color Color => color;
        public Texture2D Icon => icon;

        public void Configure(
            string id,
            string name,
            IngredientCategory ingredientCategory,
            Color ingredientColor)
        {
            ingredientId = id;
            displayName = name;
            category = ingredientCategory;
            color = ingredientColor;
        }
    }
}
