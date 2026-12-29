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
        [SerializeField] private MinimapFieldMap fieldMap;
        [SerializeField] private float ingredientAreaScale = 0.8f;

        private readonly List<IngredientPickup> spawnedIngredients =
            new List<IngredientPickup>();
        private readonly Dictionary<IngredientDefinition, int> requiredCounts =
            new Dictionary<IngredientDefinition, int>();
        private readonly Dictionary<IngredientDefinition,
            Queue<IngredientPickup>> ingredientPool =
            new Dictionary<IngredientDefinition, Queue<IngredientPickup>>();

        public IReadOnlyList<IngredientPickup> ActiveIngredients =>
            spawnedIngredients;

        public IngredientPickup GetPrefab(IngredientDefinition definition)
        {
            if (definition == null || entries == null)
            {
                return null;
            }

            for (int i = 0; i < entries.Length; i++)
            {
                if (SameIngredient(entries[i].Definition, definition))
                {
                    return entries[i].Prefab;
                }
            }

            return null;
        }

        public void DropNear(
            IngredientDefinition definition,
            Vector3 customerPosition)
        {
            Vector2 offset = UnityEngine.Random.insideUnitCircle;
            if (offset.sqrMagnitude < 0.04f)
            {
                offset = Vector2.right;
            }

            offset = offset.normalized * 1.35f;
            Vector3 position = customerPosition +
                new Vector3(offset.x, 0f, offset.y);
            position = ClampToIngredientArea(position);
            if (arenaGround != null)
            {
                position = arenaGround.SnapToGround(position, spawnHeight);
            }
            else
            {
                position.y = spawnHeight;
            }

            DropIngredient(definition, position);
        }

        public void DropIngredient(
            IngredientDefinition definition,
            Vector3 position)
        {
            if (definition == null || entries == null)
            {
                return;
            }

            SpawnEntry? match = null;
            for (int i = 0; i < entries.Length; i++)
            {
                if (SameIngredient(entries[i].Definition, definition) &&
                    entries[i].Prefab != null)
                {
                    match = entries[i];
                    break;
                }
            }

            if (match == null)
            {
                return;
            }

            SpawnEntry entry = match.Value;
            IngredientPickup ingredient = CreateIngredientInstance(entry);
            if (ingredient == null)
            {
                return;
            }

            position = ClampToIngredientArea(position);
            position = SnapToSpawnHeight(position);
            ingredient.transform.SetPositionAndRotation(
                position,
                Quaternion.identity);
            ingredient.transform.localScale =
                entry.Prefab.transform.localScale * ingredientScale;
            ingredient.gameObject.SetActive(true);
            ingredient.name = definition.DisplayName;
            ConfigureIngredient(ingredient, definition);
            ingredient.ConfigurePool(null);
        }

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

        public void ConfigureField(
            MinimapFieldMap map,
            float areaScale)
        {
            fieldMap = map;
            ingredientAreaScale = Mathf.Clamp(areaScale, 0.1f, 1f);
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
        }

        private void Update()
        {
            if (GameController.Instance == null ||
                !GameController.Instance.IsMatchActive)
            {
                return;
            }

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
                    if (!CustomerNeedsIngredients(customer))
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
                IngredientDefinition definition =
                    GetIngredientDefinition(ingredient);
                if (definition == null ||
                    !HasRequirement(definition))
                {
                    ReleaseIngredient(ingredient);
                }
            }

            if (entries == null)
            {
                return;
            }

            foreach (KeyValuePair<IngredientDefinition, int> requirement in
                requiredCounts)
            {
                if (!TryGetSpawnEntry(requirement.Key, out SpawnEntry entry))
                {
                    continue;
                }

                int requiredCount = requirement.Value;
                int activeCount = CountActive(requirement.Key);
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
                    if (!TryReleaseExtra(requirement.Key))
                    {
                        break;
                    }

                    activeCount--;
                }
            }
        }

        private static bool CustomerNeedsIngredients(
            CustomerController customer)
        {
            if (customer == null ||
                !customer.CurrentOrder.IsValid)
            {
                return false;
            }

            CustomerController.State state = customer.CurrentState;
            return state == CustomerController.State.EnteringArena ||
                   state == CustomerController.State.WaitingForOrder ||
                   state == CustomerController.State.OrderAssigned ||
                   state == CustomerController.State.PanAttacking ||
                   state == CustomerController.State.RespondingToOtherPlayer;
        }

        private void AddRequirement(IngredientDefinition definition)
        {
            IngredientDefinition resolved = ResolveDefinition(definition);
            if (resolved == null)
            {
                return;
            }

            requiredCounts.TryGetValue(resolved, out int count);
            requiredCounts[resolved] = count + copiesPerCustomer;
        }

        private IngredientDefinition ResolveDefinition(
            IngredientDefinition definition)
        {
            if (definition == null)
            {
                return null;
            }

            if (TryGetSpawnEntry(definition, out SpawnEntry entry) &&
                entry.Definition != null)
            {
                return entry.Definition;
            }

            return definition;
        }

        private bool TryGetSpawnEntry(
            IngredientDefinition definition,
            out SpawnEntry entry)
        {
            entry = default;
            if (definition == null || entries == null)
            {
                return false;
            }

            for (int i = 0; i < entries.Length; i++)
            {
                if (SameIngredient(entries[i].Definition, definition) &&
                    entries[i].Prefab != null)
                {
                    entry = entries[i];
                    return true;
                }
            }

            return false;
        }

        private bool HasRequirement(IngredientDefinition definition)
        {
            if (definition == null)
            {
                return false;
            }

            if (requiredCounts.ContainsKey(definition))
            {
                return true;
            }

            foreach (KeyValuePair<IngredientDefinition, int> requirement in
                requiredCounts)
            {
                if (SameIngredient(requirement.Key, definition))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool SameIngredient(
            IngredientDefinition left,
            IngredientDefinition right)
        {
            if (left == null || right == null)
            {
                return false;
            }

            if (left == right)
            {
                return true;
            }

            return !string.IsNullOrEmpty(left.IngredientId) &&
                   left.IngredientId == right.IngredientId;
        }

        private static IngredientDefinition GetIngredientDefinition(
            IngredientPickup ingredient)
        {
            if (ingredient == null)
            {
                return null;
            }

            IngredientIdentity identity =
                ingredient.GetComponent<IngredientIdentity>();
            if (identity == null)
            {
                identity =
                    ingredient.GetComponentInChildren<IngredientIdentity>(
                        true);
            }

            return identity == null ? null : identity.Definition;
        }

        private static void ConfigureIngredient(
            IngredientPickup ingredient,
            IngredientDefinition definition)
        {
            if (ingredient == null || definition == null)
            {
                return;
            }

            IngredientIdentity identity =
                ingredient.GetComponent<IngredientIdentity>();
            if (identity == null)
            {
                identity =
                    ingredient.GetComponentInChildren<IngredientIdentity>(
                        true);
            }

            if (identity == null)
            {
                identity =
                    ingredient.gameObject.AddComponent<IngredientIdentity>();
            }

            identity.Configure(definition);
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

                if (SameIngredient(
                        GetIngredientDefinition(ingredient),
                        definition))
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
            if (ingredient == null)
            {
                return false;
            }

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
            ConfigureIngredient(ingredient, entry.Definition);
            ingredient.ConfigurePool(ReleaseCollectedIngredient);
            spawnedIngredients.Add(ingredient);
            return true;
        }

        private bool TryReleaseExtra(IngredientDefinition definition)
        {
            for (int i = spawnedIngredients.Count - 1; i >= 0; i--)
            {
                IngredientPickup ingredient = spawnedIngredients[i];
                if (SameIngredient(
                        GetIngredientDefinition(ingredient),
                        definition))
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
            Vector3 fallback = Vector3.zero;
            bool hasFallback = false;
            for (int attempt = 0; attempt < 40; attempt++)
            {
                Vector3 candidate = CreateSpawnCandidate(hover);
                if (!hasFallback)
                {
                    fallback = candidate;
                    hasFallback = true;
                }

                if (IsFarEnoughFromIngredients(candidate) &&
                    IsInsideIngredientArea(candidate))
                {
                    position = candidate;
                    return true;
                }
            }

            if (hasFallback)
            {
                position = fallback;
                return true;
            }

            return false;
        }

        private Vector3 CreateSpawnCandidate(float hover)
        {
            Vector3 candidate;
            if (fieldMap != null &&
                fieldMap.TryGetRandomPoint(
                    ingredientAreaScale,
                    0f,
                    out candidate))
            {
                candidate.y = hover;
            }
            else
            {
                candidate = new Vector3(
                    UnityEngine.Random.Range(arenaMinimum.x, arenaMaximum.x),
                    0f,
                    UnityEngine.Random.Range(arenaMinimum.y, arenaMaximum.y));
            }

            candidate = ClampToIngredientArea(candidate);
            if (arenaGround != null)
            {
                candidate = arenaGround.SnapToGround(candidate, hover);
            }
            else
            {
                candidate.y = hover;
            }

            return candidate;
        }

        private Vector3 SnapToSpawnHeight(Vector3 worldPosition)
        {
            if (arenaGround != null)
            {
                return arenaGround.SnapToGround(worldPosition, spawnHeight);
            }

            worldPosition.y = spawnHeight;
            return worldPosition;
        }

        private Vector3 ClampToIngredientArea(Vector3 worldPosition)
        {
            if (fieldMap != null &&
                fieldMap.TryClampToArea(
                    worldPosition,
                    ingredientAreaScale,
                    out Vector3 clamped))
            {
                clamped.y = worldPosition.y;
                return clamped;
            }

            worldPosition.x = Mathf.Clamp(
                worldPosition.x,
                arenaMinimum.x,
                arenaMaximum.x);
            worldPosition.z = Mathf.Clamp(
                worldPosition.z,
                arenaMinimum.y,
                arenaMaximum.y);
            return worldPosition;
        }

        private bool IsInsideIngredientArea(Vector3 worldPosition)
        {
            if (fieldMap == null)
            {
                return true;
            }

            return fieldMap.Contains(worldPosition, ingredientAreaScale);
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
                IngredientPickup pooled = pool.Dequeue();
                if (pooled != null)
                {
                    return pooled;
                }
            }

            return CreateIngredientInstance(entry);
        }

        private IngredientPickup CreateIngredientInstance(SpawnEntry entry)
        {
            if (entry.Prefab == null)
            {
                return null;
            }

            GameObject instance =
                spawnParent == null
                    ? Instantiate(entry.Prefab.gameObject)
                    : Instantiate(entry.Prefab.gameObject, spawnParent);
            IngredientPickup pickup =
                instance.GetComponent<IngredientPickup>();
            if (pickup == null)
            {
                pickup = instance.GetComponentInChildren<IngredientPickup>(
                    true);
            }

            return pickup;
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

            IngredientDefinition definition =
                GetIngredientDefinition(ingredient);
            if (definition == null)
            {
                Destroy(ingredient.gameObject);
                return;
            }

            IngredientDefinition poolKey = ResolveDefinition(definition);
            if (!ingredientPool.TryGetValue(
                    poolKey,
                    out Queue<IngredientPickup> pool))
            {
                pool = new Queue<IngredientPickup>();
                ingredientPool.Add(poolKey, pool);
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
