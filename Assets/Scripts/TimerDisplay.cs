using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class TimerDisplay : MonoBehaviour
    {
        [SerializeField] private MatchTimer matchTimer;
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private GameObject warmupIndicator;
        [SerializeField] private Texture2D warmupSheet;
        [SerializeField] private int warmupColumns = 4;
        [SerializeField] private int warmupRows = 4;
        [SerializeField] private float warmupFramesPerSecond = 12f;

        private bool warmupAnimationStarted;

        public void Configure(MatchTimer timer)
        {
            matchTimer = timer;
        }

        public void BindTimerText(TMP_Text text)
        {
            timerText = text;
        }

        private void Update()
        {
            if (matchTimer != null && timerText != null)
            {
                timerText.text = matchTimer.FormattedTime;
            }

            RefreshWarmupIndicator();
        }

        private void RefreshWarmupIndicator()
        {
            if (warmupIndicator == null)
            {
                return;
            }

            bool showWarmup =
                GameController.Instance != null &&
                GameController.Instance.IsWarmupActive;
            if (warmupIndicator.activeSelf != showWarmup)
            {
                warmupIndicator.SetActive(showWarmup);
                warmupAnimationStarted = false;
            }

            if (showWarmup && !warmupAnimationStarted)
            {
                PlayWarmupAnimation();
                warmupAnimationStarted = true;
            }
        }

        private void PlayWarmupAnimation()
        {
            SpriteSheetAnimator animator =
                warmupIndicator.GetComponent<SpriteSheetAnimator>();
            if (animator == null)
            {
                animator = warmupIndicator.AddComponent<SpriteSheetAnimator>();
            }

            RawImage image = warmupIndicator.GetComponent<RawImage>();
            if (image != null && warmupSheet != null)
            {
                image.texture = warmupSheet;
            }

            animator.enabled = true;
            animator.SetLoop(true);
            animator.SetKeyBlackBackground(false);
            animator.SetFramesPerSecond(warmupFramesPerSecond);
            if (warmupSheet != null)
            {
                animator.Configure(
                    warmupSheet,
                    warmupColumns,
                    warmupRows);
            }
        }
    }
}
