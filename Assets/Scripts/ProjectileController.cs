using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(SphereCollider))]
    public sealed class ProjectileController : MonoBehaviour
    {
        [SerializeField] private Rigidbody projectileRigidbody;
        [SerializeField] private float returnSpeed = 14f;
        [SerializeField] private float returnLifetime = 12f;
        [SerializeField] private float returnFollowHeight = 1.2f;

        private IceCreamRecipe recipe;
        private int playerId;
        private DeliveryHandler deliveryHandler;
        private PlayerHitHandler playerHitHandler;
        private IngredientDefinition rawIngredient;
        private bool resolved;
        private bool returning;
        private Transform followTarget;
        private float expireTime;

        public void Initialize(
            IceCreamRecipe projectileRecipe,
            int shootingPlayerId,
            DeliveryHandler handler,
            float speed,
            float lifetime,
            Vector3 direction,
            IngredientDefinition projectileRawIngredient = null,
            GameObject visualPrefab = null,
            float visualScale = 1f)
        {
            recipe = projectileRecipe;
            playerId = shootingPlayerId;
            deliveryHandler = handler;
            playerHitHandler =
                handler == null
                    ? null
                    : handler.GetComponent<PlayerHitHandler>();
            rawIngredient = projectileRawIngredient;
            resolved = false;
            returning = false;
            followTarget = null;
            expireTime = Time.time + Mathf.Max(0.1f, lifetime);

            if (projectileRigidbody == null)
            {
                projectileRigidbody = GetComponent<Rigidbody>();
            }

            projectileRigidbody.useGravity = false;
            projectileRigidbody.collisionDetectionMode =
                CollisionDetectionMode.ContinuousDynamic;
            projectileRigidbody.linearVelocity =
                direction.normalized * speed;
            AttachShotVisual(visualPrefab, visualScale);
        }

        public void BeginReturn(Transform target)
        {
            if (target == null)
            {
                Destroy(gameObject);
                return;
            }

            returning = true;
            resolved = false;
            followTarget = target;
            expireTime = Time.time + Mathf.Max(0.1f, returnLifetime);
            if (projectileRigidbody == null)
            {
                projectileRigidbody = GetComponent<Rigidbody>();
            }

            UpdateReturnMotion();
        }

        private void Update()
        {
            if (Time.time >= expireTime)
            {
                Destroy(gameObject);
                return;
            }

            if (returning)
            {
                UpdateReturnMotion();
            }
        }

        private void UpdateReturnMotion()
        {
            if (followTarget == null || projectileRigidbody == null)
            {
                return;
            }

            Vector3 targetPosition =
                followTarget.position + Vector3.up * returnFollowHeight;
            Vector3 direction = targetPosition - transform.position;
            if (direction.sqrMagnitude <= 0.0001f)
            {
                return;
            }

            Vector3 velocity = direction.normalized * returnSpeed;
            projectileRigidbody.linearVelocity = velocity;
            transform.rotation = Quaternion.LookRotation(direction.normalized);
        }

        private void AttachShotVisual(GameObject visualPrefab, float visualScale)
        {
            MeshRenderer sphereRenderer = GetComponent<MeshRenderer>();
            if (visualPrefab == null)
            {
                if (sphereRenderer != null)
                {
                    sphereRenderer.enabled = true;
                }

                return;
            }

            if (sphereRenderer != null)
            {
                sphereRenderer.enabled = false;
            }

            GameObject visual = Instantiate(visualPrefab, transform);
            visual.name = "Shot Visual";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale =
                visualPrefab.transform.localScale *
                Mathf.Max(0.05f, visualScale);
            StripShotVisual(visual);
        }

        private static void StripShotVisual(GameObject visual)
        {
            DestroyComponents(
                visual.GetComponentsInChildren<IngredientPickup>(true));
            DestroyComponents(
                visual.GetComponentsInChildren<FieldIdleMotion>(true));

            MonoBehaviour[] behaviours =
                visual.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] != null)
                {
                    DestroyImmediate(behaviours[i]);
                }
            }

            Collider[] colliders =
                visual.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                if (colliders[i] != null)
                {
                    DestroyImmediate(colliders[i]);
                }
            }

            Rigidbody[] bodies =
                visual.GetComponentsInChildren<Rigidbody>(true);
            for (int i = 0; i < bodies.Length; i++)
            {
                if (bodies[i] != null)
                {
                    DestroyImmediate(bodies[i]);
                }
            }

            Animator[] animators =
                visual.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < animators.Length; i++)
            {
                if (animators[i] != null)
                {
                    DestroyImmediate(animators[i]);
                }
            }
        }

        private static void DestroyComponents<T>(T[] components)
            where T : Component
        {
            if (components == null)
            {
                return;
            }

            for (int i = 0; i < components.Length; i++)
            {
                if (components[i] != null)
                {
                    DestroyImmediate(components[i]);
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            TryResolve(other);
        }

        private void OnCollisionEnter(Collision collision)
        {
            TryResolve(collision.collider);
        }

        private void TryResolve(Collider other)
        {
            if (resolved)
            {
                return;
            }

            if (returning)
            {
                TryResolveReturningHit(other);
                return;
            }

            CustomerController customer =
                other.GetComponentInParent<CustomerController>();
            if (customer != null)
            {
                resolved = true;
                if (recipe != null)
                {
                    bool resolvedDelivery = false;
                    DeliveryHandler.DeliveryResult result = default;
                    if (deliveryHandler != null)
                    {
                        resolvedDelivery = deliveryHandler.TryResolve(
                            customer,
                            recipe,
                            playerId,
                            out result);
                    }

                    Debug.Log(
                        $"Player {playerId} hit customer {customer.CustomerId} with {recipe.DisplayName}. Delivery resolved: {resolvedDelivery}.",
                        customer);

                    customer.ShowHitEffect();
                    if (resolvedDelivery && !result.IsCorrect)
                    {
                        PlayerController shooter =
                            GameController.Instance == null
                                ? null
                                : GameController.Instance.GetPlayer(playerId);
                        BeginReturn(
                            shooter == null
                                ? null
                                : shooter.transform);
                        return;
                    }
                }
                else if (rawIngredient != null)
                {
                    customer.ShowHitEffect();
                    DropIngredientNearCustomer(
                        customer,
                        rawIngredient);
                    Debug.Log(
                        $"Player {playerId} hit customer {customer.CustomerId} with {rawIngredient.DisplayName}. Ingredient dropped nearby.",
                        customer);
                }
                else
                {
                    customer.ShowHitEffect();
                }

                Destroy(gameObject);
                return;
            }

            PlayerController targetPlayer =
                other.GetComponentInParent<PlayerController>();
            if (targetPlayer == null ||
                targetPlayer.PlayerId == playerId)
            {
                return;
            }

            resolved = true;
            PlayerController shooterPlayer =
                GameController.Instance == null
                    ? null
                    : GameController.Instance.GetPlayer(playerId);
            if (playerHitHandler != null)
            {
                playerHitHandler.ResolveHit(
                    shooterPlayer,
                    targetPlayer,
                    recipe,
                    rawIngredient);
            }

            Destroy(gameObject);
        }

        private void TryResolveReturningHit(Collider other)
        {
            PlayerController targetPlayer =
                other.GetComponentInParent<PlayerController>();
            if (targetPlayer == null)
            {
                return;
            }

            resolved = true;
            float stunDuration =
                GameController.Instance == null
                    ? 5f
                    : GameController.Instance.IceCreamHitStunDuration;
            targetPlayer.ApplyIceCreamHit(recipe, stunDuration, true);
            if (AudioController.Instance != null)
            {
                AudioController.Instance.PlayHitByIceCream();
            }

            DropReturnedIceCream(targetPlayer);
            Destroy(gameObject);
        }

        private void DropReturnedIceCream(PlayerController targetPlayer)
        {
            if (recipe == null || targetPlayer == null)
            {
                return;
            }

            GameObject prefab =
                GameController.Instance == null
                    ? null
                    : GameController.Instance.GetRecipeDisplayPrefab(recipe);
            Vector3 position = targetPlayer.transform.position +
                targetPlayer.transform.forward * 1.4f;
            if (GameController.Instance != null &&
                GameController.Instance.Ground != null)
            {
                position = GameController.Instance.Ground.SnapToGround(
                    position,
                    0.6f);
            }

            if (prefab == null)
            {
                return;
            }

            GameObject dropped = Instantiate(
                prefab,
                position,
                Quaternion.identity);
            dropped.name = recipe.DisplayName;
            FullIceCreamPickup pickup =
                dropped.GetComponent<FullIceCreamPickup>();
            if (pickup == null)
            {
                pickup = dropped.AddComponent<FullIceCreamPickup>();
            }

            pickup.Configure(recipe);
        }

        private static void DropIngredientNearCustomer(
            CustomerController customer,
            IngredientDefinition ingredient)
        {
            IngredientSpawner spawner =
                GameController.Instance == null
                    ? null
                    : GameController.Instance.Ingredients;
            if (spawner == null || customer == null)
            {
                return;
            }

            spawner.DropNear(ingredient, customer.transform.position);
        }
    }
}
