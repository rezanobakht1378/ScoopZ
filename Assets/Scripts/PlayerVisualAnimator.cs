using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class PlayerVisualAnimator : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private PlayerInputHandler inputHandler;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private float moveThreshold = 0.05f;

        public void Configure(
            Animator visualAnimator,
            PlayerInputHandler handler,
            PlayerController controller,
            RuntimeAnimatorController walkController)
        {
            animator = visualAnimator;
            inputHandler = handler;
            playerController = controller;
            if (animator == null)
            {
                return;
            }

            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (walkController != null)
            {
                animator.runtimeAnimatorController = walkController;
            }

            animator.enabled = animator.runtimeAnimatorController != null;
        }

        private void Awake()
        {
            if (animator == null)
            {
                animator = GetComponent<Animator>();
            }

            if (inputHandler == null)
            {
                inputHandler = GetComponentInParent<PlayerInputHandler>();
            }

            if (playerController == null)
            {
                playerController = GetComponentInParent<PlayerController>();
            }
        }

        private void Update()
        {
            if (animator == null)
            {
                return;
            }

            bool moving =
                inputHandler != null &&
                inputHandler.Movement.sqrMagnitude >
                moveThreshold * moveThreshold &&
                (playerController == null || !playerController.IsStunned);
            animator.speed = moving ? 1f : 0f;
        }
    }
}
