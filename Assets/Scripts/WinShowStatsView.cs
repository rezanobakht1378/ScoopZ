using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ScoopZ
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class WinShowStatsView : MonoBehaviour
    {
        [SerializeField] private Sprite sliderSprite;
        [SerializeField] private Sprite correctDeliveryIcon;
        [SerializeField] private Sprite wrongDeliveryIcon;
        [SerializeField] private Sprite splashedIcon;
        [SerializeField] private Sprite creditsIcon;
        [SerializeField] private Color playerOneColor =
            new Color(0.62f, 0.18f, 0.86f, 1f);
        [SerializeField] private Color playerTwoColor =
            new Color(0.9f, 0.12f, 0.12f, 1f);
        [SerializeField] private float playerFillPixelsPerUnitMultiplier = 12f;
        [SerializeField] private Color scoreColor =
            new Color(0.28f, 0.16f, 0.08f, 1f);
        [SerializeField] private float sliderHeight = 28f;
        [SerializeField] private float iconSize = 72f;
        [SerializeField] private float scoreWidth = 52f;

        private readonly StatRow[] rows = new StatRow[4];
        private bool built;
        private TMP_FontAsset fontAsset;

        private void OnEnable()
        {
            ApplySceneVisuals();
        }

        public void ApplySceneVisuals()
        {
            built = false;
            BuildIfNeeded();
            if (Application.isPlaying)
            {
                ShowCurrentStats();
                return;
            }

            SetRowValues(0, 0, 0);
            SetRowValues(1, 0, 0);
            SetRowValues(2, 0, 0);
            SetRowValues(3, 0, 0);
        }

        public void ShowCurrentStats()
        {
            BuildIfNeeded();
            SetRowValues(
                0,
                MatchStats.GetCorrectDeliveries(1),
                MatchStats.GetCorrectDeliveries(2));
            SetRowValues(
                1,
                MatchStats.GetWrongDeliveries(1),
                MatchStats.GetWrongDeliveries(2));
            SetRowValues(
                2,
                MatchStats.GetSplashed(1),
                MatchStats.GetSplashed(2));
            SetRowValues(
                3,
                ScoreManager.GetScore(1),
                ScoreManager.GetScore(2));
        }

        private void BuildIfNeeded()
        {
            if (built)
            {
                return;
            }

            fontAsset = ResolveFont();
            rows[0] = BuildRow(
                "Correct Delivery Background",
                correctDeliveryIcon);
            rows[1] = BuildRow(
                "Wrong Delivery Background",
                wrongDeliveryIcon);
            rows[2] = BuildRow(
                "Spalshed by others Background",
                splashedIcon);
            rows[3] = BuildRow(
                "Credits gained Background",
                creditsIcon);
            built = true;
        }

        private StatRow BuildRow(string backgroundName, Sprite iconSprite)
        {
            Transform background = transform.Find(backgroundName);
            if (background == null)
            {
                return null;
            }

            Slider slider = background.GetComponentInChildren<Slider>(true);
            RectTransform sliderRect = slider == null
                ? null
                : slider.transform as RectTransform;
            if (sliderRect == null)
            {
                return null;
            }

            slider.interactable = false;
            slider.transition = Selectable.Transition.None;
            HideSliderChrome(slider);

            RectTransform rowRect = background as RectTransform;
            float rowWidth = rowRect == null ? 550f : rowRect.rect.width;
            if (rowWidth < 1f)
            {
                rowWidth = 550f;
            }

            sliderRect.anchorMin = new Vector2(0.5f, 0.5f);
            sliderRect.anchorMax = new Vector2(0.5f, 0.5f);
            sliderRect.pivot = new Vector2(0.5f, 0.5f);
            sliderRect.anchoredPosition = Vector2.zero;
            sliderRect.sizeDelta = new Vector2(
                Mathf.Max(180f, rowWidth - (scoreWidth * 2f) - 24f),
                sliderHeight);

            Image track = EnsureImage(
                sliderRect,
                "Track",
                sliderSprite,
                new Color(0.93f, 0.86f, 0.72f, 1f),
                8f);
            Stretch(track.rectTransform);

            Image playerOneFill = EnsureImage(
                sliderRect,
                "Player 1 Fill",
                sliderSprite,
                playerOneColor,
                playerFillPixelsPerUnitMultiplier);
            Image playerTwoFill = EnsureImage(
                sliderRect,
                "Player 2 Fill",
                sliderSprite,
                playerTwoColor,
                playerFillPixelsPerUnitMultiplier);

            RectTransform iconRect = EnsureIcon(background, sliderRect, iconSprite);
            TMP_Text playerOneScore = EnsureScore(
                background,
                "Player 1 Score",
                true);
            TMP_Text playerTwoScore = EnsureScore(
                background,
                "Player 2 Score",
                false);

            track.transform.SetAsFirstSibling();
            playerOneFill.transform.SetSiblingIndex(1);
            playerTwoFill.transform.SetSiblingIndex(2);
            iconRect.SetAsLastSibling();

            return new StatRow
            {
                SliderRect = sliderRect,
                PlayerOneFill = playerOneFill.rectTransform,
                PlayerTwoFill = playerTwoFill.rectTransform,
                Icon = iconRect,
                PlayerOneScore = playerOneScore,
                PlayerTwoScore = playerTwoScore
            };
        }

        private void SetRowValues(int index, int playerOneValue, int playerTwoValue)
        {
            StatRow row = rows[index];
            if (row == null)
            {
                return;
            }

            if (row.PlayerOneScore != null)
            {
                row.PlayerOneScore.text = playerOneValue.ToString();
            }

            if (row.PlayerTwoScore != null)
            {
                row.PlayerTwoScore.text = playerTwoValue.ToString();
            }

            float left = Mathf.Max(0, playerOneValue);
            float right = Mathf.Max(0, playerTwoValue);
            float total = left + right;
            float split = total <= 0.001f ? 0.5f : left / total;
            split = Mathf.Clamp(split, 0.08f, 0.92f);

            SetFill(row.PlayerOneFill, 0f, split);
            SetFill(row.PlayerTwoFill, split, 1f);
            if (row.Icon != null)
            {
                row.Icon.anchorMin = new Vector2(split, 0.5f);
                row.Icon.anchorMax = new Vector2(split, 0.5f);
                row.Icon.anchoredPosition = Vector2.zero;
            }
        }

        private static void SetFill(RectTransform fill, float minX, float maxX)
        {
            if (fill == null)
            {
                return;
            }

            fill.anchorMin = new Vector2(minX, 0f);
            fill.anchorMax = new Vector2(maxX, 1f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
        }

        private static void HideSliderChrome(Slider slider)
        {
            if (slider.fillRect != null)
            {
                slider.fillRect.gameObject.SetActive(false);
            }

            if (slider.handleRect != null)
            {
                slider.handleRect.gameObject.SetActive(false);
            }

            Transform background = slider.transform.Find("Background");
            if (background != null)
            {
                background.gameObject.SetActive(false);
            }

            Transform handleArea = slider.transform.Find("Handle Slide Area");
            if (handleArea != null)
            {
                handleArea.gameObject.SetActive(false);
            }

            Transform fillArea = slider.transform.Find("Fill Area");
            if (fillArea != null)
            {
                fillArea.gameObject.SetActive(false);
            }
        }

        private RectTransform EnsureIcon(
            Transform background,
            RectTransform sliderRect,
            Sprite iconSprite)
        {
            Transform iconTransform = background.Find("Stats Icon");
            if (iconTransform == null)
            {
                iconTransform = sliderRect.Find("Stats Icon");
            }

            if (iconTransform == null)
            {
                GameObject iconObject = new GameObject(
                    "Stats Icon",
                    typeof(RectTransform));
                iconObject.layer = 5;
                iconTransform = iconObject.transform;
            }

            iconTransform.SetParent(sliderRect, false);
            RectTransform iconRect = iconTransform as RectTransform;
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.sizeDelta = new Vector2(iconSize, iconSize);
            iconRect.anchoredPosition = Vector2.zero;

            RawImage rawImage = iconTransform.GetComponent<RawImage>();
            if (rawImage != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(rawImage);
                }
                else
                {
                    DestroyImmediate(rawImage);
                }
            }

            Image image = iconTransform.GetComponent<Image>();
            if (image == null)
            {
                image = iconTransform.gameObject.AddComponent<Image>();
            }

            if (image != null)
            {
                image.sprite = iconSprite;
                image.preserveAspect = true;
                image.raycastTarget = false;
                image.color = Color.white;
                image.enabled = true;
            }

            return iconRect;
        }

        private TMP_Text EnsureScore(
            Transform background,
            string objectName,
            bool leftSide)
        {
            Transform existing = background.Find(objectName);
            GameObject scoreObject;
            if (existing == null)
            {
                scoreObject = new GameObject(
                    objectName,
                    typeof(RectTransform));
                scoreObject.layer = 5;
                scoreObject.transform.SetParent(background, false);
            }
            else
            {
                scoreObject = existing.gameObject;
            }

            RectTransform rect = scoreObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(leftSide ? 0f : 1f, 0.5f);
            rect.anchorMax = new Vector2(leftSide ? 0f : 1f, 0.5f);
            rect.pivot = new Vector2(leftSide ? 0f : 1f, 0.5f);
            rect.sizeDelta = new Vector2(scoreWidth, 48f);
            rect.anchoredPosition = new Vector2(leftSide ? 25f : -25f, 0f);

            TextMeshProUGUI text = scoreObject.GetComponent<TextMeshProUGUI>();
            if (text == null)
            {
                text = scoreObject.AddComponent<TextMeshProUGUI>();
            }

            if (fontAsset != null)
            {
                text.font = fontAsset;
            }

            text.fontSize = 32f;
            text.fontStyle = FontStyles.Bold;
            text.alignment = leftSide
                ? TextAlignmentOptions.MidlineLeft
                : TextAlignmentOptions.MidlineRight;
            text.color = scoreColor;
            text.raycastTarget = false;
            text.text = "0";
            return text;
        }

        private static Image EnsureImage(
            Transform parent,
            string objectName,
            Sprite sprite,
            Color color,
            float pixelsPerUnitMultiplier)
        {
            Transform existing = parent.Find(objectName);
            GameObject imageObject;
            if (existing == null)
            {
                imageObject = new GameObject(
                    objectName,
                    typeof(RectTransform));
                imageObject.layer = 5;
                imageObject.transform.SetParent(parent, false);
            }
            else
            {
                imageObject = existing.gameObject;
            }

            Image image = imageObject.GetComponent<Image>();
            if (image == null)
            {
                image = imageObject.AddComponent<Image>();
            }

            image.sprite = sprite;
            image.type = sprite == null
                ? Image.Type.Simple
                : Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = pixelsPerUnitMultiplier;
            image.color = color;
            image.raycastTarget = false;
            image.preserveAspect = false;
            return image;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);
        }

        private TMP_FontAsset ResolveFont()
        {
            TMP_Text existing = GetComponentInParent<Canvas>() == null
                ? null
                : GetComponentInParent<Canvas>()
                    .GetComponentInChildren<TMP_Text>(true);
            if (existing != null && existing.font != null)
            {
                return existing.font;
            }

            return TMP_Settings.defaultFontAsset;
        }

        private sealed class StatRow
        {
            public RectTransform SliderRect;
            public RectTransform PlayerOneFill;
            public RectTransform PlayerTwoFill;
            public RectTransform Icon;
            public TMP_Text PlayerOneScore;
            public TMP_Text PlayerTwoScore;
        }
    }
}
