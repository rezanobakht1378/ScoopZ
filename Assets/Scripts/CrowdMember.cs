using ithappy.Creative_Characters_FREE.Controller;
using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class CrowdMember : MonoBehaviour
    {
        [SerializeField] private AnimationClip crowdClip;
        [SerializeField] private AnimationClip[] crowdClips;
        [SerializeField] private ArenaGround arenaGround;
        [SerializeField] private Transform lookTarget;
        [SerializeField] private float minSwitchTime = 3f;
        [SerializeField] private float maxSwitchTime = 7f;

        private CharacterClipPlayer clipPlayer;
        private float nextSwitchTime;

        private void Start()
        {
            PrepareCharacter();
            SnapToGround();
            FaceField();
            PlayRandomCrowdClip();
        }

        private void Update()
        {
            if (Time.time < nextSwitchTime)
            {
                return;
            }

            PlayRandomCrowdClip();
        }

        private void PrepareCharacter()
        {
            MovePlayerInput[] inputs =
                GetComponentsInChildren<MovePlayerInput>(true);
            for (int i = 0; i < inputs.Length; i++)
            {
                inputs[i].enabled = false;
            }

            CharacterController[] controllers =
                GetComponentsInChildren<CharacterController>(true);
            for (int i = 0; i < controllers.Length; i++)
            {
                controllers[i].enabled = false;
            }

            Animator[] animators = GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < animators.Length; i++)
            {
                animators[i].runtimeAnimatorController = null;
                animators[i].applyRootMotion = false;
            }
        }

        private void SnapToGround()
        {
            if (arenaGround == null)
            {
                return;
            }

            transform.position = arenaGround.SnapToGround(
                transform.position,
                0f);
        }

        private void FaceField()
        {
            Vector3 target = lookTarget == null
                ? Vector3.zero
                : lookTarget.position;
            Vector3 direction = target - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude <= 0.001f)
            {
                return;
            }

            transform.rotation = Quaternion.LookRotation(direction);
        }

        private void PlayRandomCrowdClip()
        {
            AnimationClip clip = PickCrowdClip();
            if (clip == null)
            {
                nextSwitchTime = Time.time + maxSwitchTime;
                return;
            }

            if (clipPlayer == null)
            {
                clipPlayer = GetComponent<CharacterClipPlayer>();
                if (clipPlayer == null)
                {
                    clipPlayer = gameObject.AddComponent<CharacterClipPlayer>();
                }
            }

            clipPlayer.Play(clip);
            float minTime = Mathf.Max(0.5f, minSwitchTime);
            float maxTime = Mathf.Max(minTime, maxSwitchTime);
            nextSwitchTime = Time.time + Random.Range(minTime, maxTime);
        }

        private AnimationClip PickCrowdClip()
        {
            if (crowdClips != null && crowdClips.Length > 0)
            {
                int validCount = 0;
                for (int i = 0; i < crowdClips.Length; i++)
                {
                    if (crowdClips[i] != null)
                    {
                        validCount++;
                    }
                }

                if (validCount > 0)
                {
                    int pick = Random.Range(0, validCount);
                    for (int i = 0; i < crowdClips.Length; i++)
                    {
                        if (crowdClips[i] == null)
                        {
                            continue;
                        }

                        if (pick == 0)
                        {
                            return crowdClips[i];
                        }

                        pick--;
                    }
                }
            }

            return crowdClip;
        }
    }
}
