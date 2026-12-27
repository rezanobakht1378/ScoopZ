using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class HudIconMotion : MonoBehaviour
    {
        [SerializeField] private float bobAmplitude = 6f;
        [SerializeField] private float bobSpeed = 3.2f;
        [SerializeField] private float scaleAmplitude = 0.08f;
        [SerializeField] private float scaleSpeed = 3.2f;

        private RectTransform rectTransform;
        private Vector2 restPosition;
        private Vector3 restScale;
        private bool capturedRest;
        private bool playing;
        private float popTimer;
        [SerializeField] private float popDuration = 0.28f;
        [SerializeField] private float popHeight = 18f;

        public void SetPlaying(bool shouldPlay)
        {
            CaptureRest();
            playing = shouldPlay;
            if (!playing)
            {
                RestoreRest();
            }
        }

        public void PlayPop()
        {
            CaptureRest();
            popTimer = Mathf.Max(0.05f, popDuration);
        }

        private void Awake()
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

            if (popTimer > 0f)
            {
                popTimer = Mathf.Max(0f, popTimer - Time.deltaTime);
                float duration = Mathf.Max(0.05f, popDuration);
                float t = 1f - popTimer / duration;
                float jump = Mathf.Sin(t * Mathf.PI) * popHeight;
                rectTransform.anchoredPosition =
                    restPosition + new Vector2(0f, jump);
                if (popTimer <= 0f && !playing)
                {
                    RestoreRest();
                }

                return;
            }

            if (!playing)
            {
                return;
            }

            float bob =
                Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
            float scale =
                1f + Mathf.Sin(Time.time * scaleSpeed) * scaleAmplitude;
            rectTransform.anchoredPosition =
                restPosition + new Vector2(0f, bob);
            rectTransform.localScale = restScale * scale;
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
            restScale = rectTransform.localScale;
            capturedRest = true;
        }

        private void RestoreRest()
        {
            if (!capturedRest || rectTransform == null)
            {
                return;
            }

            rectTransform.anchoredPosition = restPosition;
            rectTransform.localScale = restScale;
        }
    }
}
