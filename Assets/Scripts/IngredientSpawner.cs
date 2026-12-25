using System;
using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class IngredientSpawner : MonoBehaviour
    {
        [Serializable]
        public struct SpawnEntry
        {
            public IngredientDefinition Definition;
            public IngredientPickup Prefab;
            public Vector3 Position;
        }

        [SerializeField] private SpawnEntry[] entries;

        private readonly System.Collections.Generic.List<IngredientPickup>
            spawnedIngredients =
            new System.Collections.Generic.List<IngredientPickup>();

        public void Configure(SpawnEntry[] spawnEntries)
        {
            entries = spawnEntries;
        }

        public void ResetSpawner()
        {
            for (int i = spawnedIngredients.Count - 1; i >= 0; i--)
            {
                if (spawnedIngredients[i] != null)
                {
                    Destroy(spawnedIngredients[i].gameObject);
                }
            }

            spawnedIngredients.Clear();
            SpawnAll();
        }

        private void Start()
        {
            SpawnAll();
        }

        private void SpawnAll()
        {
            if (entries == null)
            {
                return;
            }

            foreach (SpawnEntry entry in entries)
            {
                if (entry.Prefab == null ||
                    entry.Definition == null)
                {
                    continue;
                }

                IngredientPickup ingredient =
                    Instantiate(
                        entry.Prefab,
                        entry.Position,
                        Quaternion.identity);
                ingredient.name = entry.Definition.DisplayName;
                spawnedIngredients.Add(ingredient);
            }
        }
    }
}
