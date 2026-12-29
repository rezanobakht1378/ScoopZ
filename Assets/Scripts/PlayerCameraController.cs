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
        [SerializeField] private float yawSpeed = 90f;
        [SerializeField] private float pitchSpeed = 90f;
        [SerializeField] private float maxLookUp = 60f;
        [SerializeField] private float maxLookDown = 60f;

        private Camera playerCamera;
        private float pitchDegrees;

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
            float lookYawSpeed,
            float lookPitchSpeed,
            float lookUpLimit,
            float lookDownLimit)
        {
            fieldOfView = cameraFieldOfView;
            eyePosition = cameraEyePosition;
            inputHandler = handler;
            ApplyLookSettings(
                lookYawSpeed,
                lookPitchSpeed,
                lookUpLimit,
                lookDownLimit);
            ApplyConfiguration();
        }

        public void ApplyLookSettings(
            float lookYawSpeed,
            float lookPitchSpeed,
            float lookUpLimit,
            float lookDownLimit)
        {
            yawSpeed = Mathf.Max(0f, lookYawSpeed);
            pitchSpeed = Mathf.Max(0f, lookPitchSpeed);
            maxLookUp = Mathf.Max(0f, lookUpLimit);
            maxLookDown = Mathf.Max(0f, lookDownLimit);
            pitchDegrees = ClampPitch(pitchDegrees);
            ApplyPitch();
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
                transform.parent == null ||
                GameController.Instance == null ||
                !GameController.Instance.IsMatchActive)
            {
                return;
            }

            inputHandler.ReadInput();
            transform.parent.Rotate(
                Vector3.up,
                inputHandler.Look.x *
                yawSpeed *
                Time.deltaTime);
            pitchDegrees = ClampPitch(
                pitchDegrees +
                inputHandler.Look.y *
                pitchSpeed *
                Time.deltaTime);
            ApplyPitch();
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
            ApplyPitch();
            playerCamera.fieldOfView = fieldOfView;
        }

        private void ApplyPitch()
        {
            transform.localRotation =
                Quaternion.Euler(-pitchDegrees, 0f, 0f);
        }

        private float ClampPitch(float pitch)
        {
            return Mathf.Clamp(pitch, -maxLookDown, maxLookUp);
        }
    }
}
