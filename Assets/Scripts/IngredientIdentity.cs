using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class IngredientIdentity : MonoBehaviour
    {
        [SerializeField] private IngredientDefinition definition;

        public IngredientDefinition Definition => definition;

        public void Configure(IngredientDefinition ingredient)
        {
            definition = ingredient;
        }
    }
}
