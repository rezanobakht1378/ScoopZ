using System;
using System.Collections.Generic;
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
        [SerializeField] private CustomerSpawner customerSpawner;

        private readonly System.Collections.Generic.List<IngredientPickup>
            spawnedIngredients =
            new System.Collections.Generic.List<IngredientPickup>();
        private readonly System.Collections.Generic.HashSet<IngredientDefinition>
            requiredDefinitions =
            new System.Collections.Generic.HashSet<IngredientDefinition>();
        private readonly HashSet<IngredientDefinition>
            previousRequiredDefinitions =
            new HashSet<IngredientDefinition>();
        private readonly HashSet<IngredientDefinition>
            consumedDefinitions =
            new HashSet<IngredientDefinition>();
        private readonly Dictionary<IngredientDefinition,
            Queue<IngredientPickup>> ingredientPool =
            new Dictionary<IngredientDefinition, Queue<IngredientPickup>>();

        public IReadOnlyList<IngredientPickup> ActiveIngredients =>
            spawnedIngredients;

        public void Configure(SpawnEntry[] spawnEntries)
        {
            entries = spawnEntries;
        }

        public void Configure(
            SpawnEntry[] spawnEntries,
            CustomerSpawner spawner)
        {
            entries = spawnEntries;
            customerSpawner = spawner;
        }

        public void ResetSpawner()
        {
            consumedDefinitions.Clear();
            previousRequiredDefinitions.Clear();
            for (int i = spawnedIngredients.Count - 1; i >= 0; i--)
            {
                if (spawnedIngredients[i] != null)
                {
                    ReleaseIngredient(
                        spawnedIngredients[i],
                        false);
                }
            }

            ReconcileRequirements();
        }

        private void Start()
        {
            ReconcileRequirements();
        }

        private void Update()
        {
            ReconcileRequirements();
        }

        private void ReconcileRequirements()
        {
            requiredDefinitions.Clear();
            if (customerSpawner != null)
            {
                foreach (CustomerController customer in
                    customerSpawner.ActiveCustomers)
                {
                    if (customer == null ||
                        !customer.CurrentOrder.IsValid)
                    {
                        continue;
                    }

                    requiredDefinitions.Add(
                        customer.CurrentOrder.Recipe.BaseIngredient);
                    requiredDefinitions.Add(
                        customer.CurrentOrder.Recipe.Topping);
                }
            }

            foreach (IngredientDefinition definition in
                requiredDefinitions)
            {
                if (!previousRequiredDefinitions.Contains(definition))
                {
                    consumedDefinitions.Remove(definition);
                }
            }

            foreach (IngredientDefinition definition in
                previousRequiredDefinitions)
            {
                if (!requiredDefinitions.Contains(definition))
                {
                    consumedDefinitions.Remove(definition);
                }
            }

            previousRequiredDefinitions.Clear();
            previousRequiredDefinitions.UnionWith(requiredDefinitions);

            spawnedIngredients.RemoveAll(ingredient => ingredient == null);
            for (int i = spawnedIngredients.Count - 1; i >= 0; i--)
            {
                IngredientPickup ingredient =
                    spawnedIngredients[i];
                IngredientIdentity identity =
                    ingredient.GetComponent<IngredientIdentity>();
                if (identity == null ||
                    !requiredDefinitions.Contains(identity.Definition))
                {
                    ReleaseIngredient(
                        ingredient,
                        false);
                }
            }

            if (entries == null)
            {
                return;
            }

            foreach (SpawnEntry entry in entries)
            {
                if (entry.Prefab == null ||
                    entry.Definition == null ||
                    !requiredDefinitions.Contains(entry.Definition) ||
                    consumedDefinitions.Contains(entry.Definition))
                {
                    continue;
                }

                bool alreadySpawned = false;
                foreach (IngredientPickup activeIngredient in
                    spawnedIngredients)
                {
                    IngredientIdentity identity =
                        activeIngredient.GetComponent<IngredientIdentity>();
                    if (identity != null &&
                        identity.Definition == entry.Definition)
                    {
                        alreadySpawned = true;
                        break;
                    }
                }

                if (alreadySpawned)
                {
                    continue;
                }

                IngredientPickup ingredient =
                    GetPooledIngredient(entry);
                ingredient.transform.SetPositionAndRotation(
                    entry.Position,
                    Quaternion.identity);
                ingredient.gameObject.SetActive(true);
                ingredient.name = entry.Definition.DisplayName;
                ingredient.ConfigurePool(ReleaseCollectedIngredient);
                spawnedIngredients.Add(ingredient);
            }
        }

        private IngredientPickup GetPooledIngredient(SpawnEntry entry)
        {
            if (ingredientPool.TryGetValue(
                    entry.Definition,
                    out Queue<IngredientPickup> pool) &&
                pool.Count > 0)
            {
                return pool.Dequeue();
            }

            return Instantiate(entry.Prefab);
        }

        private void ReleaseCollectedIngredient(
            IngredientPickup ingredient)
        {
            ReleaseIngredient(ingredient, true);
        }

        private void ReleaseIngredient(
            IngredientPickup ingredient,
            bool markConsumed)
        {
            if (ingredient == null)
            {
                return;
            }

            spawnedIngredients.Remove(ingredient);
            ingredient.gameObject.SetActive(false);

            IngredientIdentity identity =
                ingredient.GetComponent<IngredientIdentity>();
            if (markConsumed &&
                identity != null &&
                identity.Definition != null)
            {
                consumedDefinitions.Add(identity.Definition);
            }

            if (identity == null ||
                identity.Definition == null)
            {
                Destroy(ingredient.gameObject);
                return;
            }

            if (!ingredientPool.TryGetValue(
                    identity.Definition,
                    out Queue<IngredientPickup> pool))
            {
                pool = new Queue<IngredientPickup>();
                ingredientPool.Add(identity.Definition, pool);
            }

            pool.Enqueue(ingredient);
        }
    }
}
