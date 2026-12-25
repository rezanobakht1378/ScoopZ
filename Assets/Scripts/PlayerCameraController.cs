using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class PlayerCameraController : MonoBehaviour
    {
        [SerializeField] private float fieldOfView = 60f;
        [SerializeField] private Vector3 eyePosition = new Vector3(0f, 1.6f, 0f);
        [SerializeField] private PlayerInputHandler inputHandler;
        [SerializeField] private float rotationSpeed = 90f;

        private Camera playerCamera;

        public Camera PlayerCamera => playerCamera;

        public void Configure(float cameraFieldOfView, Vector3 cameraEyePosition)
        {
            fieldOfView = cameraFieldOfView;
            eyePosition = cameraEyePosition;
            ApplyConfiguration();
        }

        public void Configure(
            float cameraFieldOfView,
            Vector3 cameraEyePosition,
            PlayerInputHandler handler,
            float yawSpeed)
        {
            fieldOfView = cameraFieldOfView;
            eyePosition = cameraEyePosition;
            inputHandler = handler;
            rotationSpeed = yawSpeed;
            ApplyConfiguration();
        }

        private void Awake()
        {
            playerCamera = GetComponent<Camera>();
            if (inputHandler == null &&
                transform.parent != null)
            {
                inputHandler =
                    transform.parent.GetComponent<PlayerInputHandler>();
            }

            ApplyConfiguration();
        }

        private void Update()
        {
            if (inputHandler == null ||
                transform.parent == null)
            {
                return;
            }

            inputHandler.ReadInput();
            transform.parent.Rotate(
                Vector3.up,
                inputHandler.RotationAxis *
                rotationSpeed *
                Time.deltaTime);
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
