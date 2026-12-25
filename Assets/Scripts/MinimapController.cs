using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class MinimapController : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float height = 14f;
        [SerializeField] private float orthographicSize = 6f;

        private Camera minimapCamera;

        public void Configure(
            Transform playerTarget,
            Camera camera,
            Rect viewport)
        {
            target = playerTarget;
            minimapCamera = camera;
            minimapCamera.rect = viewport;
            minimapCamera.depth = 2f;
            minimapCamera.clearFlags = CameraClearFlags.SolidColor;
            minimapCamera.backgroundColor = Color.black;
            minimapCamera.orthographic = true;
            minimapCamera.orthographicSize = orthographicSize;
            minimapCamera.cullingMask = ~0;
        }

        private void Awake()
        {
            minimapCamera = GetComponent<Camera>();
        }

        private void LateUpdate()
        {
            if (target == null ||
                minimapCamera == null)
            {
                return;
            }

            transform.position =
                target.position + Vector3.up * height;
            transform.rotation =
                Quaternion.Euler(90f, 0f, 0f);
            minimapCamera.orthographicSize =
                orthographicSize;
        }
    }
}
