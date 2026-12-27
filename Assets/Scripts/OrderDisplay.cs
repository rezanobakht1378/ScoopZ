using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class OrderDisplay : MonoBehaviour
    {
        [SerializeField] private Vector3 displayOffset =
            new Vector3(0f, 2.2f, 0f);
        [SerializeField] private float indicatorSize = 0.35f;
        [SerializeField] private float iconSize = 0.85f;

        private SpriteRenderer iconRenderer;

        public void Show(CustomerOrder order)
        {
            EnsureVisuals();

            if (!order.IsValid || order.Recipe.Icon == null)
            {
                iconRenderer.enabled = false;
                iconRenderer.sprite = null;
                return;
            }

            iconRenderer.sprite = order.Recipe.Icon;
            iconRenderer.enabled = true;
            FitIcon();
        }

        public void Hide()
        {
            if (iconRenderer != null)
            {
                iconRenderer.enabled = false;
                iconRenderer.sprite = null;
            }
        }

        private void LateUpdate()
        {
            if (iconRenderer == null || !iconRenderer.enabled)
            {
                return;
            }

            Camera camera = ResolveCamera();
            if (camera == null)
            {
                return;
            }

            Vector3 toCamera =
                camera.transform.position - iconRenderer.transform.position;
            toCamera.y = 0f;
            if (toCamera.sqrMagnitude <= 0.0001f)
            {
                return;
            }

            iconRenderer.transform.rotation =
                Quaternion.LookRotation(-toCamera.normalized, Vector3.up);
        }

        private void EnsureVisuals()
        {
            if (iconRenderer != null)
            {
                return;
            }

            Transform existing = transform.Find("Order Icon");
            GameObject iconObject =
                existing != null
                    ? existing.gameObject
                    : new GameObject("Order Icon");
            iconObject.transform.SetParent(transform, false);
            iconObject.transform.localPosition = displayOffset;
            iconRenderer = iconObject.GetComponent<SpriteRenderer>();
            if (iconRenderer == null)
            {
                iconRenderer = iconObject.AddComponent<SpriteRenderer>();
            }

            iconRenderer.enabled = false;
            _ = indicatorSize;
        }

        private void FitIcon()
        {
            if (iconRenderer.sprite == null)
            {
                return;
            }

            Vector2 spriteSize = iconRenderer.sprite.bounds.size;
            float largest = Mathf.Max(spriteSize.x, spriteSize.y);
            float scale = largest <= 0.0001f
                ? iconSize
                : iconSize / largest;
            iconRenderer.transform.localScale = Vector3.one * scale;
        }

        private Camera ResolveCamera()
        {
            if (GameController.Instance != null)
            {
                PlayerController playerOne =
                    GameController.Instance.PlayerOne;
                PlayerController playerTwo =
                    GameController.Instance.PlayerTwo;
                Camera first = playerOne == null
                    ? null
                    : playerOne.GetComponentInChildren<Camera>();
                Camera second = playerTwo == null
                    ? null
                    : playerTwo.GetComponentInChildren<Camera>();
                if (first != null && second != null)
                {
                    float firstDistance =
                        (first.transform.position - transform.position)
                        .sqrMagnitude;
                    float secondDistance =
                        (second.transform.position - transform.position)
                        .sqrMagnitude;
                    return firstDistance <= secondDistance
                        ? first
                        : second;
                }

                if (first != null)
                {
                    return first;
                }

                if (second != null)
                {
                    return second;
                }
            }

            return Camera.main;
        }
    }
}
