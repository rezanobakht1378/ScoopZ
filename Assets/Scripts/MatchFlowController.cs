using System.Collections;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Timeline;
using UnityEngine.UI;

namespace ScoopZ
{
    [DefaultExecutionOrder(-90)]
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class MatchFlowController : MonoBehaviour
    {
        [SerializeField] private GameObject menuCanvas;
        [SerializeField] private CanvasGroup menuCanvasGroup;
        [SerializeField] private GameObject hudCanvas;
        [SerializeField] private CanvasGroup hudCanvasGroup;
        [SerializeField] private GameObject playerOne;
        [SerializeField] private GameObject playerTwo;
        [SerializeField] private Button playButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private Camera directedCamera;
        [SerializeField] private PlayableDirector directedDirector;
        [SerializeField] private Animator directedAnimator;
        [SerializeField] private Camera playerOneCamera;
        [SerializeField] private Camera playerTwoCamera;
        [SerializeField] private Animator playerOneCameraAnimator;
        [SerializeField] private Animator playerTwoCameraAnimator;
        [SerializeField] private PlayableDirector playerOneCameraDirector;
        [SerializeField] private PlayerCameraController playerOneLook;
        [SerializeField] private PlayerCameraController playerTwoLook;
        [SerializeField] private SplitScreenManager splitScreenManager;
        [SerializeField] private Volume postProcessVolume;
        [SerializeField] private MatchTimer matchTimer;
        [SerializeField] private float hudFadeDuration = 0.6f;
        [SerializeField] private float menuFadeDuration = 0.45f;
        [SerializeField] private float directedCameraDisableLeadSeconds = 0.05f;
        [SerializeField] private float finaleStartSeconds = 60f;

        private Vector3 playerOneCameraLocalPosition;
        private Quaternion playerOneCameraLocalRotation;
        private Vector3 playerTwoCameraLocalPosition;
        private Quaternion playerTwoCameraLocalRotation;
        private ColorAdjustments colorAdjustments;
        private Vignette vignette;
        private Color baseColorFilter = Color.white;
        private Color baseVignetteColor = Color.black;
        private float baseVignetteIntensity = 0.22f;
        private bool introRunning;
        private bool matchStarted;
        private bool timelinePreviewActive;

        private void Awake()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            CacheCameraTransforms();
            CachePostProcessing();
            PrepareMenuState();
            BindButtons();
        }

        private void Start()
        {
            if (AudioController.Instance != null)
            {
                AudioController.Instance.PlayMenuBackground();
            }
        }

        private void Update()
        {
            UpdateTimelineCameraPlayback();
            if (!Application.isPlaying)
            {
                return;
            }

            UpdateFinaleLook();
        }

