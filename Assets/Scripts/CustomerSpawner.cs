using System.Collections.Generic;
using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class CustomerSpawner : MonoBehaviour
    {
        [SerializeField] private CustomerController customerPrefab;
        [SerializeField] private int maximumActiveCustomers = 4;
        [SerializeField] private float spawnInterval = 8f;
        [SerializeField] private float customerMovementSpeed = 1.5f;
        [SerializeField] private float customerResponseTime = 45f;
        [SerializeField] private float minimumSpawnDistanceFromPlayers = 3f;
        [SerializeField] private Vector2 arenaMinimum = new Vector2(-9f, -9f);
        [SerializeField] private Vector2 arenaMaximum = new Vector2(9f, 9f);
        [SerializeField] private Transform[] players;
        [SerializeField] private OrderGenerator orderGenerator;
        [SerializeField] private GameObject[] characterPrefabs;

        private readonly List<CustomerController> activeCustomers =
            new List<CustomerController>();
        private float nextSpawnTime;
        private int nextCustomerId;

        public IReadOnlyList<CustomerController> ActiveCustomers =>
            activeCustomers;

        public void Configure(
            CustomerController prefab,
            Transform[] playerTransforms,
            int maxCustomers,
            float interval,
            float movementSpeed,
            float responseTime,
            float minimumPlayerDistance,
            Vector2 minimumBounds,
            Vector2 maximumBounds)
        {
            customerPrefab = prefab;
            players = playerTransforms;
            maximumActiveCustomers = maxCustomers;
            spawnInterval = interval;
            customerMovementSpeed = movementSpeed;
            customerResponseTime = responseTime;
            minimumSpawnDistanceFromPlayers = minimumPlayerDistance;
            arenaMinimum = minimumBounds;
            arenaMaximum = maximumBounds;
        }

        public void ConfigureOrderGenerator(OrderGenerator generator)
        {
            orderGenerator = generator;
        }

        public void ConfigureCharacterPrefabs(
            GameObject[] prefabs)
        {
            characterPrefabs = prefabs;
        }

        public void ResetSpawner()
        {
            for (int i = activeCustomers.Count - 1; i >= 0; i--)
            {
                if (activeCustomers[i] != null)
                {
                    Destroy(activeCustomers[i].gameObject);
                }
            }

            activeCustomers.Clear();
            nextCustomerId = 0;
            nextSpawnTime = Time.time;
        }

        private void Start()
        {
            nextSpawnTime = Time.time;
        }

        private void Update()
        {
            activeCustomers.RemoveAll(customer => customer == null);

            if (activeCustomers.Count >= maximumActiveCustomers ||
                Time.time < nextSpawnTime)
            {
                return;
            }

            if (TrySpawnCustomer())
            {
                nextSpawnTime = Time.time + spawnInterval;
            }
        }

        private bool TrySpawnCustomer()
        {
            if (customerPrefab == null)
            {
                Debug.LogError(
                    "CustomerSpawner requires a customer prefab.",
                    this);
                enabled = false;
                return false;
            }

            Vector3 spawnPosition;
            if (!TryGetSpawnPosition(out spawnPosition))
            {
                return false;
            }

            CustomerController customer =
                Instantiate(customerPrefab, spawnPosition, Quaternion.identity);
            customer.name = $"Customer {nextCustomerId + 1}";
            if (characterPrefabs != null &&
                characterPrefabs.Length > 0)
            {
                GameObject characterPrefab =
                    characterPrefabs[
                        nextCustomerId % characterPrefabs.Length];
                customer.ConfigureCharacter(characterPrefab);
            }
            customer.Initialize(
                nextCustomerId++,
                customerMovementSpeed,
                arenaMinimum,
                arenaMaximum);
            customer.LeavingArena += HandleCustomerLeaving;
            activeCustomers.Add(customer);

            if (orderGenerator != null &&
                orderGenerator.TryGenerate(out CustomerOrder order))
            {
                customer.AssignOrder(order);
            }

            customer.EnterArena();
            return true;
        }

        private bool TryGetSpawnPosition(out Vector3 position)
        {
            position = Vector3.zero;

            for (int attempt = 0; attempt < 40; attempt++)
            {
                Vector3 candidate = new Vector3(
                    Random.Range(arenaMinimum.x, arenaMaximum.x),
                    GetCustomerFloorY(),
                    Random.Range(arenaMinimum.y, arenaMaximum.y));

                if (!IsFarEnoughFromPlayers(candidate) ||
                    IsTooCloseToCustomer(candidate))
                {
                    continue;
                }

                position = candidate;
                return true;
            }

            return false;
        }

        private float GetCustomerFloorY()
        {
            CapsuleCollider collider =
                customerPrefab.GetComponent<CapsuleCollider>();
            float height =
                collider == null
                    ? 2f
                    : collider.height;
            float scaleY =
                Mathf.Abs(customerPrefab.transform.localScale.y);
            float centerY =
                collider == null
                    ? 0f
                    : collider.center.y;
            return height * scaleY * 0.5f +
                   centerY * scaleY;
        }

        private bool IsFarEnoughFromPlayers(Vector3 candidate)
        {
            if (players == null)
            {
                return true;
            }

            foreach (Transform player in players)
            {
                if (player != null &&
                    Vector3.Distance(player.position, candidate) <
                    minimumSpawnDistanceFromPlayers)
                {
                    return false;
                }
            }

            return true;
        }

        private bool IsTooCloseToCustomer(Vector3 candidate)
        {
            foreach (CustomerController customer in activeCustomers)
            {
                if (customer != null &&
                    Vector3.Distance(customer.Position, candidate) < 1.5f)
                {
                    return true;
                }
            }

            return false;
        }

        private void HandleCustomerLeaving(CustomerController customer)
        {
            activeCustomers.Remove(customer);
        }
    }
}
