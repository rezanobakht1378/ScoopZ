using UnityEngine;

namespace ScoopZ
{
    [DefaultExecutionOrder(-10)]
    [DisallowMultipleComponent]
    public sealed class PlayerIdentityIcon : MonoBehaviour
    {
        [SerializeField] private Camera facingCamera;
        [SerializeField] private SpriteRenderer iconRenderer;
        [SerializeField] private Sprite icon;

        public void Configure(Camera camera, Sprite playerIcon)
        {
            facingCamera = camera;
            if (playerIcon != null)
            {
                icon = playerIcon;
            }

            EnsureVisual();
        }

        private void Awake()
        {
            EnsureVisual();
        }

        private void LateUpdate()
        {
            EnsureVisual();
            FaceCameraPlane();
        }

        private void FaceCameraPlane()
        {
            if (facingCamera == null)
            {
                return;
            }

            transform.rotation = facingCamera.transform.rotation;
        }

        private void EnsureVisual()
        {
            if (iconRenderer == null)
            {
                iconRenderer = GetComponent<SpriteRenderer>();
            }

            if (iconRenderer == null)
            {
                iconRenderer = gameObject.AddComponent<SpriteRenderer>();
            }

            if (icon != null)
            {
                iconRenderer.sprite = icon;
            }

            iconRenderer.enabled = iconRenderer.sprite != null;
        }
    }
}
