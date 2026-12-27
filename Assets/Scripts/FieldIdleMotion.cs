using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class FieldIdleMotion : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        [SerializeField] private float bobAmplitude = 0.15f;
        [SerializeField] private float bobFrequency = 0.7f;
        [SerializeField] private float rotationSpeed = 35f;

        private Vector3 visualRestLocalPosition;
        private Quaternion visualRestLocalRotation;
        private float bobTime;
        private float yawDegrees;

        private void Awake()
        {
            if (visual == null)
            {
                visual = transform;
            }

            visualRestLocalPosition = visual.localPosition;
            visualRestLocalRotation = visual.localRotation;
            bobTime = Random.Range(0f, Mathf.PI * 2f);
            yawDegrees = Random.Range(0f, 360f);
        }

        private void OnEnable()
        {
            ApplyPose();
        }

        private void OnDisable()
        {
            if (visual == null)
            {
                return;
            }

            visual.localPosition = visualRestLocalPosition;
            visual.localRotation = visualRestLocalRotation;
        }

        private void Update()
        {
            bobTime += Time.deltaTime * bobFrequency * Mathf.PI * 2f;
            yawDegrees += rotationSpeed * Time.deltaTime;
            ApplyPose();
        }

        private void ApplyPose()
        {
            if (visual == null)
            {
                return;
            }

            float bobOffset = Mathf.Sin(bobTime) * bobAmplitude;
            visual.localPosition =
                visualRestLocalPosition + Vector3.up * bobOffset;
            visual.localRotation =
                Quaternion.Euler(0f, yawDegrees, 0f) *
                visualRestLocalRotation;
        }
    }
}
