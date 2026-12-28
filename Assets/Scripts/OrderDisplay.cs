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
        [SerializeField] private float bobAmplitude = 0.08f;
        [SerializeField] private float bobSpeed = 1.6f;
        [SerializeField] private float rotateSpeed = 35f;

        private SpriteRenderer iconRenderer;
        private GameObject recipeVisual;

        public void Show(CustomerOrder order)
        {
            Hide();
            if (!order.IsValid)
            {
                return;
            }

            GameObject prefab =
                GameController.Instance == null
                    ? null
                    : GameController.Instance.GetRecipeDisplayPrefab(
                        order.Recipe);
            if (prefab != null)
            {
                ShowPrefab(prefab);
                return;
            }

            ShowSprite(order.Recipe.Icon);
        }

        public void Hide()
        {
            if (recipeVisual != null)
            {
                Destroy(recipeVisual);
                recipeVisual = null;
            }

            if (iconRenderer != null)
            {
                iconRenderer.enabled = false;
                iconRenderer.sprite = null;
            }
        }

        private void LateUpdate()
        {
            if (recipeVisual != null ||
                iconRenderer == null ||
                !iconRenderer.enabled)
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

        private void ShowPrefab(GameObject prefab)
        {
            recipeVisual = Instantiate(prefab, transform);
            recipeVisual.name = "Order Prefab";
            recipeVisual.transform.localPosition = displayOffset;
            recipeVisual.transform.localRotation = Quaternion.identity;
            OrderDisplayMotion motion =
                recipeVisual.GetComponent<OrderDisplayMotion>();
            if (motion == null)
            {
                motion = recipeVisual.AddComponent<OrderDisplayMotion>();
            }

            motion.Configure(bobAmplitude, bobSpeed, rotateSpeed);
        }

        private void ShowSprite(Sprite icon)
        {
            EnsureVisuals();
            if (icon == null)
            {
                iconRenderer.enabled = false;
                iconRenderer.sprite = null;
                return;
            }

            iconRenderer.sprite = icon;
            iconRenderer.enabled = true;
            FitIcon();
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
