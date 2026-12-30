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
            RespondingToOtherPlayer,
            Celebrating,
            PanAttacking
        }

        [SerializeField] private float movementSpeed = 1.5f;
        [SerializeField] private float arrivalDistance = 0.35f;
        [SerializeField] private float minDestinationDistance = 6f;
        [SerializeField] private float customerSeparation = 4f;
        [SerializeField] private float wanderInnerScale = 0.4f;
        [SerializeField] private Vector2 arenaMin = new Vector2(-18f, -18f);
        [SerializeField] private Vector2 arenaMax = new Vector2(18f, 18f);
        [SerializeField] private Transform baseMesh;
        [SerializeField] private AnimationClip walkClip;
        [SerializeField] private RuntimeAnimatorController walkController;
        [SerializeField] private AnimationClip[] danceClips;
        [SerializeField] private AnimationClip panAttackClip;
        [SerializeField] private float orbitRadius = 3f;
        [SerializeField] private float fallbackDanceDuration = 2f;
        [SerializeField] private float fallbackPanAttackDuration = 1.87f;
        [SerializeField] private float turnSpeed = 8f;
        [SerializeField] private Sprite hitEffectSprite;
        [SerializeField] private Vector3 hitEffectOffset =
            new Vector3(0f, 2.45f, 0f);
        [SerializeField] private float hitEffectSize = 0.7f;
        [SerializeField] private float hitEffectDuration = 0.55f;
        [SerializeField] private Texture2D feedbackSheet;
        [SerializeField] private Vector3 feedbackOffset =
            new Vector3(0f, 2.6f, 0f);
        [SerializeField] private float feedbackSize = 0.9f;
        [SerializeField] private MinimapFieldMap fieldMap;
        [SerializeField] private float fieldAreaScale = 1f;
        [SerializeField] private ArenaGround arenaGround;
        [SerializeField] private CustomerSpawner customerSpawner;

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
        private GameObject feedbackEffect;
        private SpriteRenderer feedbackRenderer;
        private float feedbackPulse;
        private static Texture2D slicedFeedbackSheet;
        private static Sprite[] goodFeedbackSprites;
        private static Sprite[] badFeedbackSprites;
        private GameObject characterVisual;
        private GameObject configuredCharacterPrefab;
        private CharacterClipPlayer clipPlayer;
        private Animator characterAnimator;
        private float actionEndTime;
        private float orbitAngle;
        private int rejectShooterPlayerId;
        private int feedbackViewerPlayerId;
        private string currentActionState;
        private SpriteRenderer hitEffectRenderer;
        private float hitEffectEndTime;
        private Transform panAttackLookTarget;

        public int CustomerId => customerId;
        public State CurrentState => state;
        public Vector3 Position => transform.position;
        public CustomerOrder CurrentOrder => currentOrder;
        public bool IsResponding =>
            state == State.RespondingToOtherPlayer;
        public bool IsPanAttacking =>
            state == State.PanAttacking;

        public event Action<CustomerController> LeavingArena;

        public void ConfigureCharacter(GameObject characterPrefab)
        {
            if (characterPrefab == null)
            {
                return;
            }

            RemovePlaceholderMesh();

            if (configuredCharacterPrefab == characterPrefab &&
                characterVisual != null)
            {
                PlayWalkAnimation();
                return;
            }

            if (characterVisual != null)
            {
                characterVisual.SetActive(false);
                Destroy(characterVisual);
            }

            configuredCharacterPrefab = characterPrefab;
            characterAnimator = null;
            clipPlayer = null;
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
            RemovePlaceholderMesh();
            PlayWalkAnimation();
        }

        private void RemovePlaceholderMesh()
        {
            if (baseMesh != null)
            {
                baseMesh.gameObject.SetActive(false);
                Destroy(baseMesh.gameObject);
                baseMesh = null;
            }

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (child == null || child.name != "Base_Mesh")
                {
                    continue;
                }

                if (characterVisual != null &&
                    child.IsChildOf(characterVisual.transform))
                {
                    continue;
                }

                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
        }

        public void ConfigureField(
            MinimapFieldMap map,
            float areaScale)
        {
            ConfigureField(map, areaScale, customerSpawner);
        }

        public void ConfigureField(
            MinimapFieldMap map,
            float areaScale,
            CustomerSpawner spawner)
        {
            fieldMap = map;
            fieldAreaScale = Mathf.Clamp(areaScale, 0.1f, 1f);
            customerSpawner = spawner;
        }

        public void ConfigureGround(ArenaGround ground)
        {
            arenaGround = ground;
            SnapToGround();
        }

        public void ConfigureFeedback(
            Texture2D sheet,
            float size,
            Vector3 offset)
        {
            if (sheet != null)
            {
                feedbackSheet = sheet;
            }

            feedbackSize = Mathf.Max(0.05f, size);
            feedbackOffset = offset;
        }

        public void PrepareForPool()
        {
            isInitialized = false;
            currentOrder = default;
            responseTarget = null;
            responseTargetPlayerId = 0;
            rejectShooterPlayerId = 0;
            feedbackViewerPlayerId = 0;
            panAttackLookTarget = null;
            actionEndTime = 0f;
            HideOrderDisplay();
            if (hitEffectRenderer != null)
            {
                hitEffectRenderer.gameObject.SetActive(false);
            }
            HideFeedback();
            RemovePlaceholderMesh();
            PlayWalkAnimation();
            state = State.Spawning;
        }

        private void PlayWalkAnimation()
        {
            currentActionState = "Walking";
            PlayAnimatorState("Walking");
        }

        private void PlayAnimatorState(string stateName)
        {
            Animator animator = GetCharacterAnimator();
            if (animator == null || string.IsNullOrEmpty(stateName))
            {
                return;
            }

            StopClipPlayer();
            if (walkController != null)
            {
                animator.runtimeAnimatorController = walkController;
            }

            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.enabled = true;
            if (!animator.isActiveAndEnabled ||
                !animator.gameObject.activeInHierarchy)
            {
                KeepVisualPlanted();
                return;
            }

            animator.Play(stateName, 0, 0f);
            animator.Update(0f);
            KeepVisualPlanted();
        }

        private Animator GetCharacterAnimator()
        {
            if (characterVisual == null)
            {
                return null;
            }

            if (characterAnimator == null ||
                (characterAnimator.gameObject != characterVisual &&
                 !characterAnimator.transform.IsChildOf(
                     characterVisual.transform)))
            {
                characterAnimator =
                    characterVisual.GetComponent<Animator>();
                if (characterAnimator == null)
                {
                    characterAnimator =
                        characterVisual.GetComponentInChildren<Animator>(true);
                }
            }

            return characterAnimator;
        }

        private void StopClipPlayer()
        {
            if (characterVisual == null)
            {
                return;
            }

            if (clipPlayer == null ||
                clipPlayer.gameObject != characterVisual)
            {
                clipPlayer =
                    characterVisual.GetComponent<CharacterClipPlayer>();
            }

            if (clipPlayer != null)
            {
                clipPlayer.enabled = false;
            }
        }

        private void KeepVisualPlanted()
        {
            if (characterVisual == null)
            {
                return;
            }

            characterVisual.transform.localPosition = Vector3.zero;
            characterVisual.transform.localRotation = Quaternion.identity;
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
            currentOrder = default;
            responseTarget = null;
            responseTargetPlayerId = 0;
            rejectShooterPlayerId = 0;
            feedbackViewerPlayerId = 0;
            actionEndTime = 0f;
            HideFeedback();
            HideOrderDisplay();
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

            state = currentOrder.IsValid
                ? State.OrderAssigned
                : State.EnteringArena;
            HideFeedback();
            ChooseDestination();
        }

        public void AssignOrder()
        {
            if (state != State.Spawning &&
                state != State.WaitingForOrder &&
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
            if (!CanResolveOrder())
            {
                return;
            }

            state = State.Celebrating;
            ShowFeedback(true);
            HideOrderDisplay();
            BeginCelebration();
        }

        public void FailOrder()
        {
            if (!CanResolveOrder())
            {
                return;
            }

            state = State.OrderFailed;
            ShowFeedback(false);
        }

        public void RejectDelivery(int shooterPlayerId, bool disgusted)
        {
            if (!CanResolveOrder())
            {
                return;
            }

            rejectShooterPlayerId = shooterPlayerId;
            feedbackViewerPlayerId = shooterPlayerId;
            state = State.PanAttacking;
            ShowFeedback(false);
            ShowCurrentOrder();
            BeginPanAttack();
        }

        public void ShowHitEffect()
        {
            EnsureHitEffect();
            if (hitEffectRenderer == null)
            {
                return;
            }

            hitEffectRenderer.sprite = hitEffectSprite;
            hitEffectRenderer.enabled = hitEffectSprite != null;
            hitEffectRenderer.gameObject.SetActive(hitEffectSprite != null);
            hitEffectEndTime = Time.time + Mathf.Max(0.05f, hitEffectDuration);
            UpdateHitEffect();
            if (AudioController.Instance != null)
            {
                AudioController.Instance.PlayHitEffect();
            }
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
            ShowFeedback(false);
            ChooseResponseDestination();
        }

        public bool CanRespond(int playerId)
        {
            return state == State.RespondingToOtherPlayer &&
                   currentOrder.IsValid;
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
                feedbackViewerPlayerId = playerId;
                CompleteOrder();
            }
            else
            {
                RejectDelivery(playerId, false);
            }

            return true;
        }

        private bool CanResolveOrder()
        {
            return state == State.OrderAssigned ||
                   state == State.RespondingToOtherPlayer ||
                   state == State.WaitingForOrder ||
                   state == State.EnteringArena;
        }

        private void Update()
        {
            if (!isInitialized ||
                GameController.Instance == null ||
                !GameController.Instance.IsMatchActive)
            {
                return;
            }

            UpdateFeedback();
            UpdateHitEffect();
            KeepVisualPlanted();
            SnapToGround();

            if (state == State.Celebrating)
            {
                if (ActionFinished())
                {
                    HideFeedback();
                    PlayWalkAnimation();
                    BeginLeaving();
                }

                return;
            }

            if (state == State.PanAttacking)
            {
                FacePanAttackTarget();
                if (ActionFinished())
                {
                    HideFeedback();
                    PlayWalkAnimation();
                    BeginOrbitOtherPlayer();
                }

                return;
            }

            if (state == State.LeavingArena)
            {
                MoveTowardDestination();
                if (ReachedDestination())
                {
                    FinishLeaving();
                }

                return;
            }

            if (state == State.OrderCompleted ||
                state == State.OrderFailed)
            {
                MoveTowardDestination();
                return;
            }

            if (state == State.RespondingToOtherPlayer)
            {
                if (responseDeadline > 0f &&
                    Time.time >= responseDeadline &&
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

                UpdateOrbitDestination();
                MoveTowardDestination();
                return;
            }

            if (state == State.EnteringArena)
            {
                MoveTowardDestination();
                if (ReachedDestination())
                {
                    state = currentOrder.IsValid
                        ? State.OrderAssigned
                        : State.WaitingForOrder;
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

        private float CurrentMoveSpeed
        {
            get
            {
                float multiplier =
                    GameController.Instance == null
                        ? 1f
                        : GameController.Instance.WarmupCustomerSpeedMultiplier;
                return movementSpeed * multiplier;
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
                (CurrentMoveSpeed * Time.deltaTime);
            if (state != State.LeavingArena)
            {
                transform.position = ClampToCustomerArea(transform.position);
            }

            SnapToGround();
        }

        private void LateUpdate()
        {
            if (!isInitialized)
            {
                return;
            }

            KeepVisualPlanted();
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

        private void ShowFeedback(bool good)
        {
            EnsureFeedbackSprites();
            EnsureFeedbackEffect();
            Sprite[] sprites = good
                ? goodFeedbackSprites
                : badFeedbackSprites;
            if (feedbackRenderer == null ||
                sprites == null ||
                sprites.Length == 0)
            {
                return;
            }

            Sprite sprite =
                sprites[UnityEngine.Random.Range(0, sprites.Length)];
            feedbackRenderer.sprite = sprite;
            feedbackRenderer.enabled = sprite != null;
            feedbackEffect.SetActive(sprite != null);
            ApplyFeedbackScale(sprite);
        }

        private void ShowCurrentOrder()
        {
            if (!currentOrder.IsValid)
            {
                return;
            }

            OrderDisplay display =
                GetComponentInChildren<OrderDisplay>();
            if (display != null)
            {
                display.Show(currentOrder);
            }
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

        private void HideFeedback()
        {
            if (feedbackEffect != null)
            {
                feedbackEffect.SetActive(false);
            }
        }

        private void EnsureFeedbackEffect()
        {
            if (feedbackEffect != null)
            {
                return;
            }

            feedbackEffect = new GameObject("Customer Feedback");
            feedbackEffect.transform.SetParent(transform, false);
            feedbackEffect.transform.localPosition = feedbackOffset;
            feedbackRenderer =
                feedbackEffect.AddComponent<SpriteRenderer>();
            feedbackRenderer.sortingOrder = 26;
            feedbackEffect.SetActive(false);
        }

        private void UpdateFeedback()
        {
            if (feedbackEffect == null ||
                !feedbackEffect.activeSelf ||
                feedbackRenderer == null)
            {
                return;
            }

            feedbackPulse += Time.deltaTime * 6f;
            ApplyFeedbackScale(feedbackRenderer.sprite);
            feedbackEffect.transform.localPosition = feedbackOffset;

            Camera facingCamera = GetFeedbackCamera();
            if (facingCamera != null)
            {
                feedbackEffect.transform.rotation =
                    facingCamera.transform.rotation;
            }
        }

        private Camera GetFeedbackCamera()
        {
            if (GameController.Instance != null &&
                feedbackViewerPlayerId > 0)
            {
                Camera playerCamera = feedbackViewerPlayerId == 2
                    ? GameController.Instance.PlayerTwoCamera
                    : GameController.Instance.PlayerOneCamera;
                if (playerCamera != null)
                {
                    return playerCamera;
                }
            }

            return Camera.main;
        }

        private void ApplyFeedbackScale(Sprite sprite)
        {
            if (feedbackEffect == null)
            {
                return;
            }

            float pulse =
                1f + Mathf.Sin(feedbackPulse) * 0.12f;
            float size = Mathf.Max(0.05f, feedbackSize) * pulse;
            if (sprite == null)
            {
                feedbackEffect.transform.localScale = Vector3.one * size;
                return;
            }

            Vector2 spriteSize = sprite.bounds.size;
            float largest = Mathf.Max(spriteSize.x, spriteSize.y);
            float scale = largest <= 0.0001f
                ? size
                : size / largest;
            feedbackEffect.transform.localScale = Vector3.one * scale;
        }

        private void EnsureFeedbackSprites()
        {
            if (feedbackSheet == null)
            {
                return;
            }

            if (slicedFeedbackSheet == feedbackSheet &&
                goodFeedbackSprites != null &&
                badFeedbackSprites != null)
            {
                return;
            }

            slicedFeedbackSheet = feedbackSheet;
            goodFeedbackSprites = SliceFeedbackRow(feedbackSheet, 1);
            badFeedbackSprites = SliceFeedbackRow(feedbackSheet, 0);
        }

        private static Sprite[] SliceFeedbackRow(
            Texture2D sheet,
            int rowFromBottom)
        {
            const int columns = 4;
            const int rows = 2;
            float cellWidth = sheet.width / (float)columns;
            float cellHeight = sheet.height / (float)rows;
            Sprite[] sprites = new Sprite[columns];
            for (int column = 0; column < columns; column++)
            {
                sprites[column] = Sprite.Create(
                    sheet,
                    new Rect(
                        column * cellWidth,
                        rowFromBottom * cellHeight,
                        cellWidth,
                        cellHeight),
                    new Vector2(0.5f, 0.5f),
                    100f);
            }

            return sprites;
        }

        private bool ReachedDestination()
        {
            Vector3 delta = destination - transform.position;
            delta.y = 0f;
            return delta.sqrMagnitude <= arrivalDistance * arrivalDistance;
        }

        private void ChooseDestination()
        {
            Vector3 candidate = transform.position;
            Vector3 bestCandidate = candidate;
            float bestScore = float.MinValue;
            int attempts = 0;

            do
            {
                candidate = PickWanderPoint();
                float travel = Vector3.Distance(candidate, transform.position);
                float separation = GetNearestCustomerDistance(candidate);
                float score = travel + separation;
                if (score > bestScore)
                {
                    bestScore = score;
                    bestCandidate = candidate;
                }

                attempts++;
            }
            while ((Vector3.Distance(candidate, transform.position) <
                    minDestinationDistance ||
                    GetNearestCustomerDistance(candidate) < customerSeparation) &&
                   attempts < 24);

            destination = attempts >= 24 ? bestCandidate : candidate;
            nextDestinationTime = Time.time +
                UnityEngine.Random.Range(3f, 6f);
        }

        private void ChooseResponseDestination()
        {
            UpdateOrbitDestination();
        }

        private void UpdateOrbitDestination()
        {
            if (responseTarget == null)
            {
                return;
            }

            float radius = Mathf.Max(0.5f, orbitRadius);
            orbitAngle += (CurrentMoveSpeed / radius) * Time.deltaTime;
            Vector3 center = responseTarget.position;
            destination = ClampToCustomerArea(new Vector3(
                center.x + Mathf.Cos(orbitAngle) * radius,
                transform.position.y,
                center.z + Mathf.Sin(orbitAngle) * radius));
        }

        private Vector3 PickWanderPoint()
        {
            if (fieldMap != null &&
                fieldMap.TryGetRandomPoint(
                    fieldAreaScale,
                    wanderInnerScale,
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

        private float GetNearestCustomerDistance(Vector3 point)
        {
            if (customerSpawner == null)
            {
                return customerSeparation;
            }

            float nearest = float.MaxValue;
            foreach (CustomerController customer in customerSpawner.ActiveCustomers)
            {
                if (customer == null || customer == this)
                {
                    continue;
                }

                Vector3 delta = customer.Position - point;
                delta.y = 0f;
                nearest = Mathf.Min(nearest, delta.magnitude);
            }

            return nearest == float.MaxValue
                ? customerSeparation
                : nearest;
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

        private void BeginCelebration()
        {
            int danceIndex = PickDanceIndex();
            currentActionState = GetDanceStateName(danceIndex);
            PlayAnimatorState(currentActionState);
            AnimationClip danceClip = GetDanceClip(danceIndex);
            float duration = danceClip != null && danceClip.length > 0f
                ? danceClip.length
                : fallbackDanceDuration;
            actionEndTime = Time.time + duration;
        }

        private void FacePanAttackTarget()
        {
            if (panAttackLookTarget == null &&
                GameController.Instance != null)
            {
                PlayerController shooter =
                    GameController.Instance.GetPlayer(rejectShooterPlayerId);
                panAttackLookTarget =
                    shooter == null ? null : shooter.transform;
            }

            if (panAttackLookTarget == null)
            {
                return;
            }

            Vector3 direction =
                panAttackLookTarget.position - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude <= 0.0001f)
            {
                return;
            }

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                Quaternion.LookRotation(direction.normalized),
                turnSpeed * Time.deltaTime);
        }

        private void EnsureHitEffect()
        {
            if (hitEffectRenderer != null)
            {
                return;
            }

            GameObject effectObject = new GameObject("Hit Effect");
            effectObject.transform.SetParent(transform, false);
            effectObject.transform.localPosition = hitEffectOffset;
            hitEffectRenderer = effectObject.AddComponent<SpriteRenderer>();
            hitEffectRenderer.sortingOrder = 25;
            effectObject.SetActive(false);
        }

        private void UpdateHitEffect()
        {
            if (hitEffectRenderer == null)
            {
                return;
            }

            if (Time.time >= hitEffectEndTime ||
                hitEffectSprite == null)
            {
                hitEffectRenderer.gameObject.SetActive(false);
                return;
            }

            hitEffectRenderer.transform.localPosition = hitEffectOffset;
            hitEffectRenderer.sprite = hitEffectSprite;
            Vector2 spriteSize = hitEffectSprite.bounds.size;
            float largest = Mathf.Max(spriteSize.x, spriteSize.y);
            float scale = largest <= 0.0001f
                ? hitEffectSize
                : hitEffectSize / largest;
            hitEffectRenderer.transform.localScale = Vector3.one * scale;

            Camera facingCamera = Camera.main;
            if (GameController.Instance != null)
            {
                PlayerController playerOne = GameController.Instance.PlayerOne;
                if (playerOne != null)
                {
                    Camera playerCamera =
                        playerOne.GetComponentInChildren<Camera>();
                    if (playerCamera != null)
                    {
                        facingCamera = playerCamera;
                    }
                }
            }

            if (facingCamera != null)
            {
                hitEffectRenderer.transform.rotation =
                    facingCamera.transform.rotation;
            }
        }

        private void BeginPanAttack()
        {
            panAttackLookTarget = null;
            currentActionState = "Pan Attack";
            PlayAnimatorState(currentActionState);
            float duration =
                panAttackClip != null && panAttackClip.length > 0f
                    ? panAttackClip.length
                    : fallbackPanAttackDuration;
            actionEndTime = Time.time + duration;
        }

        private void BeginOrbitOtherPlayer()
        {
            PlayerController otherPlayer = GetOtherPlayer(rejectShooterPlayerId);
            if (otherPlayer == null || !currentOrder.IsValid)
            {
                BeginLeaving();
                return;
            }

            responseTarget = otherPlayer.transform;
            responseTargetPlayerId = otherPlayer.PlayerId;
            responseDeadline = 0f;
            responseTimedOut = false;
            Vector3 offset = transform.position - otherPlayer.transform.position;
            offset.y = 0f;
            orbitAngle = offset.sqrMagnitude > 0.0001f
                ? Mathf.Atan2(offset.z, offset.x)
                : 0f;
            state = State.RespondingToOtherPlayer;
            ShowCurrentOrder();
            UpdateOrbitDestination();
        }

        private PlayerController GetOtherPlayer(int shooterPlayerId)
        {
            if (GameController.Instance == null)
            {
                return null;
            }

            int otherPlayerId = shooterPlayerId == 1 ? 2 : 1;
            return GameController.Instance.GetPlayer(otherPlayerId);
        }

        private int PickDanceIndex()
        {
            if (danceClips == null || danceClips.Length == 0)
            {
                return 0;
            }

            int validCount = 0;
            for (int i = 0; i < danceClips.Length; i++)
            {
                if (danceClips[i] != null)
                {
                    validCount++;
                }
            }

            if (validCount == 0)
            {
                return 0;
            }

            int pick = UnityEngine.Random.Range(0, validCount);
            for (int i = 0; i < danceClips.Length; i++)
            {
                if (danceClips[i] == null)
                {
                    continue;
                }

                if (pick == 0)
                {
                    return i;
                }

                pick--;
            }

            return 0;
        }

        private AnimationClip GetDanceClip(int danceIndex)
        {
            if (danceClips == null ||
                danceIndex < 0 ||
                danceIndex >= danceClips.Length)
            {
                return null;
            }

            return danceClips[danceIndex];
        }

        private static string GetDanceStateName(int danceIndex)
        {
            return danceIndex <= 0
                ? "Dance"
                : "Dance " + (danceIndex + 1);
        }

        private bool ActionFinished()
        {
            Animator animator = GetCharacterAnimator();
            if (animator != null &&
                !string.IsNullOrEmpty(currentActionState))
            {
                AnimatorStateInfo info =
                    animator.GetCurrentAnimatorStateInfo(0);
                if (info.IsName(currentActionState) &&
                    info.normalizedTime >= 0.99f &&
                    !animator.IsInTransition(0))
                {
                    return true;
                }
            }

            return Time.time >= actionEndTime;
        }

        private void BeginLeaving()
        {
            state = State.LeavingArena;
            HideFeedback();
            HideOrderDisplay();
            destination = new Vector3(
                transform.position.x,
                transform.position.y,
                arenaMin.y - 2f);
            nextDestinationTime = 0f;
        }

        private void FinishLeaving()
        {
            LeavingArena?.Invoke(this);
            if (this != null && isActiveAndEnabled)
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            LeavingArena?.Invoke(this);
        }
    }
}
