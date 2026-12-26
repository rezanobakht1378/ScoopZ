using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(SphereCollider))]
    public sealed class ProjectileController : MonoBehaviour
    {
        [SerializeField] private Rigidbody projectileRigidbody;

        private IceCreamRecipe recipe;
        private int playerId;
        private DeliveryHandler deliveryHandler;
        private IngredientDefinition rawIngredient;
        private bool resolved;

        public void Initialize(
            IceCreamRecipe projectileRecipe,
            int shootingPlayerId,
            DeliveryHandler handler,
            float speed,
            float lifetime,
            Vector3 direction,
            IngredientDefinition projectileRawIngredient = null)
        {
            recipe = projectileRecipe;
            playerId = shootingPlayerId;
            deliveryHandler = handler;
            rawIngredient = projectileRawIngredient;
            resolved = false;

            if (projectileRigidbody == null)
            {
                projectileRigidbody = GetComponent<Rigidbody>();
            }

            projectileRigidbody.useGravity = false;
            projectileRigidbody.linearVelocity =
                direction.normalized * speed;
            Destroy(gameObject, lifetime);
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

            CustomerController customer =
                other.GetComponentInParent<CustomerController>();
            if (customer != null)
            {
                resolved = true;
                if (deliveryHandler != null)
                {
                    deliveryHandler.TryResolve(
                        customer,
                        recipe,
                        playerId);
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
            targetPlayer.ApplyHitDebuff(4f);
            PlayerInventory targetInventory =
                targetPlayer.GetComponent<PlayerInventory>();
            if (rawIngredient != null &&
                targetInventory != null)
            {
                targetInventory.ReplaceWith(rawIngredient);
            }
            Destroy(gameObject);
        }
    }
}
