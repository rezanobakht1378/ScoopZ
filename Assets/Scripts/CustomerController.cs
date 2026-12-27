using System;
using ithappy.Creative_Characters_FREE.Controller;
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
            LeavingArena,
            RespondingToOtherPlayer
        }

        [SerializeField] private float movementSpeed = 1.5f;
        [SerializeField] private float arrivalDistance = 0.35f;
        [SerializeField] private float minDestinationDistance = 2f;
        [SerializeField] private Vector2 arenaMin = new Vector2(-18f, -18f);
        [SerializeField] private Vector2 arenaMax = new Vector2(18f, 18f);
        [SerializeField] private Transform baseMesh;
        [SerializeField] private AnimationClip walkClip;
        [SerializeField] private RuntimeAnimatorController walkController;
        [SerializeField] private float turnSpeed = 8f;
        [SerializeField] private MinimapFieldMap fieldMap;
        [SerializeField] private float fieldAreaScale = 0.8f;
        [SerializeField] private ArenaGround arenaGround;

        private int customerId;
        private State state;
        private Vector3 destination;
        private float nextDestinationTime;
        private bool isInitialized;
        private CustomerOrder currentOrder;
        private Transform responseTarget;
        private int responseTargetPlayerId;
        private float responseDeadline;
        private bool responseTimedOut;
        private GameObject angryEffect;
        private TextMesh angryText;
        private Light angryLight;
        private float angryPulse;
        private GameObject characterVisual;

        public int CustomerId => customerId;
        public State CurrentState => state;
        public Vector3 Position => transform.position;
        public CustomerOrder CurrentOrder => currentOrder;
        public bool IsResponding =>
            state == State.RespondingToOtherPlayer;

        public event Action<CustomerController> LeavingArena;

        public void ConfigureCharacter(GameObject characterPrefab)
        {
            if (characterPrefab == null)
            {
                return;
            }

            if (characterVisual != null)
            {
                characterVisual.SetActive(false);
                Destroy(characterVisual);
            }

            if (baseMesh != null)
            {
                baseMesh.gameObject.SetActive(false);
                Destroy(baseMesh.gameObject);
                baseMesh = null;
            }

            characterVisual =
                Instantiate(characterPrefab);
            characterVisual.name = "Character Visual";
            characterVisual.transform.SetParent(
                transform,
                false);
            characterVisual.transform.localPosition = Vector3.zero;
            characterVisual.transform.localRotation =
                Quaternion.identity;

            MovePlayerInput legacyInput =
                characterVisual.GetComponentInChildren<MovePlayerInput>(
                    true);
            if (legacyInput != null)
            {
                legacyInput.enabled = false;
            }

            DisableNestedCustomerLogic();
            PlayWalkAnimation();
        }

        public void ConfigureField(
            MinimapFieldMap map,
            float areaScale)
        {
            fieldMap = map;
            fieldAreaScale = Mathf.Clamp(areaScale, 0.1f, 1f);
        }

        public void ConfigureGround(ArenaGround ground)
        {
            arenaGround = ground;
            SnapToGround();
        }

        private void PlayWalkAnimation()
        {
            if (characterVisual == null)
            {
                return;
            }

            Animator[] animators =
                characterVisual.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < animators.Length; i++)
            {
                animators[i].runtimeAnimatorController = null;
                animators[i].applyRootMotion = false;
            }

            CharacterClipPlayer player =
                characterVisual.GetComponent<CharacterClipPlayer>();
            if (player == null)
            {
                player =
                    characterVisual.AddComponent<CharacterClipPlayer>();
            }

            if (walkClip != null)
            {
                player.Play(walkClip);
                return;
            }

            if (walkController != null)
            {
                player.PlayController(walkController);
            }
        }

        private void DisableNestedCustomerLogic()
        {
            CustomerController[] nestedControllers =
                characterVisual.GetComponentsInChildren<CustomerController>(
                    true);
            for (int i = 0; i < nestedControllers.Length; i++)
            {
                if (nestedControllers[i] != this)
                {
                    nestedControllers[i].enabled = false;
                }
            }

            OrderDisplay[] nestedDisplays =
                characterVisual.GetComponentsInChildren<OrderDisplay>(true);
            for (int i = 0; i < nestedDisplays.Length; i++)
            {
                nestedDisplays[i].enabled = false;
            }

            CapsuleCollider[] nestedColliders =
                characterVisual.GetComponentsInChildren<CapsuleCollider>(
                    true);
            for (int i = 0; i < nestedColliders.Length; i++)
            {
                nestedColliders[i].enabled = false;
            }
        }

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
            HideAngryEffect();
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
            HideAngryEffect();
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
            if (state != State.OrderAssigned &&
                state != State.RespondingToOtherPlayer)
            {
                return;
            }

            state = State.OrderCompleted;
            HideAngryEffect();
            HideOrderDisplay();
        }

        public void FailOrder()
        {
            if (state != State.OrderAssigned &&
                state != State.RespondingToOtherPlayer)
            {
                return;
            }

            state = State.OrderFailed;
            ShowAngryEffect();
        }

        public void BeginResponse(
            Transform target,
            int targetPlayerId,
            float responseDuration)
        {
            if (target == null ||
                !currentOrder.IsValid)
            {
                return;
            }

            responseTarget = target;
            responseTargetPlayerId = targetPlayerId;
            responseDeadline =
                Time.time + responseDuration;
            responseTimedOut = false;
            state = State.RespondingToOtherPlayer;
            ShowAngryEffect();
            ChooseResponseDestination();
        }

        public bool CanRespond(int playerId)
        {
            return state == State.RespondingToOtherPlayer &&
                   responseTargetPlayerId == playerId &&
                   Time.time < responseDeadline;
        }

        public event Action<CustomerController, int> ResponseTimedOut;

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

            UpdateAngryEffect();
            SnapToGround();

            if (state == State.OrderCompleted ||
                state == State.OrderFailed ||
                state == State.LeavingArena)
            {
                MoveTowardDestination();
                return;
            }

            if (state == State.RespondingToOtherPlayer)
            {
                if (Time.time >= responseDeadline &&
                    !responseTimedOut)
                {
                    responseTimedOut = true;
                    state = State.OrderFailed;
                    ResponseTimedOut?.Invoke(
                        this,
                        responseTargetPlayerId);
                    return;
                }

                if (responseTarget == null)
                {
                    return;
                }

                if (ReachedDestination())
                {
                    ChooseResponseDestination();
                }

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

            Quaternion targetRotation =
                Quaternion.LookRotation(direction.normalized);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                turnSpeed * Time.deltaTime);
            transform.position += direction.normalized *
                (movementSpeed * Time.deltaTime);
            if (state != State.LeavingArena)
            {
                transform.position = ClampToCustomerArea(transform.position);
            }

            SnapToGround();
        }

        private void SnapToGround()
        {
            if (arenaGround == null)
            {
                return;
            }

            Vector3 position = transform.position;
            if (!arenaGround.TryGetHeight(position, out float groundY))
            {
                return;
            }

            position.y = groundY;
            transform.position = position;
        }

        private void ShowAngryEffect()
        {
            EnsureAngryEffect();
            angryEffect.SetActive(true);
        }

        private void HideOrderDisplay()
        {
            OrderDisplay display =
                GetComponentInChildren<OrderDisplay>();
            if (display != null)
            {
                display.Hide();
            }
        }

        private void HideAngryEffect()
        {
            if (angryEffect != null)
            {
                angryEffect.SetActive(false);
            }
        }

        private void EnsureAngryEffect()
        {
            if (angryEffect != null)
            {
                return;
            }

            angryEffect = new GameObject("Angry Effect");
            angryEffect.transform.SetParent(transform, false);
            angryEffect.transform.localPosition =
                new Vector3(0f, 2.6f, 0f);

            angryText =
                angryEffect.AddComponent<TextMesh>();
            angryText.text = "!!!";
            angryText.anchor = TextAnchor.MiddleCenter;
            angryText.alignment = TextAlignment.Center;
            angryText.characterSize = 0.14f;
            angryText.fontSize = 64;
            angryText.color =
                new Color(1f, 0.12f, 0.08f, 1f);

            angryLight =
                angryEffect.AddComponent<Light>();
            angryLight.type = LightType.Point;
            angryLight.color =
                new Color(1f, 0.08f, 0.03f, 1f);
            angryLight.range = 2.5f;
            angryLight.intensity = 1.5f;
        }

        private void UpdateAngryEffect()
        {
            if (angryEffect == null ||
                !angryEffect.activeSelf)
            {
                return;
            }

            angryPulse += Time.deltaTime * 6f;
            float pulse =
                1f + Mathf.Sin(angryPulse) * 0.18f;
            angryEffect.transform.localScale =
                Vector3.one * pulse;
            angryEffect.transform.rotation =
                Quaternion.LookRotation(
                    Camera.main != null
                        ? Camera.main.transform.forward
                        : Vector3.forward);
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
                candidate = PickWanderPoint();
                attempts++;
            }
            while (Vector3.Distance(candidate, transform.position) <
                   minDestinationDistance &&
                   attempts < 20);

            destination = candidate;
            nextDestinationTime = Time.time +
                UnityEngine.Random.Range(3f, 6f);
        }

        private void ChooseResponseDestination()
        {
            if (responseTarget == null)
            {
                return;
            }

            Vector2 offset =
                UnityEngine.Random.insideUnitCircle * 2.5f;
            destination = ClampToCustomerArea(new Vector3(
                responseTarget.position.x + offset.x,
                transform.position.y,
                responseTarget.position.z + offset.y));
        }

        private Vector3 PickWanderPoint()
        {
            if (fieldMap != null &&
                fieldMap.TryGetRandomPoint(
                    fieldAreaScale,
                    transform.position.y,
                    out Vector3 fieldPoint))
            {
                return fieldPoint;
            }

            return new Vector3(
                UnityEngine.Random.Range(arenaMin.x, arenaMax.x),
                transform.position.y,
                UnityEngine.Random.Range(arenaMin.y, arenaMax.y));
        }

        private Vector3 ClampToCustomerArea(Vector3 worldPosition)
        {
            if (fieldMap != null &&
                fieldMap.TryClampToArea(
                    worldPosition,
                    fieldAreaScale,
                    out Vector3 clamped))
            {
                clamped.y = worldPosition.y;
                return clamped;
            }

            worldPosition.x = Mathf.Clamp(
                worldPosition.x,
                arenaMin.x,
                arenaMax.x);
            worldPosition.z = Mathf.Clamp(
                worldPosition.z,
                arenaMin.y,
                arenaMax.y);
            return worldPosition;
        }

        private void BeginLeaving()
        {
            state = State.LeavingArena;
            HideOrderDisplay();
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
