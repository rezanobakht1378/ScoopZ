using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class ArenaGround : MonoBehaviour
    {
        [SerializeField] private Collider groundCollider;

        private void Awake()
        {
            if (groundCollider == null)
            {
                groundCollider = GetComponent<Collider>();
            }
        }

        public bool TryGetHeight(
            Vector3 worldPosition,
            out float height)
        {
            height = worldPosition.y;
            if (groundCollider == null)
            {
                groundCollider = GetComponent<Collider>();
            }

            if (groundCollider == null)
            {
                return false;
            }

            Bounds bounds = groundCollider.bounds;
            float startY = Mathf.Max(
                bounds.max.y + 8f,
                worldPosition.y + 24f);
            Ray ray = new Ray(
                new Vector3(
                    worldPosition.x,
                    startY,
                    worldPosition.z),
                Vector3.down);
            if (groundCollider.Raycast(
                    ray,
                    out RaycastHit hit,
                    startY - bounds.min.y + 8f))
            {
                height = hit.point.y;
                return true;
            }

            height = bounds.max.y;
            return true;
        }

        public float GetHeightOrDefault(
            Vector3 worldPosition,
            float fallback)
        {
            return TryGetHeight(worldPosition, out float height)
                ? height
                : fallback;
        }

        public Vector3 SnapToGround(
            Vector3 worldPosition,
            float heightOffset)
        {
            if (TryGetHeight(worldPosition, out float height))
            {
                worldPosition.y = height + heightOffset;
            }

            return worldPosition;
        }
    }
}
