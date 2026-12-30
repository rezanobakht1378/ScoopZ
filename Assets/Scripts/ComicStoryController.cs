using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class ComicStoryController : MonoBehaviour
    {
        [SerializeField] private Sprite[] panelSprites;
        [SerializeField] private Rect[] panelRects;
        [SerializeField] private Vector2 sourceSize = new Vector2(1536f, 1024f);
        [SerializeField] private float panelIntervalSeconds = 3f;
        [SerializeField] private float fadeDuration = 0.7f;
        [SerializeField] private float holdAfterLastPanelSeconds = 3f;
        [SerializeField] private string nextSceneName = "ScoopZPrototype";
        [SerializeField] private Color pageBackdropColor = new Color(0.11f, 0.03f, 0.2f, 1f);
        [SerializeField] private AudioClip storyBackgroundClip;
        [SerializeField] [Range(0f, 1f)] private float storyBackgroundVolume = 0.7f;
        [SerializeField] private string speakerNoticeText =
            "For better experience use speaker please";
        [SerializeField] private float speakerNoticeHoldSeconds = 3f;
        [SerializeField] private TMP_FontAsset speakerNoticeFont;

        private CanvasGroup[] panelGroups;
        private CanvasGroup pageGroup;
        private CanvasGroup speakerNoticeGroup;
        private AudioSource storyAudioSource;
        private bool loadingNextScene;
        private bool skipRequested;
        private bool allowSkip = true;

        private void Start()
        {
            PlayStoryBackground();
            BuildStoryUi();
            StartCoroutine(PlayStory());
        }

        private void Update()
        {
            if (allowSkip && WasAdvancePressed())
            {
                skipRequested = true;
            }
        }

        private void PlayStoryBackground()
        {
            if (storyBackgroundClip == null)
            {
                return;
            }

            storyAudioSource = GetComponent<AudioSource>();
            if (storyAudioSource == null)
            {
                storyAudioSource = gameObject.AddComponent<AudioSource>();
            }

            storyAudioSource.clip = storyBackgroundClip;
            storyAudioSource.loop = true;
            storyAudioSource.playOnAwake = false;
            storyAudioSource.spatialBlend = 0f;
            storyAudioSource.volume = storyBackgroundVolume;
            storyAudioSource.Play();
        }

        private void BuildStoryUi()
        {
            Canvas canvas = GetComponent<Canvas>();
            if (canvas == null)
            {
                canvas = gameObject.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }

            RectTransform canvasRect = canvas.transform as RectTransform;
            Canvas.ForceUpdateCanvases();
            ClearChildren(canvasRect);

            GameObject pageObject = CreateUiObject("Comic Page", canvasRect);
            RectTransform pageRect = pageObject.GetComponent<RectTransform>();
            pageRect.anchorMin = new Vector2(0.5f, 0.5f);
            pageRect.anchorMax = new Vector2(0.5f, 0.5f);
            pageRect.pivot = new Vector2(0.5f, 0.5f);
            pageRect.anchoredPosition = Vector2.zero;

            float canvasWidth = canvasRect.rect.width;
            float canvasHeight = canvasRect.rect.height;
            if (canvasWidth < 1f || canvasHeight < 1f)
            {
                canvasWidth = 1920f;
                canvasHeight = 1080f;
            }

            float scale = Mathf.Min(
                canvasWidth / Mathf.Max(1f, sourceSize.x),
                canvasHeight / Mathf.Max(1f, sourceSize.y));
            pageRect.sizeDelta = sourceSize * scale;

            Image backdrop = pageObject.AddComponent<Image>();
            backdrop.color = pageBackdropColor;
            backdrop.raycastTarget = false;
            pageGroup = pageObject.AddComponent<CanvasGroup>();
            pageGroup.alpha = 1f;
            pageGroup.blocksRaycasts = false;
            pageGroup.interactable = false;

            int panelCount = panelSprites != null ? panelSprites.Length : 0;
            panelGroups = new CanvasGroup[panelCount];
            for (int i = 0; i < panelCount; i++)
            {
                GameObject panelObject = CreateUiObject("Panel " + (i + 1), pageRect);
                RectTransform panelTransform = panelObject.GetComponent<RectTransform>();
                PlacePanel(panelTransform, i, scale);

                Image panelImage = panelObject.AddComponent<Image>();
                panelImage.sprite = panelSprites[i];
                panelImage.preserveAspect = false;
                panelImage.raycastTarget = false;

                CanvasGroup group = panelObject.AddComponent<CanvasGroup>();
                group.alpha = 0f;
                group.blocksRaycasts = false;
                group.interactable = false;
                panelGroups[i] = group;
            }

            BuildSpeakerNotice(canvasRect);
        }

        private void BuildSpeakerNotice(RectTransform canvasRect)
        {
            GameObject noticeObject = CreateUiObject("Speaker Notice", canvasRect);
            RectTransform noticeRect = noticeObject.GetComponent<RectTransform>();
            noticeRect.anchorMin = Vector2.zero;
            noticeRect.anchorMax = Vector2.one;
            noticeRect.offsetMin = Vector2.zero;
            noticeRect.offsetMax = Vector2.zero;

            speakerNoticeGroup = noticeObject.AddComponent<CanvasGroup>();
            speakerNoticeGroup.alpha = 0f;
            speakerNoticeGroup.blocksRaycasts = false;
            speakerNoticeGroup.interactable = false;

            GameObject textObject = CreateUiObject("Speaker Notice Text", noticeRect);
            RectTransform textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = new Vector2(0.5f, 0.5f);
            textRect.anchorMax = new Vector2(0.5f, 0.5f);
            textRect.pivot = new Vector2(0.5f, 0.5f);
            textRect.sizeDelta = new Vector2(1400f, 220f);
            textRect.anchoredPosition = Vector2.zero;

            TextMeshProUGUI noticeText = textObject.AddComponent<TextMeshProUGUI>();
            noticeText.text = speakerNoticeText;
            noticeText.alignment = TextAlignmentOptions.Center;
            noticeText.fontSize = 64f;
            noticeText.color = Color.white;
            noticeText.raycastTarget = false;
            noticeText.textWrappingMode = TextWrappingModes.Normal;
            if (speakerNoticeFont != null)
            {
                noticeText.font = speakerNoticeFont;
            }
            else if (TMP_Settings.defaultFontAsset != null)
            {
                noticeText.font = TMP_Settings.defaultFontAsset;
            }
        }

        private void PlacePanel(RectTransform panelTransform, int index, float scale)
        {
            Rect sourceRect = GetPanelRect(index);
            float width = sourceRect.width * scale;
            float height = sourceRect.height * scale;
            float pageWidth = sourceSize.x * scale;
            float pageHeight = sourceSize.y * scale;
            float centerX = (sourceRect.x + (sourceRect.width * 0.5f)) * scale;
            float centerYFromTop = (sourceRect.y + (sourceRect.height * 0.5f)) * scale;

            panelTransform.anchorMin = new Vector2(0.5f, 0.5f);
            panelTransform.anchorMax = new Vector2(0.5f, 0.5f);
            panelTransform.pivot = new Vector2(0.5f, 0.5f);
            panelTransform.sizeDelta = new Vector2(width, height);
            panelTransform.anchoredPosition = new Vector2(
                centerX - (pageWidth * 0.5f),
                (pageHeight * 0.5f) - centerYFromTop);
        }

        private Rect GetPanelRect(int index)
        {
            if (panelRects != null && index < panelRects.Length)
            {
                return panelRects[index];
            }

            return new Rect(0f, 0f, sourceSize.x, sourceSize.y);
        }

        private IEnumerator PlayStory()
        {
            if (panelGroups == null || panelGroups.Length == 0)
            {
                yield return WaitForAdvance(panelIntervalSeconds);
                yield return PlaySpeakerNotice();
                LoadNextScene();
                yield break;
            }

            for (int i = 0; i < panelGroups.Length; i++)
            {
                yield return WaitForAdvance(panelIntervalSeconds);
                yield return FadePanel(panelGroups[i], 1f);
            }

            yield return WaitForAdvance(holdAfterLastPanelSeconds);
            yield return PlaySpeakerNotice();
            LoadNextScene();
        }

        private IEnumerator PlaySpeakerNotice()
        {
            allowSkip = false;
            skipRequested = false;
            yield return FadeGroup(pageGroup, 0f);
            yield return FadeGroup(speakerNoticeGroup, 1f);
            yield return WaitUnskippable(speakerNoticeHoldSeconds);
            yield return FadeGroup(speakerNoticeGroup, 0f);
        }

        private IEnumerator FadePanel(CanvasGroup group, float targetAlpha)
        {
            if (group == null)
            {
                yield break;
            }

            float startAlpha = group.alpha;
            float duration = Mathf.Max(0.01f, fadeDuration);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (allowSkip && skipRequested)
                {
                    skipRequested = false;
                    break;
                }

                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                group.alpha = Mathf.Lerp(startAlpha, targetAlpha, t);
                yield return null;
            }

            group.alpha = targetAlpha;
        }

        private IEnumerator FadeGroup(CanvasGroup group, float targetAlpha)
        {
            if (group == null)
            {
                yield break;
            }

            float startAlpha = group.alpha;
            float duration = Mathf.Max(0.01f, fadeDuration);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                group.alpha = Mathf.Lerp(startAlpha, targetAlpha, t);
                yield return null;
            }

            group.alpha = targetAlpha;
        }

        private static IEnumerator WaitUnskippable(float seconds)
        {
            float remaining = Mathf.Max(0f, seconds);
            while (remaining > 0f)
            {
                remaining -= Time.unscaledDeltaTime;
                yield return null;
            }
        }

        private IEnumerator WaitForAdvance(float seconds)
        {
            skipRequested = false;
            float remaining = Mathf.Max(0f, seconds);
            while (remaining > 0f)
            {
                if (skipRequested)
                {
                    skipRequested = false;
                    yield break;
                }

                remaining -= Time.unscaledDeltaTime;
                yield return null;
            }
        }

        private void LoadNextScene()
        {
            if (loadingNextScene)
            {
                return;
            }

            loadingNextScene = true;
            if (storyAudioSource != null)
            {
                storyAudioSource.Stop();
            }

            SceneManager.LoadScene(nextSceneName);
        }

        private static bool WasAdvancePressed()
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

        private static GameObject CreateUiObject(string name, Transform parent)
        {
            GameObject uiObject = new GameObject(name, typeof(RectTransform));
            uiObject.layer = 5;
            uiObject.transform.SetParent(parent, false);
            return uiObject;
        }

        private static void ClearChildren(RectTransform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Destroy(parent.GetChild(i).gameObject);
            }
        }
    }
}
