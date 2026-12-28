using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class OrderDisplayMotion : MonoBehaviour
    {
        [SerializeField] private float bobAmplitude = 0.08f;
        [SerializeField] private float bobSpeed = 1.6f;
        [SerializeField] private float rotateSpeed = 35f;

        private Vector3 restLocalPosition;
        private float bobTime;

        public void Configure(
            float amplitude,
            float speed,
            float yawSpeed)
        {
            bobAmplitude = amplitude;
            bobSpeed = speed;
            rotateSpeed = yawSpeed;
        }

        private void OnEnable()
        {
            restLocalPosition = transform.localPosition;
            bobTime = Random.Range(0f, Mathf.PI * 2f);
        }

        private void Update()
        {
            bobTime += Time.deltaTime * bobSpeed;
            Vector3 position = restLocalPosition;
            position.y += Mathf.Sin(bobTime) * bobAmplitude;
            transform.localPosition = position;
            transform.Rotate(0f, rotateSpeed * Time.deltaTime, 0f, Space.World);
        }
    }
}
