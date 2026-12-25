using System;
using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CapsuleCollider))]
    public sealed class CustomerController : MonoBehaviour
    {
        public enum State
        {
            Spawning,
            EnteringArena,
            WaitingForOrder,
            OrderAssigned,
            OrderCompleted,
            OrderFailed,
            LeavingArena
        }

        [SerializeField] private float movementSpeed = 1.5f;
        [SerializeField] private float arrivalDistance = 0.35f;
        [SerializeField] private float minDestinationDistance = 2f;
        [SerializeField] private Vector2 arenaMin = new Vector2(-9f, -9f);
        [SerializeField] private Vector2 arenaMax = new Vector2(9f, 9f);

        private int customerId;
        private State state;
        private Vector3 destination;
        private float nextDestinationTime;
        private bool isInitialized;
        private CustomerOrder currentOrder;

        public int CustomerId => customerId;
        public State CurrentState => state;
        public Vector3 Position => transform.position;
        public CustomerOrder CurrentOrder => currentOrder;

        public event Action<CustomerController> LeavingArena;

        public void Initialize(
            int id,
            float speed,
            Vector2 minimumBounds,
            Vector2 maximumBounds)
        {
            customerId = id;
            movementSpeed = speed;
            arenaMin = minimumBounds;
            arenaMax = maximumBounds;
            state = State.Spawning;
            isInitialized = true;
            ChooseDestination();
        }

        public void EnterArena()
        {
            if (!isInitialized)
            {
                Debug.LogError(
                    $"Customer '{name}' cannot enter the arena before initialization.",
                    this);
                return;
            }

            state = State.EnteringArena;
            ChooseDestination();
        }

        public void AssignOrder()
        {
            if (state != State.WaitingForOrder &&
                state != State.EnteringArena)
            {
                return;
            }

            state = State.OrderAssigned;
        }

        public void AssignOrder(CustomerOrder order)
        {
            if (!order.IsValid)
            {
                Debug.LogError(
                    $"Customer '{name}' received an invalid order.",
                    this);
                return;
            }

            currentOrder = order;
            AssignOrder();

            OrderDisplay display =
                GetComponentInChildren<OrderDisplay>();
            if (display != null)
            {
                display.Show(order);
            }
        }

        public void CompleteOrder()
        {
            if (state != State.OrderAssigned)
            {
                return;
            }

            state = State.OrderCompleted;
        }

        public void FailOrder()
        {
            if (state != State.OrderAssigned)
            {
                return;
            }

            state = State.OrderFailed;
        }

        public bool TryReceiveDelivery(
            IceCreamRecipe recipe,
            int playerId)
        {
            if (state != State.OrderAssigned ||
                recipe == null ||
                !currentOrder.IsValid)
            {
                return false;
            }

            bool isCorrect = recipe.Matches(
                currentOrder.Recipe.BaseIngredient,
                currentOrder.Recipe.Topping);

            if (isCorrect)
            {
                CompleteOrder();
            }
            else
            {
                FailOrder();
            }

            return true;
        }

        private void Update()
        {
            if (!isInitialized)
            {
                return;
            }

            if (state == State.OrderCompleted ||
                state == State.OrderFailed ||
                state == State.LeavingArena)
            {
                MoveTowardDestination();
                return;
            }

            if (state == State.EnteringArena)
            {
                MoveTowardDestination();
                if (ReachedDestination())
                {
                    state = State.WaitingForOrder;
                }

                return;
            }

            if (state == State.WaitingForOrder ||
                state == State.OrderAssigned)
            {
                if (Time.time >= nextDestinationTime ||
                    ReachedDestination())
                {
                    ChooseDestination();
                }

                MoveTowardDestination();
            }
        }

        private void MoveTowardDestination()
        {
            Vector3 direction = destination - transform.position;
            direction.y = 0f;

            if (direction.sqrMagnitude <= arrivalDistance * arrivalDistance)
            {
                return;
            }

            transform.position += direction.normalized *
                (movementSpeed * Time.deltaTime);
        }

        private bool ReachedDestination()
        {
            Vector3 delta = destination - transform.position;
            delta.y = 0f;
            return delta.sqrMagnitude <= arrivalDistance * arrivalDistance;
        }

        private void ChooseDestination()
        {
            Vector3 candidate;
            int attempts = 0;

            do
            {
                candidate = new Vector3(
                    UnityEngine.Random.Range(arenaMin.x, arenaMax.x),
                    transform.position.y,
                    UnityEngine.Random.Range(arenaMin.y, arenaMax.y));
                attempts++;
            }
            while (Vector3.Distance(candidate, transform.position) <
                   minDestinationDistance &&
                   attempts < 20);

            destination = candidate;
            nextDestinationTime = Time.time +
                UnityEngine.Random.Range(3f, 6f);
        }

        private void BeginLeaving()
        {
            state = State.LeavingArena;
            destination = new Vector3(
                transform.position.x,
                transform.position.y,
                arenaMin.y - 2f);
            nextDestinationTime = 0f;
        }

        private void OnDestroy()
        {
            LeavingArena?.Invoke(this);
        }
    }
}