        public void Play()
        {
            if (introRunning || matchStarted)
            {
                return;
            }

            StartCoroutine(PlayIntro());
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void BindButtons()
        {
            if (playButton != null)
            {
                playButton.onClick.AddListener(Play);
            }

            if (quitButton != null)
            {
                quitButton.onClick.AddListener(Quit);
            }
        }

        private void CacheCameraTransforms()
        {
            if (playerOneCamera != null)
            {
                playerOneCameraLocalPosition =
                    playerOneCamera.transform.localPosition;
                playerOneCameraLocalRotation =
                    playerOneCamera.transform.localRotation;
            }

            if (playerTwoCamera != null)
            {
                playerTwoCameraLocalPosition =
                    playerTwoCamera.transform.localPosition;
                playerTwoCameraLocalRotation =
                    playerTwoCamera.transform.localRotation;
            }
        }

        private void CachePostProcessing()
        {
            VolumeProfile profile =
                postProcessVolume == null
                    ? null
                    : postProcessVolume.profile;
            if (profile == null)
            {
                return;
            }

            if (profile.TryGet(out colorAdjustments) &&
                colorAdjustments != null)
            {
                baseColorFilter = colorAdjustments.colorFilter.value;
            }

            if (profile.TryGet(out vignette) && vignette != null)
            {
                baseVignetteColor = vignette.color.value;
                baseVignetteIntensity = vignette.intensity.value;
            }
        }

        private void PrepareMenuState()
        {
            introRunning = false;
            matchStarted = false;

            if (menuCanvas != null)
            {
                menuCanvas.SetActive(true);
            }

            RestoreMenuCanvasGroup();

            if (AudioController.Instance != null)
            {
                AudioController.Instance.PlayMenuBackground();
            }

            StopDirector(directedDirector);
            StopDirector(playerOneCameraDirector);
            SetDirectorEnabled(directedDirector, false);
            SetAnimatorEnabled(directedAnimator, false);
            SetAnimatorEnabled(playerOneCameraAnimator, false);
            SetAnimatorEnabled(playerTwoCameraAnimator, false);
            SetLookEnabled(playerOneLook, false);
            SetLookEnabled(playerTwoLook, false);

            if (playerOneCamera != null)
            {
                playerOneCamera.gameObject.SetActive(false);
            }

            if (playerTwoCamera != null)
            {
                playerTwoCamera.gameObject.SetActive(false);
            }

            SetGameplayActorsActive(false);

            if (directedCamera != null)
            {
                directedCamera.gameObject.SetActive(true);
                directedCamera.enabled = true;
                directedCamera.rect = new Rect(0f, 0f, 1f, 1f);
                directedCamera.depth = 10f;
                UniversalAdditionalCameraData cameraData =
                    directedCamera.GetUniversalAdditionalCameraData();
                cameraData.renderPostProcessing = true;
            }
        }

        private IEnumerator PlayIntro()
        {
            introRunning = true;
            yield return FadeOutMenu();
            if (menuCanvas != null)
            {
                menuCanvas.SetActive(false);
            }

            yield return PlayDirectedCamera();
            RestorePlayerCameras();
            SetGameplayActorsActive(true);
            yield return FadeInHud();
            BeginMatch();
            introRunning = false;
        }

        private IEnumerator PlayDirectedCamera()
        {
            if (directedCamera != null)
            {
                directedCamera.gameObject.SetActive(true);
                directedCamera.enabled = true;
            }

            PreparePlayerCamerasForTimeline();

            if (AudioController.Instance != null)
            {
                AudioController.Instance.StopMenuBackground();
            }

            if (directedDirector == null)
            {
                yield break;
            }

            SetDirectorEnabled(directedDirector, true);
            SetAnimatorEnabled(directedAnimator, true);
            directedDirector.time = 0d;
            directedDirector.Play();
            while (directedDirector.state == PlayState.Playing &&
                   directedDirector.time < directedDirector.duration - 0.01d)
            {
                yield return null;
            }

            directedDirector.Stop();
            SetDirectorEnabled(directedDirector, false);
            SetAnimatorEnabled(directedAnimator, false);

            SetDirectedCameraEnabled(false);
            if (directedCamera != null)
            {
                directedCamera.gameObject.SetActive(false);
            }
        }

        private void PreparePlayerCamerasForTimeline()
        {
            EnablePlayerCamera(playerOneCamera, playerOneCameraAnimator);
            EnablePlayerCamera(playerTwoCamera, playerTwoCameraAnimator);
            if (splitScreenManager != null)
            {
                splitScreenManager.Configure();
            }
        }

        private void UpdateTimelineCameraPlayback()
        {
            bool timelinePlaying =
                directedDirector != null &&
                directedDirector.state == PlayState.Playing;
            if (!timelinePlaying)
            {
                if (!Application.isPlaying && timelinePreviewActive)
                {
                    SetDirectedCameraEnabled(true);
                }

                timelinePreviewActive = false;
                return;
            }

            if (directedCamera != null)
            {
                directedCamera.gameObject.SetActive(true);
            }

            PreparePlayerCamerasForTimeline();
            bool playerCameraClipsActive = ArePlayerCameraClipsActive();
            bool disableDirectedCamera =
                playerCameraClipsActive ||
                IsPlayerCameraClipStartingSoon();
            SetDirectedCameraEnabled(!disableDirectedCamera);
            timelinePreviewActive = disableDirectedCamera;
        }

        private void SetDirectedCameraEnabled(bool enabled)
        {
            if (directedCamera != null)
            {
                directedCamera.enabled = enabled;
            }
        }

        private bool ArePlayerCameraClipsActive()
        {
            TimelineAsset timeline =
                directedDirector.playableAsset as TimelineAsset;
            if (timeline == null)
            {
                return false;
            }

            double time = directedDirector.time;
            foreach (TrackAsset track in timeline.GetOutputTracks())
            {
                AnimationTrack animationTrack = track as AnimationTrack;
                if (animationTrack == null)
                {
                    continue;
                }

                Object binding = directedDirector.GetGenericBinding(track);
                if (binding != playerOneCameraAnimator &&
                    binding != playerTwoCameraAnimator)
                {
                    continue;
                }

                foreach (TimelineClip clip in track.GetClips())
                {
                    if (time >= clip.start &&
                        time < clip.start + clip.duration)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private bool IsPlayerCameraClipStartingSoon()
        {
            TimelineAsset timeline =
                directedDirector.playableAsset as TimelineAsset;
            if (timeline == null)
            {
                return false;
            }

            double time = directedDirector.time;
            double lead = Mathf.Max(0f, directedCameraDisableLeadSeconds);
            foreach (TrackAsset track in timeline.GetOutputTracks())
            {
                AnimationTrack animationTrack = track as AnimationTrack;
                if (animationTrack == null)
                {
                    continue;
                }

                Object binding = directedDirector.GetGenericBinding(track);
                if (binding != playerOneCameraAnimator &&
                    binding != playerTwoCameraAnimator)
                {
                    continue;
                }

                foreach (TimelineClip clip in track.GetClips())
                {
                    if (time >= clip.start - lead && time < clip.start)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private void RestorePlayerCameras()
        {
            SetAnimatorEnabled(playerOneCameraAnimator, false);
            SetAnimatorEnabled(playerTwoCameraAnimator, false);
            RestoreCamera(
                playerOneCamera,
                playerOneCameraLocalPosition,
                playerOneCameraLocalRotation);
            RestoreCamera(
                playerTwoCamera,
                playerTwoCameraLocalPosition,
                playerTwoCameraLocalRotation);
            SetLookEnabled(playerOneLook, true);
            SetLookEnabled(playerTwoLook, true);
        }

        private IEnumerator FadeOutMenu()
        {
            CanvasGroup group = ResolveMenuCanvasGroup();
            if (group == null)
            {
                yield break;
            }

            group.interactable = false;
            group.blocksRaycasts = false;
            float startAlpha = group.alpha;
            float duration = Mathf.Max(0.05f, menuFadeDuration);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(
                    startAlpha,
                    0f,
                    Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            group.alpha = 0f;
        }

        private CanvasGroup ResolveMenuCanvasGroup()
        {
            if (menuCanvasGroup != null)
            {
                return menuCanvasGroup;
            }

            if (menuCanvas == null)
            {
                return null;
            }

            return menuCanvas.GetComponent<CanvasGroup>();
        }

        private void RestoreMenuCanvasGroup()
        {
            CanvasGroup group = ResolveMenuCanvasGroup();
            if (group == null)
            {
                return;
            }

            group.alpha = 1f;
            group.interactable = true;
            group.blocksRaycasts = true;
        }

        private void SetGameplayActorsActive(bool active)
        {
            if (playerOne != null)
            {
                playerOne.SetActive(active);
            }

            if (playerTwo != null)
            {
                playerTwo.SetActive(active);
            }

            if (hudCanvas != null)
            {
                hudCanvas.SetActive(active);
            }
        }

        private IEnumerator FadeInHud()
        {
            if (hudCanvas != null)
            {
                hudCanvas.SetActive(true);
            }

            CanvasGroup group = hudCanvasGroup;
            if (group == null && hudCanvas != null)
            {
                group = hudCanvas.GetComponent<CanvasGroup>();
            }

            if (group == null)
            {
                yield break;
            }

            group.alpha = 0f;
            float duration = Mathf.Max(0.05f, hudFadeDuration);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                group.alpha = Mathf.Clamp01(elapsed / duration);
                yield return null;
            }

            group.alpha = 1f;
        }

        private void BeginMatch()
        {
            matchStarted = true;
            if (GameController.Instance != null)
            {
                GameController.Instance.StartMatch();
            }
        }

        private void UpdateFinaleLook()
        {
            if (!matchStarted ||
                GameController.Instance == null ||
                GameController.Instance.IsMatchActive == false)
            {
                return;
            }

            if (matchTimer == null ||
                matchTimer.CurrentSession != MatchTimer.SessionType.MainMatch)
            {
                ApplyFinaleBlend(0f);
                return;
            }

            float remaining = matchTimer.RemainingSeconds;
            float warmupStart = finaleStartSeconds;
            if (GameController.Instance != null)
            {
                warmupStart = GameController.Instance.WarmupStartSeconds;
            }

            float blend = remaining >= warmupStart
                ? 0f
                : 1f - Mathf.Clamp01(
                    remaining / Mathf.Max(0.01f, warmupStart));
            ApplyFinaleBlend(blend);
        }

        private void ApplyFinaleBlend(float blend)
        {
            if (colorAdjustments != null)
            {
                Color hotFilter = new Color(1f, 0.62f, 0.38f, 1f);
                colorAdjustments.colorFilter.Override(
                    Color.Lerp(baseColorFilter, hotFilter, blend));
            }

            if (vignette != null)
            {
                vignette.color.Override(
                    Color.Lerp(
                        baseVignetteColor,
                        new Color(0.55f, 0.08f, 0.02f, 1f),
                        blend));
                vignette.intensity.Override(
                    Mathf.Lerp(baseVignetteIntensity, 0.38f, blend));
            }
        }

        private static void EnablePlayerCamera(
            Camera camera,
            Animator animator)
        {
            if (camera != null)
            {
                camera.gameObject.SetActive(true);
            }

            if (animator != null)
            {
                animator.enabled = true;
            }
        }

        private static void RestoreCamera(
            Camera camera,
            Vector3 localPosition,
            Quaternion localRotation)
        {
            if (camera == null)
            {
                return;
            }

            camera.transform.localPosition = localPosition;
            camera.transform.localRotation = localRotation;
        }

        private static void StopDirector(PlayableDirector director)
        {
            if (director == null)
            {
                return;
            }

            director.Stop();
            director.time = 0d;
        }

        private static void SetAnimatorEnabled(
            Animator animator,
            bool enabled)
        {
            if (animator != null)
            {
                animator.enabled = enabled;
            }
        }

        private static void SetDirectorEnabled(
            PlayableDirector director,
            bool enabled)
        {
            if (director != null)
            {
                director.enabled = enabled;
            }
        }

        private static void SetLookEnabled(
            PlayerCameraController look,
            bool enabled)
        {
            if (look != null)
            {
                look.enabled = enabled;
            }
        }
    }
}
