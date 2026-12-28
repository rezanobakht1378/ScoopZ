using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class CharacterClipPlayer : MonoBehaviour
    {
        [SerializeField] private AnimationClip clip;

        private PlayableGraph graph;
        private AnimationClipPlayable playable;
        private Animator animator;
        private bool loop = true;

        public AnimationClip CurrentClip => clip;
        public bool IsFinished
        {
            get
            {
                if (loop ||
                    clip == null ||
                    clip.length <= 0f ||
                    !playable.IsValid())
                {
                    return false;
                }

                return playable.GetTime() >= clip.length;
            }
        }

        public void Play(AnimationClip animationClip)
        {
            Play(animationClip, true);
        }

        public void Play(AnimationClip animationClip, bool shouldLoop)
        {
            clip = animationClip;
            loop = shouldLoop;
            PlayCurrentClip();
        }

        public void PlayController(RuntimeAnimatorController controller)
        {
            StopGraph();
            clip = null;
            loop = true;
            animator = FindAnimator();
            if (animator == null)
            {
                return;
            }

            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.enabled = controller != null;
            if (controller != null)
            {
                animator.Rebind();
                animator.Update(0f);
            }
        }

        private void OnEnable()
        {
            if (clip != null)
            {
                PlayCurrentClip();
            }
        }

        private void OnDisable()
        {
            StopGraph();
        }

        private void OnDestroy()
        {
            StopGraph();
        }

        private void Update()
        {
            if (!graph.IsValid() ||
                clip == null ||
                clip.length <= 0f ||
                !playable.IsValid())
            {
                return;
            }

            double time = playable.GetTime();
            if (time < clip.length)
            {
                return;
            }

            if (loop)
            {
                playable.SetTime(time % clip.length);
                return;
            }

            playable.SetTime(clip.length);
        }

        private void PlayCurrentClip()
        {
            StopGraph();
            if (clip == null)
            {
                return;
            }

            animator = FindAnimator();
            if (animator == null)
            {
                return;
            }

            animator.runtimeAnimatorController = null;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create(name + " Clip");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            AnimationPlayableOutput output =
                AnimationPlayableOutput.Create(graph, "Clip", animator);
            playable = AnimationClipPlayable.Create(graph, clip);
            playable.SetApplyFootIK(true);
            playable.SetDuration(double.MaxValue);
            output.SetSourcePlayable(playable);
            graph.Play();
        }

        private Animator FindAnimator()
        {
            Animator found = GetComponent<Animator>();
            if (found == null)
            {
                found = GetComponentInChildren<Animator>();
            }

            return found;
        }

        private void StopGraph()
        {
            if (graph.IsValid())
            {
                graph.Destroy();
            }
        }
    }
}
