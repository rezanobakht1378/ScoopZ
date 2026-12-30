using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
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
        [SerializeField] private GameObject skipPrompt;
        [SerializeField] private GameObject tutorialCanvas;
        [SerializeField] private GameObject controlsPanel;
        [SerializeField] private float timelineSkipSpeed = 3f;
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
        [SerializeField] private GameObject winShowRoot;
        [SerializeField] private Canvas winShowCanvas;
        [SerializeField] private Button playAgainButton;
        [SerializeField] private Animator playerOneWinAnimator;
        [SerializeField] private Animator playerTwoWinAnimator;
        [SerializeField] private RuntimeAnimatorController winShowVictoryController;
        [SerializeField] private RuntimeAnimatorController winShowDefeatController;
        [SerializeField] private GameObject winnerBanner;
        [SerializeField] private TMP_Text winnerPlayerText;
        [SerializeField] private WinShowStatsView winShowStatsView;
        [SerializeField] private string playerOneWonText = "Player 1 won";
        [SerializeField] private string playerTwoWonText = "Player 2 won";
        [SerializeField] private Sprite countdownThree;
        [SerializeField] private Sprite countdownTwo;
        [SerializeField] private Sprite countdownOne;
        [SerializeField] private Sprite countdownGo;
        [SerializeField] private float hudFadeDuration = 0.6f;
        [SerializeField] private float menuFadeDuration = 0.45f;
        [SerializeField] private float directedCameraDisableLeadSeconds = 0.05f;
        [SerializeField] private float finaleStartSeconds = 60f;
        [SerializeField] private float cameraLerpDuration = 1.4f;
        [SerializeField] private float countdownStepSeconds = 1f;
        [SerializeField] private float goFadeDuration = 0.12f;
        [SerializeField] private Vector2 countdownSize = new Vector2(280f, 320f);
        [SerializeField] private Vector2 countdownGoSize = new Vector2(560f, 640f);
        [SerializeField] private float goFadeEndScale = 1.6f;
        [SerializeField] private float winShowFarClip = 8000f;
        [SerializeField] private float darkMaskFadeDuration = 0.45f;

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
        private bool timelineSpedUp;
        private bool winShowRunning;
        private bool rematchRunning;
        private float directedCameraBaseFarClip = 100f;
        private Image countdownImage;
        private CanvasGroup countdownGroup;
        private CanvasGroup darkMaskGroup;
        private Vector3 playerOneWinShowLocalPosition;
        private Quaternion playerOneWinShowLocalRotation;
        private Vector3 playerTwoWinShowLocalPosition;
        private Quaternion playerTwoWinShowLocalRotation;
        private bool winShowPoseLocked;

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

            if (Application.isPlaying && matchTimer != null)
            {
                matchTimer.SessionExpired += HandleSessionExpired;
            }
        }

        private void OnDestroy()
        {
            if (matchTimer != null)
            {
                matchTimer.SessionExpired -= HandleSessionExpired;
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
            if (winShowRunning && !rematchRunning && directedCamera != null)
            {
                directedCamera.transform.SetPositionAndRotation(
                    new Vector3(960f, 540f, -925f),
                    Quaternion.identity);
            }
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying ||
                !winShowRunning ||
                rematchRunning ||
                !winShowPoseLocked)
            {
                return;
            }

            RestoreWinShowPose(playerOneWinAnimator, playerOneWinShowLocalPosition, playerOneWinShowLocalRotation);
            RestoreWinShowPose(playerTwoWinAnimator, playerTwoWinShowLocalPosition, playerTwoWinShowLocalRotation);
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

            if (playAgainButton != null)
            {
                playAgainButton.onClick.AddListener(PlayAgain);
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
            SetMenuChildrenVisible(true);
            SetControlsPanelVisible(false);
            SetSkipPromptVisible(false);
            SetTutorialCanvasVisible(false);
            SetWinShowVisible(false);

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
            SetSkipPromptVisible(false);
            yield return FadeOutMenu();
            ShowTimelineSkipPrompt();
            yield return PlayDirectedCamera();
            SetSkipPromptVisible(false);
            if (menuCanvas != null)
            {
                menuCanvas.SetActive(false);
            }
            RestorePlayerCameras();
            SetGameplayActorsActive(true);
            yield return FadeInHud();
            yield return PlayCountdown();
            BeginMatch();
            introRunning = false;
        }

        public void PlayAgain()
        {
            if (!winShowRunning || rematchRunning || introRunning)
            {
                return;
            }

            StartCoroutine(PlayRematch());
        }

        private void HandleSessionExpired(MatchTimer.SessionType session)
        {
            if (!matchStarted || winShowRunning || rematchRunning)
            {
                return;
            }

            if (session == MatchTimer.SessionType.MainMatch &&
                ScoreManager.GetScore(1) == ScoreManager.GetScore(2) &&
                GameController.Instance != null)
            {
                GameController.Instance.StartOvertime();
                return;
            }

            StartCoroutine(PlayWinShow());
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
                SetTutorialCanvasVisible(false);
                yield break;
            }

            SetDirectorEnabled(directedDirector, true);
            SetAnimatorEnabled(directedAnimator, true);
            directedDirector.time = 0d;
            timelineSpedUp = false;
            SetTutorialCanvasVisible(true);
            directedDirector.Play();
            SetDirectorSpeed(directedDirector, 1f);
            while (directedDirector.state == PlayState.Playing &&
                   directedDirector.time < directedDirector.duration - 0.01d)
            {
                if (!timelineSpedUp && WasAnyButtonPressed())
                {
                    timelineSpedUp = true;
                    SetDirectorSpeed(
                        directedDirector,
                        Mathf.Max(1f, timelineSkipSpeed));
                }

                yield return null;
            }

            SetDirectorSpeed(directedDirector, 1f);
            directedDirector.Stop();
            SetDirectorEnabled(directedDirector, false);
            SetAnimatorEnabled(directedAnimator, false);
            SetTutorialCanvasVisible(false);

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
            if (directedCamera != null)
            {
                directedCamera.gameObject.SetActive(false);
                directedCamera.enabled = false;
            }

            EnablePlayerCamera(playerOneCamera, playerOneCameraAnimator);
            EnablePlayerCamera(playerTwoCamera, playerTwoCameraAnimator);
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
            if (splitScreenManager != null)
            {
                splitScreenManager.Configure();
            }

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

        private void ShowTimelineSkipPrompt()
        {
            if (menuCanvas != null)
            {
                menuCanvas.SetActive(true);
            }

            CanvasGroup group = ResolveMenuCanvasGroup();
            if (group != null)
            {
                group.alpha = 1f;
                group.interactable = false;
                group.blocksRaycasts = false;
            }

            SetMenuChildrenVisible(false);
            SetSkipPromptVisible(true);
        }

        private void SetMenuChildrenVisible(bool visible)
        {
            if (menuCanvas == null)
            {
                return;
            }

            Transform root = menuCanvas.transform;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                if (skipPrompt != null &&
                    child.gameObject == skipPrompt)
                {
                    continue;
                }

                if (controlsPanel != null &&
                    child.gameObject == controlsPanel)
                {
                    child.gameObject.SetActive(false);
                    continue;
                }

                child.gameObject.SetActive(visible);
            }
        }

        private void SetControlsPanelVisible(bool visible)
        {
            if (controlsPanel != null)
            {
                controlsPanel.SetActive(visible);
            }
        }

        private void SetTutorialCanvasVisible(bool visible)
        {
            if (tutorialCanvas != null)
            {
                tutorialCanvas.SetActive(visible);
            }
        }

        private void SetSkipPromptVisible(bool visible)
        {
            if (skipPrompt == null)
            {
                return;
            }

            skipPrompt.SetActive(visible);
            TMP_Text label = skipPrompt.GetComponent<TMP_Text>();
            if (label != null && visible)
            {
                label.enabled = true;
            }
        }

        private static void SetDirectorSpeed(
            PlayableDirector director,
            float speed)
        {
            if (director == null ||
                !director.playableGraph.IsValid())
            {
                return;
            }

            int rootCount = director.playableGraph.GetRootPlayableCount();
            for (int i = 0; i < rootCount; i++)
            {
                director.playableGraph.GetRootPlayable(i).SetSpeed(speed);
            }
        }

        private static bool WasAnyButtonPressed()
        {
            foreach (InputDevice device in InputSystem.devices)
            {
                if (device == null)
                {
                    continue;
                }

                foreach (InputControl control in device.allControls)
                {
                    ButtonControl button = control as ButtonControl;
                    if (button != null && button.wasPressedThisFrame)
                    {
                        return true;
                    }
                }
            }

            return false;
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

            if (matchTimer == null)
            {
                ApplyFinaleBlend(0f);
                return;
            }

            if (matchTimer.CurrentSession == MatchTimer.SessionType.Overtime)
            {
                ApplyFinaleBlend(1f);
                return;
            }

            if (matchTimer.CurrentSession != MatchTimer.SessionType.MainMatch)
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

        private IEnumerator PlayWinShow()
        {
            winShowRunning = true;
            matchStarted = false;
            if (GameController.Instance != null)
            {
                GameController.Instance.EndMatch();
            }

            SetLookEnabled(playerOneLook, false);
            SetLookEnabled(playerTwoLook, false);
            ApplyFinaleBlend(0f);

            yield return FadeOutHud();
            HideEndCanvases();

            yield return FadeDarkMask(1f);
            ShowDirectedCameraOnly();
            if (directedCamera != null)
            {
                directedCamera.transform.SetPositionAndRotation(
                    new Vector3(960f, 540f, -925f),
                    Quaternion.identity);
            }

            DisableWinShowMovers();
            RemoveWinShowRigidbodies();
            SetWinShowVisible(true);
            SetWinnerBannerVisible(false);
            ResolveWinShowAnimators();
            CaptureWinShowPoses();
            HoldWinShowAnimators();
            if (winShowCanvas != null)
            {
                winShowCanvas.worldCamera = directedCamera;
            }

            yield return FadeDarkMask(0f);
            ApplyWinShowResults();
            ShowWinShowStats();
        }

        private IEnumerator PlayRematch()
        {
            rematchRunning = true;
            if (playAgainButton != null)
            {
                playAgainButton.interactable = false;
            }

            yield return FadeDarkMask(1f);
            HideEndCanvases();
            winShowPoseLocked = false;
            HoldWinShowAnimators();
            SetWinnerBannerVisible(false);
            SetWinShowVisible(false);
            if (GameController.Instance != null)
            {
                GameController.Instance.PrepareRematch();
            }

            RestoreDirectedCameraFarClip();
            RestorePlayerCameras();
            yield return FadeDarkMask(0f);
            if (playerOne != null)
            {
                playerOne.SetActive(true);
            }

            if (playerTwo != null)
            {
                playerTwo.SetActive(true);
            }

            yield return FadeInHud();
            yield return PlayCountdown();
            SetLookEnabled(playerOneLook, true);
            SetLookEnabled(playerTwoLook, true);
            BeginMatch();

            winShowRunning = false;
            rematchRunning = false;
            if (playAgainButton != null)
            {
                playAgainButton.interactable = true;
            }
        }

        private void ResolveWinShowAnimators()
        {
            if (winShowRoot == null)
            {
                return;
            }

            if (playerOneWinAnimator == null)
            {
                playerOneWinAnimator = FindWinAnimator("Player Visual 1");
            }

            if (playerTwoWinAnimator == null)
            {
                playerTwoWinAnimator = FindWinAnimator("Player Visual 2");
            }

            if (playerOneWinAnimator == null)
            {
                playerOneWinAnimator = FindWinAnimator("Player Visual 1 win");
            }

            if (playerOneWinAnimator == null)
            {
                playerOneWinAnimator = FindWinAnimator("win showcase");
            }
        }

        private Animator FindWinAnimator(string objectName)
        {
            Transform[] children =
                winShowRoot.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i].name.IndexOf(
                        objectName,
                        System.StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                Animator animator = children[i].GetComponent<Animator>();
                if (animator != null)
                {
                    return animator;
                }
            }

            return null;
        }

        private void DisableWinShowMovers()
        {
            if (winShowRoot == null)
            {
                return;
            }

            MonoBehaviour[] behaviours =
                winShowRoot.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = 0; i < behaviours.Length; i++)
            {
                MonoBehaviour behaviour = behaviours[i];
                if (behaviour == null)
                {
                    continue;
                }

                string typeName = behaviour.GetType().Name;
                if (typeName == "CharacterMover" ||
                    typeName == "MovePlayerInput")
                {
                    behaviour.enabled = false;
                }
            }

            CharacterController[] controllers =
                winShowRoot.GetComponentsInChildren<CharacterController>(true);
            for (int i = 0; i < controllers.Length; i++)
            {
                if (controllers[i] != null)
                {
                    controllers[i].enabled = false;
                }
            }
        }

        private void RemoveWinShowRigidbodies()
        {
            if (winShowRoot == null)
            {
                return;
            }

            Rigidbody[] bodies =
                winShowRoot.GetComponentsInChildren<Rigidbody>(true);
            for (int i = 0; i < bodies.Length; i++)
            {
                if (bodies[i] != null)
                {
                    Destroy(bodies[i]);
                }
            }
        }

        private void ApplyWinShowResults()
        {
            bool playerOneWon =
                ScoreManager.GetScore(1) >= ScoreManager.GetScore(2);
            PrepareWinShowAnimator(playerOneWinAnimator, playerOneWon);
            PrepareWinShowAnimator(playerTwoWinAnimator, !playerOneWon);
            ShowWinnerBanner(playerOneWon);
            StartCoroutine(CycleWinShowAnimations(playerOneWinAnimator, playerOneWon));
            StartCoroutine(CycleWinShowAnimations(playerTwoWinAnimator, !playerOneWon));
        }

        private void ShowWinShowStats()
        {
            WinShowStatsView statsView = ResolveWinShowStatsView();
            if (statsView != null)
            {
                statsView.ShowCurrentStats();
            }
        }

        private WinShowStatsView ResolveWinShowStatsView()
        {
            if (winShowStatsView != null)
            {
                return winShowStatsView;
            }

            if (winShowRoot != null)
            {
                winShowStatsView =
                    winShowRoot.GetComponentInChildren<WinShowStatsView>(true);
            }

            return winShowStatsView;
        }

        private void ShowWinnerBanner(bool playerOneWon)
        {
            ResolveWinnerBanner();
            if (winnerPlayerText != null)
            {
                winnerPlayerText.text = playerOneWon
                    ? playerOneWonText
                    : playerTwoWonText;
            }

            SetWinnerBannerVisible(true);
        }

        private void ResolveWinnerBanner()
        {
            if (winShowRoot == null)
            {
                return;
            }

            if (winnerBanner == null)
            {
                Transform banner = FindChildByName(winShowRoot.transform, "Winner banner");
                if (banner != null)
                {
                    winnerBanner = banner.gameObject;
                }
            }

            if (winnerPlayerText == null)
            {
                Transform text = FindChildByName(
                    winShowRoot.transform,
                    "Winner Player text");
                if (text != null)
                {
                    winnerPlayerText = text.GetComponent<TMP_Text>();
                }
            }
        }

        private static Transform FindChildByName(Transform root, string objectName)
        {
            if (root == null)
            {
                return null;
            }

            Transform[] children = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i] != null && children[i].name == objectName)
                {
                    return children[i];
                }
            }

            return null;
        }

        private void SetWinnerBannerVisible(bool visible)
        {
            if (winnerBanner != null)
            {
                winnerBanner.SetActive(visible);
            }
        }

        private void HoldWinShowAnimators()
        {
            HoldWinShowAnimator(playerOneWinAnimator);
            HoldWinShowAnimator(playerTwoWinAnimator);
        }

        private static void HoldWinShowAnimator(Animator animator)
        {
            if (animator == null)
            {
                return;
            }

            animator.speed = 0f;
            animator.enabled = false;
        }

        private void PrepareWinShowAnimator(Animator animator, bool won)
        {
            if (animator == null)
            {
                return;
            }

            RuntimeAnimatorController controller = won
                ? winShowVictoryController
                : winShowDefeatController;
            if (controller != null)
            {
                animator.runtimeAnimatorController = controller;
            }

            Transform showcase = animator.transform;
            Vector3 localPosition = showcase.localPosition;
            Quaternion localRotation = showcase.localRotation;
            Vector3 localScale = showcase.localScale;

            animator.enabled = true;
            animator.avatar = null;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.speed = 1f;
            animator.Rebind();
            animator.Update(0f);

            showcase.localPosition = localPosition;
            showcase.localRotation = localRotation;
            showcase.localScale = localScale;
            RestoreLockedWinShowPose(animator);
        }

        private IEnumerator CycleWinShowAnimations(Animator animator, bool won)
        {
            if (animator == null)
            {
                yield break;
            }

            string[] states = CollectWinShowStates(animator, won);
            if (states.Length == 0)
            {
                yield break;
            }

            int index = 0;
            while (winShowRunning && !rematchRunning)
            {
                string state = states[index];
                animator.Play(state, 0, 0f);
                animator.Update(0f);
                RestoreLockedWinShowPose(animator);

                float length = Mathf.Max(
                    0.05f,
                    animator.GetCurrentAnimatorStateInfo(0).length);

                float elapsed = 0f;
                while (elapsed < length && winShowRunning && !rematchRunning)
                {
                    elapsed += Time.deltaTime;
                    yield return null;
                }

                index = (index + 1) % states.Length;
            }
        }

        private static string[] CollectWinShowStates(Animator animator, bool won)
        {
            string[] states = won
                ? new[] { "Victory", "Victory 2", "Victory 3" }
                : new[] { "Defeat", "Defeat 2", "Defeat 3" };
            List<string> available = new List<string>();
            for (int i = 0; i < states.Length; i++)
            {
                if (animator.HasState(
                        0,
                        Animator.StringToHash(states[i])))
                {
                    available.Add(states[i]);
                }
            }

            return available.ToArray();
        }

        private void CaptureWinShowPoses()
        {
            CaptureWinShowPose(
                playerOneWinAnimator,
                out playerOneWinShowLocalPosition,
                out playerOneWinShowLocalRotation);
            CaptureWinShowPose(
                playerTwoWinAnimator,
                out playerTwoWinShowLocalPosition,
                out playerTwoWinShowLocalRotation);
            winShowPoseLocked =
                playerOneWinAnimator != null ||
                playerTwoWinAnimator != null;
        }

        private static void CaptureWinShowPose(
            Animator animator,
            out Vector3 localPosition,
            out Quaternion localRotation)
        {
            if (animator == null)
            {
                localPosition = Vector3.zero;
                localRotation = Quaternion.identity;
                return;
            }

            localPosition = animator.transform.localPosition;
            localRotation = animator.transform.localRotation;
        }

        private void RestoreLockedWinShowPose(Animator animator)
        {
            if (animator == playerOneWinAnimator)
            {
                RestoreWinShowPose(
                    animator,
                    playerOneWinShowLocalPosition,
                    playerOneWinShowLocalRotation);
                return;
            }

            if (animator == playerTwoWinAnimator)
            {
                RestoreWinShowPose(
                    animator,
                    playerTwoWinShowLocalPosition,
                    playerTwoWinShowLocalRotation);
            }
        }

        private static void RestoreWinShowPose(
            Animator animator,
            Vector3 localPosition,
            Quaternion localRotation)
        {
            if (animator == null)
            {
                return;
            }

            animator.transform.localPosition = localPosition;
            animator.transform.localRotation = localRotation;
        }

        private void BuildCameraJoinPose(
            out Vector3 position,
            out Quaternion rotation)
        {
            Vector3 center = Vector3.zero;
            int count = 0;
            if (playerOne != null)
            {
                center += playerOne.transform.position;
                count++;
            }

            if (playerTwo != null)
            {
                center += playerTwo.transform.position;
                count++;
            }

            if (count > 0)
            {
                center /= count;
            }

            position = center + new Vector3(0f, 8f, -12f);
            rotation = Quaternion.LookRotation(
                (center + Vector3.up * 1.5f) - position,
                Vector3.up);
        }

        private void BuildFieldCameraPose(
            out Vector3 position,
            out Quaternion rotation)
        {
            BuildCameraJoinPose(out position, out rotation);
        }

        private void BuildWinShowCameraPose(
            out Vector3 position,
            out Quaternion rotation)
        {
            Bounds bounds = new Bounds(
                winShowRoot == null
                    ? Vector3.zero
                    : winShowRoot.transform.position,
                Vector3.one);
            bool hasBounds = false;
            if (winShowRoot != null)
            {
                Renderer[] renderers =
                    winShowRoot.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] == null)
                    {
                        continue;
                    }

                    if (!hasBounds)
                    {
                        bounds = renderers[i].bounds;
                        hasBounds = true;
                    }
                    else
                    {
                        bounds.Encapsulate(renderers[i].bounds);
                    }
                }

                RectTransform canvasRect =
                    winShowCanvas == null
                        ? null
                        : winShowCanvas.transform as RectTransform;
                if (canvasRect != null)
                {
                    Vector3[] corners = new Vector3[4];
                    canvasRect.GetWorldCorners(corners);
                    for (int i = 0; i < corners.Length; i++)
                    {
                        if (!hasBounds)
                        {
                            bounds = new Bounds(corners[i], Vector3.zero);
                            hasBounds = true;
                        }
                        else
                        {
                            bounds.Encapsulate(corners[i]);
                        }
                    }
                }
            }

            float radius = Mathf.Max(bounds.extents.magnitude, 8f);
            float distance = radius / Mathf.Tan(
                0.5f * Mathf.Deg2Rad *
                (directedCamera == null ? 60f : directedCamera.fieldOfView));
            distance = Mathf.Max(distance * 1.15f, 12f);
            position = new Vector3(
                bounds.center.x,
                bounds.center.y,
                bounds.min.z - distance);
            if (position.z >= 0f)
            {
                position.z = -Mathf.Max(distance, 1f);
            }

            rotation = Quaternion.LookRotation(
                bounds.center - position,
                Vector3.up);
        }

        private IEnumerator LerpCamerasToPose(
            Vector3 position,
            Quaternion rotation)
        {
            SetAnimatorEnabled(playerOneCameraAnimator, false);
            SetAnimatorEnabled(playerTwoCameraAnimator, false);
            Transform first = playerOneCamera == null
                ? null
                : playerOneCamera.transform;
            Transform second = playerTwoCamera == null
                ? null
                : playerTwoCamera.transform;
            Vector3 firstStartPosition = first == null ? position : first.position;
            Quaternion firstStartRotation = first == null ? rotation : first.rotation;
            Vector3 secondStartPosition = second == null ? position : second.position;
            Quaternion secondStartRotation = second == null ? rotation : second.rotation;
            float duration = Mathf.Max(0.05f, cameraLerpDuration);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                if (first != null)
                {
                    first.SetPositionAndRotation(
                        Vector3.Lerp(firstStartPosition, position, t),
                        Quaternion.Slerp(firstStartRotation, rotation, t));
                }

                if (second != null)
                {
                    second.SetPositionAndRotation(
                        Vector3.Lerp(secondStartPosition, position, t),
                        Quaternion.Slerp(secondStartRotation, rotation, t));
                }

                yield return null;
            }
        }

        private static IEnumerator LerpTransform(
            Transform target,
            Vector3 position,
            Quaternion rotation,
            float duration)
        {
            if (target == null)
            {
                yield break;
            }

            Vector3 startPosition = target.position;
            Quaternion startRotation = target.rotation;
            float safeDuration = Mathf.Max(0.05f, duration);
            float elapsed = 0f;
            while (elapsed < safeDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / safeDuration);
                target.SetPositionAndRotation(
                    Vector3.Lerp(startPosition, position, t),
                    Quaternion.Slerp(startRotation, rotation, t));
                yield return null;
            }

            target.SetPositionAndRotation(position, rotation);
        }

        private void ShowDirectedCameraOnly()
        {
            if (playerOneCamera != null)
            {
                playerOneCamera.gameObject.SetActive(false);
            }

            if (playerTwoCamera != null)
            {
                playerTwoCamera.gameObject.SetActive(false);
            }

            if (directedCamera == null)
            {
                return;
            }

            directedCameraBaseFarClip = directedCamera.farClipPlane;
            directedCamera.farClipPlane = Mathf.Max(
                directedCameraBaseFarClip,
                winShowFarClip);
            directedCamera.gameObject.SetActive(true);
            directedCamera.enabled = true;
            directedCamera.rect = new Rect(0f, 0f, 1f, 1f);
            directedCamera.depth = 10f;
            SetAnimatorEnabled(directedAnimator, false);
            SetDirectorEnabled(directedDirector, false);
        }

        private void RestoreDirectedCameraFarClip()
        {
            if (directedCamera != null)
            {
                directedCamera.farClipPlane = directedCameraBaseFarClip;
            }
        }

        private void HideEndCanvases()
        {
            if (hudCanvas != null)
            {
                hudCanvas.SetActive(false);
            }

            if (menuCanvas != null)
            {
                menuCanvas.SetActive(false);
            }

            if (tutorialCanvas != null)
            {
                tutorialCanvas.SetActive(false);
            }
        }

        private void SetWinShowVisible(bool visible)
        {
            if (winShowRoot != null)
            {
                winShowRoot.SetActive(visible);
            }
        }

        private IEnumerator FadeOutHud()
        {
            CanvasGroup group = hudCanvasGroup;
            if (group == null && hudCanvas != null)
            {
                group = hudCanvas.GetComponent<CanvasGroup>();
            }

            if (group == null)
            {
                if (hudCanvas != null)
                {
                    hudCanvas.SetActive(false);
                }

                yield break;
            }

            float duration = Mathf.Max(0.05f, hudFadeDuration);
            float startAlpha = group.alpha;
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
            if (hudCanvas != null)
            {
                hudCanvas.SetActive(false);
            }
        }

        private IEnumerator PlayCountdown()
        {
            EnsureCountdownOverlay();
            if (countdownImage == null || countdownGroup == null)
            {
                yield break;
            }

            countdownGroup.gameObject.SetActive(true);
            countdownGroup.alpha = 1f;
            if (AudioController.Instance != null)
            {
                AudioController.Instance.PlayStartCountdown();
            }

            RectTransform countdownRect = countdownImage.rectTransform;
            countdownRect.localScale = Vector3.one;
            Sprite[] steps =
            {
                countdownThree,
                countdownTwo,
                countdownOne,
                countdownGo
            };
            float step = Mathf.Max(0.05f, countdownStepSeconds);
            for (int i = 0; i < steps.Length; i++)
            {
                bool isGo = i == steps.Length - 1;
                countdownImage.sprite = steps[i];
                countdownImage.enabled = steps[i] != null;
                countdownRect.sizeDelta = isGo ? countdownGoSize : countdownSize;
                countdownRect.localScale = Vector3.one;
                countdownGroup.alpha = 1f;
                yield return new WaitForSeconds(step);
            }

            float fade = Mathf.Max(0.05f, goFadeDuration);
            float endScale = Mathf.Max(1f, goFadeEndScale);
            float elapsed = 0f;
            while (elapsed < fade)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / fade);
                countdownGroup.alpha = 1f - t;
                countdownRect.localScale = Vector3.one * Mathf.Lerp(1f, endScale, t);
                yield return null;
            }

            countdownGroup.alpha = 0f;
            countdownRect.localScale = Vector3.one;
            countdownRect.sizeDelta = countdownSize;
            countdownGroup.gameObject.SetActive(false);
        }

        private IEnumerator FadeDarkMask(float targetAlpha)
        {
            EnsureDarkMask();
            if (darkMaskGroup == null)
            {
                yield break;
            }

            darkMaskGroup.gameObject.SetActive(true);
            float startAlpha = darkMaskGroup.alpha;
            float duration = Mathf.Max(0.05f, darkMaskFadeDuration);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                darkMaskGroup.alpha = Mathf.Lerp(
                    startAlpha,
                    targetAlpha,
                    Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            darkMaskGroup.alpha = targetAlpha;
            if (targetAlpha <= 0f)
            {
                darkMaskGroup.gameObject.SetActive(false);
            }
        }

        private void EnsureDarkMask()
        {
            if (darkMaskGroup != null)
            {
                return;
            }

            GameObject canvasObject = new GameObject("Win Show Dark Mask");
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 400;
            canvasObject.AddComponent<CanvasScaler>();
            darkMaskGroup = canvasObject.AddComponent<CanvasGroup>();
            darkMaskGroup.blocksRaycasts = true;
            darkMaskGroup.interactable = false;
            darkMaskGroup.alpha = 0f;

            GameObject imageObject = new GameObject("Dark Mask");
            imageObject.transform.SetParent(canvasObject.transform, false);
            Image image = imageObject.AddComponent<Image>();
            image.color = Color.black;
            image.raycastTarget = true;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            canvasObject.SetActive(false);
        }

        private void EnsureCountdownOverlay()
        {
            if (countdownImage != null)
            {
                return;
            }

            GameObject canvasObject = new GameObject("Countdown Canvas");
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            canvasObject.AddComponent<CanvasScaler>();
            countdownGroup = canvasObject.AddComponent<CanvasGroup>();
            countdownGroup.blocksRaycasts = false;
            countdownGroup.interactable = false;

            GameObject imageObject = new GameObject("Countdown Image");
            imageObject.transform.SetParent(canvasObject.transform, false);
            countdownImage = imageObject.AddComponent<Image>();
            countdownImage.preserveAspect = true;
            countdownImage.raycastTarget = false;
            RectTransform rect = countdownImage.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = countdownSize;
            rect.anchoredPosition = Vector2.zero;
            canvasObject.SetActive(false);
        }
    }
}
