using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class PlayerCameraController : MonoBehaviour
    {
        [SerializeField] private float fieldOfView = 60f;
        [SerializeField] private Vector3 eyePosition = new Vector3(0f, 1.6f, 0f);

        private Camera playerCamera;

        public Camera PlayerCamera => playerCamera;

        public void Configure(float cameraFieldOfView, Vector3 cameraEyePosition)
        {
            fieldOfView = cameraFieldOfView;
            eyePosition = cameraEyePosition;
            ApplyConfiguration();
        }

        private void Awake()
        {
            playerCamera = GetComponent<Camera>();
            ApplyConfiguration();
        }

        private void ApplyConfiguration()
        {
            if (playerCamera == null)
            {
                playerCamera = GetComponent<Camera>();
            }

            if (playerCamera == null)
            {
                return;
            }

            transform.localPosition = eyePosition;
            transform.localRotation = Quaternion.identity;
            playerCamera.fieldOfView = fieldOfView;
        }
    }
}
