using UnityEngine;
using UnityEngine.UI;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class ChargeFeedbackController : MonoBehaviour
    {
        private enum FeedbackMode
        {
            Hidden,
            Emergency,
            Charging
        }

        [SerializeField] private GameObject feedbackRoot;
        [SerializeField] private Image feedbackImage;
        [SerializeField] private RawImage edgeColorImage;
        [SerializeField] private WeaponController weaponController;
        [SerializeField] private Material feedbackMaterial;
        [SerializeField] private Material edgeMaterial;
        [SerializeField] private Texture2DArray lowChargeFeedback;
        [SerializeField] private Texture2DArray chargingFeedback;
        [SerializeField] private Texture maskTexture;
        [SerializeField] private float emergencyChargeThreshold = 0.4f;
        [SerializeField] private int instanceCount = 15;
        [SerializeField] private float minInstanceSize = 0.08f;
        [SerializeField] private float maxInstanceSize = 0.16f;
        [SerializeField] private float framesPerSecond = 12f;
        [SerializeField] private int frameCount = 16;
        [SerializeField] private float fadeDuration = 0.35f;
        [SerializeField] private float cycleSpeed = 0.45f;
        [SerializeField] private float seedChangeInterval = 2f;
        [SerializeField] private float edgePulseSpeed = 1.2f;
        [SerializeField] private float edgeStrength = 0.28f;
        [SerializeField] private float edgeWidth = 0.18f;
        [SerializeField] private Color emergencyEdgeColor =
            new Color(1f, 0.12f, 0.08f, 1f);
        [SerializeField] private Color chargingEdgeColor =
            new Color(0.15f, 0.95f, 0.28f, 1f);

        private Material runtimeMaterial;
        private Material runtimeEdgeMaterial;
        private FeedbackMode currentMode = FeedbackMode.Hidden;
        private float seed = 1f;
        private int applyCount;
        private float fadeAlpha;
        private bool fadingOut;
        private float seedTimer;

        private void Awake()
        {
            if (feedbackImage == null && feedbackRoot != null)
            {
                feedbackImage = feedbackRoot.GetComponent<Image>();
            }

            if (feedbackRoot == null && feedbackImage != null)
            {
                feedbackRoot = feedbackImage.gameObject;
            }

            EnsureMaterial();
            EnsureEdgeMaterial();
            fadeAlpha = 0f;
            ApplyFadeAlpha();
            ApplyMode(FeedbackMode.Hidden, true);
            SetVisible(false);
        }

        private void OnDestroy()
        {
            if (runtimeMaterial != null)
            {
                Destroy(runtimeMaterial);
                runtimeMaterial = null;
            }

            if (runtimeEdgeMaterial != null)
            {
                Destroy(runtimeEdgeMaterial);
                runtimeEdgeMaterial = null;
            }
        }

        private void Update()
        {
            ApplyMode(ResolveMode(), false);
            UpdateFade();
        }

        private FeedbackMode ResolveMode()
        {
            if (weaponController == null)
            {
                return FeedbackMode.Hidden;
            }

            bool charging = weaponController.IsCharging;
            bool emergency =
                weaponController.GunCharge01 < emergencyChargeThreshold;
            if (!charging && !emergency)
            {
                return FeedbackMode.Hidden;
            }

            if (GameController.Instance != null &&
                !GameController.Instance.IsMatchActive)
            {
                return FeedbackMode.Hidden;
            }

            return charging ? FeedbackMode.Charging : FeedbackMode.Emergency;
        }

        private void ApplyMode(FeedbackMode mode, bool force)
        {
            if (!force && mode == currentMode)
            {
                if (mode != FeedbackMode.Hidden)
                {
                    UpdateSeedOverTime();
                    PushMaterialSettings();
                }

                return;
            }

            currentMode = mode;
            if (mode == FeedbackMode.Hidden)
            {
                fadingOut = true;
                return;
            }

            fadingOut = false;
            seed = NextSeed();
            seedTimer = 0f;
            EnsureMaterial();
            EnsureEdgeMaterial();
            Texture2DArray sheet = mode == FeedbackMode.Charging
                ? chargingFeedback
                : lowChargeFeedback;
            if (runtimeMaterial != null && sheet != null)
            {
                runtimeMaterial.SetTexture("_FeedbackArray", sheet);
            }

            PushMaterialSettings();
            SetVisible(sheet != null);
            ApplyFadeAlpha();
        }

        private void EnsureMaterial()
        {
            if (feedbackImage == null || feedbackMaterial == null)
            {
                return;
            }

            if (runtimeMaterial == null)
            {
                runtimeMaterial = new Material(feedbackMaterial);
                runtimeMaterial.name = feedbackMaterial.name + " Instance";
            }

            feedbackImage.material = runtimeMaterial;
            feedbackImage.raycastTarget = false;
        }

        private void PushMaterialSettings()
        {
            if (runtimeMaterial == null)
            {
                return;
            }

            float minSize = Mathf.Max(0.02f, Mathf.Min(minInstanceSize, maxInstanceSize));
            float maxSize = Mathf.Max(minSize, Mathf.Max(minInstanceSize, maxInstanceSize));
            runtimeMaterial.SetFloat("_InstanceCount", Mathf.Clamp(instanceCount, 1, 24));
            runtimeMaterial.SetFloat("_MinInstanceSize", minSize);
            runtimeMaterial.SetFloat("_MaxInstanceSize", maxSize);
            runtimeMaterial.SetFloat("_FramesPerSecond", Mathf.Max(0.01f, framesPerSecond));
            runtimeMaterial.SetFloat("_FrameCount", Mathf.Max(1, frameCount));
            runtimeMaterial.SetFloat("_Seed", seed);
            runtimeMaterial.SetFloat("_CycleSpeed", Mathf.Max(0.01f, cycleSpeed));
            PushEdgeSettings();

            Texture mask = maskTexture;
            if (mask == null &&
                feedbackImage != null &&
                feedbackImage.sprite != null)
            {
                mask = feedbackImage.sprite.texture;
            }

            if (mask != null)
            {
                runtimeMaterial.SetTexture("_MaskTex", mask);
                runtimeMaterial.SetFloat("_UseMaskTex", 1f);
            }
            else
            {
                runtimeMaterial.SetFloat("_UseMaskTex", 0f);
            }
        }

        private void UpdateSeedOverTime()
        {
            seedTimer += Time.deltaTime;
            if (seedTimer < Mathf.Max(0.1f, seedChangeInterval))
            {
                return;
            }

            seedTimer = 0f;
            seed = NextSeed();
        }

        private float NextSeed()
        {
            applyCount++;
            return Random.Range(1f, 10000f) +
                applyCount * 19.17f +
                Time.frameCount;
        }

        private void UpdateFade()
        {
            float target = fadingOut || currentMode == FeedbackMode.Hidden
                ? 0f
                : 1f;
            float duration = Mathf.Max(0.01f, fadeDuration);
            fadeAlpha = Mathf.MoveTowards(
                fadeAlpha,
                target,
                Time.deltaTime / duration);
            ApplyFadeAlpha();

            if (target <= 0f && fadeAlpha <= 0.001f)
            {
                fadeAlpha = 0f;
                ApplyFadeAlpha();
                SetVisible(false);
            }
        }

        private void EnsureEdgeMaterial()
        {
            if (edgeColorImage == null || edgeMaterial == null)
            {
                return;
            }

            if (runtimeEdgeMaterial == null)
            {
                runtimeEdgeMaterial = new Material(edgeMaterial);
                runtimeEdgeMaterial.name = edgeMaterial.name + " Instance";
            }

            edgeColorImage.material = runtimeEdgeMaterial;
            edgeColorImage.raycastTarget = false;
            edgeColorImage.texture = Texture2D.whiteTexture;
        }

        private void PushEdgeSettings()
        {
            if (runtimeEdgeMaterial == null)
            {
                return;
            }

            float pulse = Mathf.PingPong(Time.time * Mathf.Max(0.01f, edgePulseSpeed), 1f);
            float pulsedStrength = Mathf.Lerp(Mathf.Clamp01(edgeStrength), 1f, pulse);
            runtimeEdgeMaterial.SetFloat("_EdgeStrength", pulsedStrength);
            runtimeEdgeMaterial.SetFloat("_EdgeWidth", Mathf.Clamp(edgeWidth, 0.02f, 0.45f));
            runtimeEdgeMaterial.SetColor(
                "_EdgeColor",
                currentMode == FeedbackMode.Charging
                    ? chargingEdgeColor
                    : emergencyEdgeColor);
        }

        private void ApplyFadeAlpha()
        {
            if (feedbackImage != null)
            {
                Color color = feedbackImage.color;
                color.a = fadeAlpha;
                feedbackImage.color = color;
            }

            if (edgeColorImage != null)
            {
                Color edgeColor = edgeColorImage.color;
                edgeColor.a = fadeAlpha;
                edgeColorImage.color = edgeColor;
            }
        }

        private void SetVisible(bool visible)
        {
            if (visible &&
                feedbackRoot != null &&
                !feedbackRoot.activeSelf)
            {
                feedbackRoot.SetActive(true);
            }

            if (feedbackImage != null)
            {
                feedbackImage.enabled = visible;
            }

            if (edgeColorImage != null)
            {
                edgeColorImage.enabled = visible;
                if (visible && !edgeColorImage.gameObject.activeSelf)
                {
                    edgeColorImage.gameObject.SetActive(true);
                }
            }

            if (!visible &&
                feedbackRoot != null &&
                feedbackRoot.activeSelf)
            {
                feedbackRoot.SetActive(false);
            }

            if (!visible &&
                edgeColorImage != null &&
                edgeColorImage.gameObject.activeSelf)
            {
                edgeColorImage.gameObject.SetActive(false);
            }
        }
    }
}
