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
        [SerializeField] private ArenaGround arenaGround;
        [SerializeField] private Transform spawnParent;
        [SerializeField] private Vector2 arenaMinimum = new Vector2(-18f, -18f);
        [SerializeField] private Vector2 arenaMaximum = new Vector2(18f, 18f);
        [SerializeField] private int copiesPerCustomer = 2;
        [SerializeField] private float spawnSpacing = 2.2f;
        [SerializeField] private float ingredientScale = 1f;
        [SerializeField] private float spawnHeight = 0.6f;

        private readonly List<IngredientPickup> spawnedIngredients =
            new List<IngredientPickup>();
        private readonly Dictionary<IngredientDefinition, int> requiredCounts =
            new Dictionary<IngredientDefinition, int>();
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

        public void ApplyRules(
            ArenaGround ground,
            Vector2 minimumBounds,
            Vector2 maximumBounds,
            int copies,
            float spacing)
        {
            arenaGround = ground;
            arenaMinimum = minimumBounds;
            arenaMaximum = maximumBounds;
            copiesPerCustomer = Mathf.Max(1, copies);
            spawnSpacing = Mathf.Max(0.5f, spacing);
        }

        public void ApplyPresentation(float scale, float height)
        {
            ingredientScale = Mathf.Max(0.05f, scale);
            spawnHeight = height;
        }

        public void ResetSpawner()
        {
            for (int i = spawnedIngredients.Count - 1; i >= 0; i--)
            {
                if (spawnedIngredients[i] != null)
                {
                    ReleaseIngredient(spawnedIngredients[i]);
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
            requiredCounts.Clear();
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

                    AddRequirement(
                        customer.CurrentOrder.Recipe.BaseIngredient);
                    AddRequirement(
                        customer.CurrentOrder.Recipe.Topping);
                }
            }

            spawnedIngredients.RemoveAll(ingredient => ingredient == null);
            for (int i = spawnedIngredients.Count - 1; i >= 0; i--)
            {
                IngredientPickup ingredient = spawnedIngredients[i];
                IngredientIdentity identity =
                    ingredient.GetComponent<IngredientIdentity>();
                if (identity == null ||
                    identity.Definition == null ||
                    !requiredCounts.ContainsKey(identity.Definition))
                {
                    ReleaseIngredient(ingredient);
                }
            }

            if (entries == null)
            {
                return;
            }

            foreach (SpawnEntry entry in entries)
            {
                if (entry.Prefab == null || entry.Definition == null)
                {
                    continue;
                }

                requiredCounts.TryGetValue(
                    entry.Definition,
                    out int requiredCount);
                int activeCount = CountActive(entry.Definition);
                while (activeCount < requiredCount)
                {
                    if (!TrySpawnIngredient(entry))
                    {
                        break;
                    }

                    activeCount++;
                }

                while (activeCount > requiredCount)
                {
                    if (!TryReleaseExtra(entry.Definition))
                    {
                        break;
                    }

                    activeCount--;
                }
            }
        }

        private void AddRequirement(IngredientDefinition definition)
        {
            if (definition == null)
            {
                return;
            }

            requiredCounts.TryGetValue(definition, out int count);
            requiredCounts[definition] = count + copiesPerCustomer;
        }

        private int CountActive(IngredientDefinition definition)
        {
            int count = 0;
            for (int i = 0; i < spawnedIngredients.Count; i++)
            {
                IngredientPickup ingredient = spawnedIngredients[i];
                if (ingredient == null)
                {
                    continue;
                }

                IngredientIdentity identity =
                    ingredient.GetComponent<IngredientIdentity>();
                if (identity != null && identity.Definition == definition)
                {
                    count++;
                }
            }

            return count;
        }

        private bool TrySpawnIngredient(SpawnEntry entry)
        {
            if (!TryGetSpawnPosition(entry, out Vector3 position))
            {
                return false;
            }

            IngredientPickup ingredient = GetPooledIngredient(entry);
            if (spawnParent != null)
            {
                ingredient.transform.SetParent(spawnParent, true);
            }

            ingredient.transform.SetPositionAndRotation(
                position,
                Quaternion.identity);
            ingredient.transform.localScale =
                entry.Prefab.transform.localScale * ingredientScale;
            ingredient.gameObject.SetActive(true);
            ingredient.name = entry.Definition.DisplayName;
            ingredient.ConfigurePool(ReleaseCollectedIngredient);
            spawnedIngredients.Add(ingredient);
            return true;
        }

        private bool TryReleaseExtra(IngredientDefinition definition)
        {
            for (int i = spawnedIngredients.Count - 1; i >= 0; i--)
            {
                IngredientPickup ingredient = spawnedIngredients[i];
                IngredientIdentity identity =
                    ingredient == null
                        ? null
                        : ingredient.GetComponent<IngredientIdentity>();
                if (identity != null && identity.Definition == definition)
                {
                    ReleaseIngredient(ingredient);
                    return true;
                }
            }

            return false;
        }

        private bool TryGetSpawnPosition(
            SpawnEntry entry,
            out Vector3 position)
        {
            position = Vector3.zero;
            float hover = spawnHeight;
            for (int attempt = 0; attempt < 30; attempt++)
            {
                Vector3 candidate = new Vector3(
                    UnityEngine.Random.Range(arenaMinimum.x, arenaMaximum.x),
                    0f,
                    UnityEngine.Random.Range(arenaMinimum.y, arenaMaximum.y));
                if (arenaGround != null)
                {
                    candidate = arenaGround.SnapToGround(candidate, hover);
                }
                else
                {
                    candidate.y = hover;
                }

                if (IsFarEnoughFromIngredients(candidate))
                {
                    position = candidate;
                    return true;
                }
            }

            return false;
        }

        private bool IsFarEnoughFromIngredients(Vector3 candidate)
        {
            float spacingSq = spawnSpacing * spawnSpacing;
            for (int i = 0; i < spawnedIngredients.Count; i++)
            {
                IngredientPickup ingredient = spawnedIngredients[i];
                if (ingredient == null)
                {
                    continue;
                }

                Vector3 offset =
                    ingredient.transform.position - candidate;
                offset.y = 0f;
                if (offset.sqrMagnitude < spacingSq)
                {
                    return false;
                }
            }

            return true;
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

            return spawnParent == null
                ? Instantiate(entry.Prefab)
                : Instantiate(entry.Prefab, spawnParent);
        }

        private void ReleaseCollectedIngredient(
            IngredientPickup ingredient)
        {
            ReleaseIngredient(ingredient);
        }

        private void ReleaseIngredient(IngredientPickup ingredient)
        {
            if (ingredient == null)
            {
                return;
            }

            spawnedIngredients.Remove(ingredient);
            ingredient.gameObject.SetActive(false);

            IngredientIdentity identity =
                ingredient.GetComponent<IngredientIdentity>();
            if (identity == null || identity.Definition == null)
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

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.55f, 0.15f, 0.9f);
            Vector3 a = new Vector3(arenaMinimum.x, 0.7f, arenaMinimum.y);
            Vector3 b = new Vector3(arenaMaximum.x, 0.7f, arenaMinimum.y);
            Vector3 c = new Vector3(arenaMaximum.x, 0.7f, arenaMaximum.y);
            Vector3 d = new Vector3(arenaMinimum.x, 0.7f, arenaMaximum.y);
            Gizmos.DrawLine(a, b);
            Gizmos.DrawLine(b, c);
            Gizmos.DrawLine(c, d);
            Gizmos.DrawLine(d, a);
        }
    }
}
