using System.Collections.Generic;
using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class CustomerSpawner : MonoBehaviour
    {
        [SerializeField] private CustomerController customerPrefab;
        [SerializeField] private int maximumActiveCustomers = 4;
        [SerializeField] private int customerPoolSize = 8;
        [SerializeField] private float spawnInterval = 8f;
        [SerializeField] private float customerMovementSpeedMin = 1.2f;
        [SerializeField] private float customerMovementSpeedMax = 2f;
        [SerializeField] private float customerResponseTime = 45f;
        [SerializeField] private float minimumSpawnDistanceFromPlayers = 3f;
        [SerializeField] private Vector2 arenaMinimum = new Vector2(-18f, -18f);
        [SerializeField] private Vector2 arenaMaximum = new Vector2(18f, 18f);
        [SerializeField] private Transform[] players;
        [SerializeField] private OrderGenerator orderGenerator;
        [SerializeField] private ArenaGround arenaGround;
        [SerializeField] private Transform spawnParent;
        [SerializeField] private GameObject[] characterPrefabs;
        [SerializeField] private MinimapFieldMap fieldMap;
        [SerializeField] private float customerAreaScale = 1f;
        [SerializeField] private float customerSeparation = 4f;
        [SerializeField] private Texture2D customerFeedbackSheet;
        [SerializeField] private float customerFeedbackSize = 0.9f;
        [SerializeField] private Vector3 customerFeedbackOffset =
            new Vector3(0f, 2.6f, 0f);

        private readonly List<CustomerController> activeCustomers =
            new List<CustomerController>();
        private readonly Queue<CustomerController> pooledCustomers =
            new Queue<CustomerController>();
        private float nextSpawnTime;
        private int nextCustomerId;
        private bool resetting;

        public IReadOnlyList<CustomerController> ActiveCustomers =>
            activeCustomers;

        public void Configure(
            CustomerController prefab,
            Transform[] playerTransforms,
            int maxCustomers,
            float interval,
            float movementSpeedMin,
            float movementSpeedMax,
            float responseTime,
            float minimumPlayerDistance,
            Vector2 minimumBounds,
            Vector2 maximumBounds)
        {
            customerPrefab = prefab;
            players = playerTransforms;
            maximumActiveCustomers = maxCustomers;
            spawnInterval = interval;
            customerMovementSpeedMin = movementSpeedMin;
            customerMovementSpeedMax = movementSpeedMax;
            customerResponseTime = responseTime;
            minimumSpawnDistanceFromPlayers = minimumPlayerDistance;
            arenaMinimum = minimumBounds;
            arenaMaximum = maximumBounds;
        }

        public void ConfigureOrderGenerator(OrderGenerator generator)
        {
            orderGenerator = generator;
        }

        public void ConfigureGround(ArenaGround ground)
        {
            arenaGround = ground;
        }

        public void ConfigureField(
            MinimapFieldMap map,
            float areaScale)
        {
            fieldMap = map;
            customerAreaScale = Mathf.Clamp(areaScale, 0.1f, 1f);
        }

        public void ConfigureFeedback(
            Texture2D sheet,
            float size,
            Vector3 offset)
        {
            customerFeedbackSheet = sheet;
            customerFeedbackSize = Mathf.Max(0.05f, size);
            customerFeedbackOffset = offset;
        }

        private void ApplyLiveCustomerLimits()
        {
            if (GameController.Instance == null)
            {
                return;
            }

            int maxCustomers = GameController.Instance.CurrentMaxCustomers;
            float interval = GameController.Instance.CurrentCustomerSpawnInterval;
            bool intervalShortened = interval < spawnInterval;
            maximumActiveCustomers = maxCustomers;
            spawnInterval = interval;
            if (intervalShortened &&
                nextSpawnTime > Time.time + spawnInterval)
            {
                nextSpawnTime = Time.time + spawnInterval;
            }
        }

        public void ApplyRules(
            int maxCustomers,
            float interval,
            float movementSpeedMin,
            float movementSpeedMax,
            float minimumPlayerDistance,
            Vector2 minimumBounds,
            Vector2 maximumBounds)
        {
            maximumActiveCustomers = maxCustomers;
            spawnInterval = interval;
            customerMovementSpeedMin = Mathf.Max(0.1f, movementSpeedMin);
            customerMovementSpeedMax = Mathf.Max(
                customerMovementSpeedMin,
                movementSpeedMax);
            minimumSpawnDistanceFromPlayers = minimumPlayerDistance;
            arenaMinimum = minimumBounds;
            arenaMaximum = maximumBounds;
        }

        public void ConfigureCharacterPrefabs(
            GameObject[] prefabs)
        {
            characterPrefabs = prefabs;
        }

        public void BeginMatch()
        {
            nextSpawnTime = Time.time;
        }

        public void ResetSpawner()
        {
            resetting = true;
            for (int i = activeCustomers.Count - 1; i >= 0; i--)
            {
                if (activeCustomers[i] != null)
                {
                    Destroy(activeCustomers[i].gameObject);
                }
            }

            while (pooledCustomers.Count > 0)
            {
                CustomerController pooled = pooledCustomers.Dequeue();
                if (pooled != null)
                {
                    Destroy(pooled.gameObject);
                }
            }

            activeCustomers.Clear();
            nextCustomerId = 0;
            nextSpawnTime = Time.time;
            resetting = false;
            PrewarmPool();
        }

        private void Start()
        {
            nextSpawnTime = Time.time;
            PrewarmPool();
        }

        private void Update()
        {
            if (GameController.Instance == null ||
                !GameController.Instance.IsMatchActive)
            {
                return;
            }

            activeCustomers.RemoveAll(customer => customer == null);
            ApplyLiveCustomerLimits();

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

            CustomerController customer = TakeCustomer(spawnPosition);
            customer.name = $"Customer {nextCustomerId + 1}";
            AssignCharacterFromList(customer, nextCustomerId);
            customer.ConfigureField(fieldMap, customerAreaScale, this);
            customer.ConfigureGround(arenaGround);
            customer.ConfigureFeedback(
                customerFeedbackSheet,
                customerFeedbackSize,
                customerFeedbackOffset);
            customer.Initialize(
                nextCustomerId++,
                Random.Range(
                    customerMovementSpeedMin,
                    customerMovementSpeedMax),
                arenaMinimum,
                arenaMaximum);
            activeCustomers.Add(customer);

            customer.EnterArena();
            if (orderGenerator != null &&
                orderGenerator.TryGenerate(out CustomerOrder order))
            {
                customer.AssignOrder(order);
            }
            if (AudioController.Instance != null)
            {
                AudioController.Instance.PlayCustomerIntro();
            }

            return true;
        }

        private CustomerController TakeCustomer(Vector3 spawnPosition)
        {
            CustomerController customer = null;
            while (pooledCustomers.Count > 0 && customer == null)
            {
                customer = pooledCustomers.Dequeue();
            }

            if (customer == null)
            {
                customer = CreateCustomer(spawnPosition);
            }
            else
            {
                customer.transform.SetParent(spawnParent, true);
                customer.transform.SetPositionAndRotation(
                    spawnPosition,
                    Quaternion.identity);
                customer.gameObject.SetActive(true);
            }

            return customer;
        }

        private CustomerController CreateCustomer(Vector3 spawnPosition)
        {
            CustomerController customer =
                Instantiate(
                    customerPrefab,
                    spawnPosition,
                    Quaternion.identity,
                    spawnParent);
            customer.LeavingArena += HandleCustomerLeaving;
            AssignCharacterFromList(
                customer,
                pooledCustomers.Count + activeCustomers.Count);
            return customer;
        }

        private void AssignCharacterFromList(
            CustomerController customer,
            int characterIndex)
        {
            if (customer == null ||
                characterPrefabs == null ||
                characterPrefabs.Length == 0)
            {
                return;
            }

            GameObject characterPrefab =
                characterPrefabs[
                    Mathf.Abs(characterIndex) % characterPrefabs.Length];
            customer.ConfigureCharacter(characterPrefab);
        }

        private void PrewarmPool()
        {
            if (customerPrefab == null)
            {
                return;
            }

            int targetCount = Mathf.Max(0, customerPoolSize);
            while (pooledCustomers.Count + activeCustomers.Count < targetCount)
            {
                CustomerController customer =
                    CreateCustomer(transform.position);
                customer.PrepareForPool();
                customer.gameObject.SetActive(false);
                pooledCustomers.Enqueue(customer);
            }
        }

        private bool TryGetSpawnPosition(out Vector3 position)
        {
            position = Vector3.zero;

            for (int attempt = 0; attempt < 40; attempt++)
            {
                Vector3 candidate;
                if (fieldMap != null &&
                    fieldMap.TryGetRandomPoint(
                        customerAreaScale,
                        0f,
                        out candidate))
                {
                    candidate.y = GetCustomerFloorY(candidate);
                }
                else
                {
                    candidate = new Vector3(
                        Random.Range(arenaMinimum.x, arenaMaximum.x),
                        0f,
                        Random.Range(arenaMinimum.y, arenaMaximum.y));
                    candidate.y = GetCustomerFloorY(candidate);
                }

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

        private float GetCustomerFloorY(Vector3 worldPosition)
        {
            if (arenaGround != null &&
                arenaGround.TryGetHeight(worldPosition, out float sampledY))
            {
                return sampledY;
            }

            return 0f;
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
                    Vector3.Distance(customer.Position, candidate) <
                    customerSeparation)
                {
                    return true;
                }
            }

            return false;
        }

        private void HandleCustomerLeaving(CustomerController customer)
        {
            if (customer == null)
            {
                return;
            }

            activeCustomers.Remove(customer);
            if (resetting)
            {
                return;
            }

            customer.PrepareForPool();
            customer.gameObject.SetActive(false);
            if (!pooledCustomers.Contains(customer))
            {
                pooledCustomers.Enqueue(customer);
            }
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.35f, 0.95f, 0.45f, 0.95f);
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
