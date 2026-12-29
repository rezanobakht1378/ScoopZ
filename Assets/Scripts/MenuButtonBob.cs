using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class MenuButtonBob : MonoBehaviour
    {
        [SerializeField] private float bobAmplitude = 10f;
        [SerializeField] private float bobSpeed = 2.1f;
        [SerializeField] private float phaseOffset;

        private RectTransform rectTransform;
        private Vector2 restPosition;
        private bool capturedRest;

        private void Awake()
        {
            CaptureRest();
        }

        private void OnEnable()
        {
            CaptureRest();
        }

        private void OnDisable()
        {
            RestoreRest();
        }

        private void Update()
        {
            if (rectTransform == null)
            {
                return;
            }

            float bob =
                Mathf.Sin((Time.unscaledTime * bobSpeed) + phaseOffset) *
                bobAmplitude;
            rectTransform.anchoredPosition =
                restPosition + new Vector2(0f, bob);
        }

        private void CaptureRest()
        {
            if (capturedRest)
            {
                return;
            }

            rectTransform = transform as RectTransform;
            if (rectTransform == null)
            {
                return;
            }

            restPosition = rectTransform.anchoredPosition;
            capturedRest = true;
        }

        private void RestoreRest()
        {
            if (!capturedRest || rectTransform == null)
            {
                return;
            }

            rectTransform.anchoredPosition = restPosition;
        }
    }
}
