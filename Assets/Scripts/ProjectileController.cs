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
        private bool resolved;

        public void Initialize(
            IceCreamRecipe projectileRecipe,
            int shootingPlayerId,
            DeliveryHandler handler,
            float speed,
            float lifetime,
            Vector3 direction)
        {
            recipe = projectileRecipe;
            playerId = shootingPlayerId;
            deliveryHandler = handler;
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
            if (customer == null)
            {
                return;
            }

            resolved = true;
            if (deliveryHandler != null)
            {
                deliveryHandler.TryResolve(
                    customer,
                    recipe,
                    playerId);
            }

            Destroy(gameObject);
        }
    }
}
