using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ScoopZ
{
    [DefaultExecutionOrder(20)]
    [DisallowMultipleComponent]
    public sealed class PlayerHudController : MonoBehaviour
    {
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private WeaponController weaponController;
        [SerializeField] private Camera playerCamera;
        [SerializeField] private int playerId = 1;
        [SerializeField] private float aimDistance = 12f;
        [SerializeField] private Text scoreText;
        [SerializeField] private GameObject kingIndicator;
        [SerializeField] private RawImage[] dashImages;
        [SerializeField] private RawImage dirtyOverlay;
        [SerializeField] private RawImage aimReticle;
        [SerializeField] private Texture2D aimTexture;
        [SerializeField] private Texture2D aimReadySheet;
        [SerializeField] private int aimReadyColumns = 5;
        [SerializeField] private int aimReadyRows = 5;
        [SerializeField] private RawImage baseItemSwatch;
        [SerializeField] private RawImage toppingItemSwatch;
        [SerializeField] private SpriteRenderer worldSwatchIcon;
        [SerializeField] private SpriteRenderer worldToppingIcon;
        [SerializeField] private float worldIconPixelsPerUnit = 180f;
        [SerializeField] private Image fullIceCreamIcon;
        [SerializeField] private RawImage fullIceCreamBackground;
        [SerializeField] private SpriteSheetAnimator mixAnimator;
        [SerializeField] private RawImage chargeIcon;
        [SerializeField] private SpriteSheetAnimator chargeAnimator;
        [SerializeField] private Image chargeSlider;
        [SerializeField] private Texture2D emptyIceCreamBackground;
        [SerializeField] private Texture2D readyIceCreamBackground;
        [SerializeField] private Texture2D mixSheet;
        [SerializeField] private Texture2D chargeSheetFull;
        [SerializeField] private Texture2D chargeSheetEmpty;
        [SerializeField] private float lowChargeThreshold = 0.4f;
        [SerializeField] private float highChargeThreshold = 0.7f;
        [SerializeField] private float sliderLerpSpeed = 8f;
        [SerializeField] private float readyBackgroundSpinSpeed = 90f;

        private bool aimingAtCustomer;
        private bool readyReticleActive;
        private HudIconMotion baseMotion;
        private HudIconMotion toppingMotion;
        private HudIconMotion iceCreamMotion;
        private float backgroundSpin;
        private RectTransform chargeSliderRect;
        private Vector2 chargeSliderRestPosition;
        private bool chargeSliderRestCaptured;
        private float displayedCharge01 = 1f;
        private int lastDashCharges = -1;
        private HudIconMotion[] dashMotions;
        private readonly Dictionary<Texture2D, Sprite> worldIconSprites =
            new Dictionary<Texture2D, Sprite>();
        private static readonly Color ChargeGreen =
            new Color(0.18f, 0.86f, 0.22f, 1f);
        private static readonly Color ChargeYellow =
            new Color(0.95f, 0.82f, 0.16f, 1f);
        private static readonly Color ChargeRed =
            new Color(0.9f, 0.16f, 0.12f, 1f);

        public void Configure(
            PlayerInventory playerInventory,
            PlayerController controller,
            Camera camera,
            int id,
            Rect viewport)
        {
            inventory = playerInventory;
            playerController = controller;
            playerCamera = camera;
            playerId = id;
        }

        public void BindHud(
            Text score,
            RawImage[] dashes,
            RawImage overlay,
            RawImage reticle,
            RawImage baseSwatch,
            RawImage toppingSwatch)
        {
            scoreText = score;
            dashImages = dashes;
            dirtyOverlay = overlay;
            aimReticle = reticle;
            baseItemSwatch = baseSwatch;
            toppingItemSwatch = toppingSwatch;
        }

        private void Awake()
        {
            if (inventory == null)
            {
                inventory = GetComponent<PlayerInventory>();
            }

            if (playerController == null)
            {
                playerController = GetComponent<PlayerController>();
            }

            if (weaponController == null)
            {
                weaponController = GetComponent<WeaponController>();
            }

            if (playerCamera == null)
            {
                playerCamera = GetComponentInChildren<Camera>();
            }

            HideWorldHeldIcons();
            BindGunHud();
            if (baseItemSwatch == null ||
                toppingItemSwatch == null ||
                dirtyOverlay == null)
            {
                Debug.LogWarning(
                    "Player " + playerId +
                    " HUD refs missing: baseItemSwatch=" +
                    (baseItemSwatch != null) +
                    ", toppingItemSwatch=" +
                    (toppingItemSwatch != null) +
                    ", dirtyOverlay=" +
                    (dirtyOverlay != null) +
                    ". Pickup can succeed while the HUD stays on its preset.",
                    this);
            }
        }

        private void Update()
        {
            aimingAtCustomer = false;
            if (playerCamera != null)
            {
                Ray aimRay =
                    playerCamera.ViewportPointToRay(
                        new Vector3(0.5f, 0.5f, 0f));
                if (Physics.Raycast(
                        aimRay,
                        out RaycastHit hit,
                        aimDistance))
                {
                    aimingAtCustomer =
                        hit.collider.GetComponentInParent<CustomerController>() !=
                        null;
                }
            }

            RefreshHud();
        }

        private void BindGunHud()
        {
            CaptureChargeSliderRest();
            baseMotion = GetMotion(baseItemSwatch);
            toppingMotion = GetMotion(toppingItemSwatch);
            iceCreamMotion = GetMotion(
                fullIceCreamIcon == null
                    ? null
                    : fullIceCreamIcon.transform);
            if (chargeAnimator != null)
            {
                chargeAnimator.Configure(chargeSheetFull, 4, 4);
            }

            if (mixAnimator != null)
            {
                mixAnimator.Configure(mixSheet, 5, 5);
                mixAnimator.SetLoop(false);
                mixAnimator.SetDriveFromProgress(true);
                mixAnimator.enabled = false;
            }
        }

        private void RefreshHud()
        {
            if (scoreText != null)
            {
                scoreText.text = ScoreManager.GetScore(playerId).ToString();
            }

            if (kingIndicator != null)
            {
                kingIndicator.SetActive(ScoreManager.HasLead(playerId));
            }

            RefreshDash();
            RefreshGunHud();
            RefreshWorldHeldIcons();
            RefreshReticle();

            if (dirtyOverlay != null)
            {
                bool showDirty =
                    playerController != null &&
                    playerController.ShowsDirtyOverlay;
                dirtyOverlay.enabled = showDirty;
                if (showDirty &&
                    GameController.Instance != null)
                {
                    Texture2D splash =
                        GameController.Instance.GetSplashTexture(
                            playerController.DirtySwatch);
                    if (splash != null)
                    {
                        dirtyOverlay.texture = splash;
                    }
                }
            }
        }

        private void RefreshDash()
        {
            if (dashImages == null || playerController == null)
            {
                return;
            }

            int charges = Mathf.Clamp(
                playerController.DashCharges,
                0,
                dashImages.Length);
            EnsureDashMotions();
            for (int i = 0; i < dashImages.Length; i++)
            {
                if (dashImages[i] == null)
                {
                    continue;
                }

                bool available = i < charges;
                bool wasAvailable =
                    lastDashCharges >= 0 && i < lastDashCharges;
                dashImages[i].gameObject.SetActive(available);
                Color color = dashImages[i].color;
                color.a = 1f;
                dashImages[i].color = color;
                if (available &&
                    lastDashCharges >= 0 &&
                    !wasAvailable &&
                    dashMotions != null &&
                    dashMotions[i] != null)
                {
                    dashMotions[i].PlayPop();
                }
            }

            lastDashCharges = charges;
        }

        private void EnsureDashMotions()
        {
            if (dashImages == null)
            {
                return;
            }

            if (dashMotions != null &&
                dashMotions.Length == dashImages.Length)
            {
                return;
            }

            dashMotions = new HudIconMotion[dashImages.Length];
            for (int i = 0; i < dashImages.Length; i++)
            {
                if (dashImages[i] == null)
                {
                    continue;
                }

                HudIconMotion motion =
                    dashImages[i].GetComponent<HudIconMotion>();
                if (motion == null)
                {
                    motion =
                        dashImages[i].gameObject.AddComponent<HudIconMotion>();
                }

                dashMotions[i] = motion;
            }
        }

        private void RefreshGunHud()
        {
            bool mixing =
                weaponController != null &&
                weaponController.IsMixing;
            bool revealReady = ShouldRevealReadyIceCream();
            GetGunIngredients(out IngredientDefinition baseIngredient,
                out IngredientDefinition topping);

            ApplyIngredientIcon(baseItemSwatch, baseMotion, baseIngredient);
            ApplyIngredientIcon(toppingItemSwatch, toppingMotion, topping);
            LogGunHudIfChanged(baseIngredient, topping);
            ApplyIceCreamIcon(revealReady);
            ApplyIceCreamBackground(mixing, revealReady);
            ApplyChargeIcon();
        }

        private bool ShouldRevealReadyIceCream()
        {
            if (weaponController == null)
            {
                return false;
            }

            if (weaponController.IsReady)
            {
                return true;
            }

            if (!weaponController.IsMixing || mixAnimator == null)
            {
                return false;
            }

            int lastFrame = mixAnimator.FrameCount - 1;
            float lastFrameProgress =
                mixAnimator.FrameCount <= 1
                    ? 1f
                    : lastFrame / (float)mixAnimator.FrameCount;
            return weaponController.MixProgress01 >= lastFrameProgress;
        }

        private void LateUpdate()
        {
            FaceWorldHeldIcons();
        }

        private void HideWorldHeldIcons()
        {
            ApplyWorldHeldIcon(worldSwatchIcon, null);
            ApplyWorldHeldIcon(worldToppingIcon, null);
        }

        private void RefreshWorldHeldIcons()
        {
            GetGunIngredients(
                out IngredientDefinition baseIngredient,
                out IngredientDefinition topping);

            ApplyWorldHeldIcon(worldSwatchIcon, baseIngredient);
            ApplyWorldHeldIcon(worldToppingIcon, topping);
        }

        private void ApplyWorldHeldIcon(
            SpriteRenderer iconRenderer,
            IngredientDefinition ingredient)
        {
            if (iconRenderer == null)
            {
                return;
            }

            Sprite sprite = GetWorldIconSprite(
                ingredient == null ? null : ingredient.Icon);
            iconRenderer.sprite = sprite;
            iconRenderer.enabled = sprite != null;
            iconRenderer.color = Color.white;
        }

        private Sprite GetWorldIconSprite(Texture2D texture)
        {
            if (texture == null)
            {
                return null;
            }

            if (worldIconSprites.TryGetValue(texture, out Sprite cached) &&
                cached != null)
            {
                return cached;
            }

            Sprite sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                Mathf.Max(1f, worldIconPixelsPerUnit));
            worldIconSprites[texture] = sprite;
            return sprite;
        }

        private void FaceWorldHeldIcons()
        {
            Camera facingCamera = GetOpponentCamera();
            FaceWorldHeldIcon(worldSwatchIcon, facingCamera);
            FaceWorldHeldIcon(worldToppingIcon, facingCamera);
        }

        private Camera GetOpponentCamera()
        {
            if (GameController.Instance == null)
            {
                return playerCamera;
            }

            PlayerController opponent =
                GameController.Instance.GetPlayer(playerId == 1 ? 2 : 1);
            if (opponent == null)
            {
                return playerCamera;
            }

            Camera opponentCamera =
                opponent.GetComponentInChildren<Camera>();
            return opponentCamera != null ? opponentCamera : playerCamera;
        }

        private static void FaceWorldHeldIcon(
            SpriteRenderer iconRenderer,
            Camera facingCamera)
        {
            if (iconRenderer == null ||
                !iconRenderer.enabled ||
                facingCamera == null)
            {
                return;
            }

            iconRenderer.transform.rotation =
                facingCamera.transform.rotation;
        }

        private void GetGunIngredients(
            out IngredientDefinition baseIngredient,
            out IngredientDefinition topping)
        {
            baseIngredient = null;
            topping = null;
            if (inventory != null)
            {
                baseIngredient = inventory.BaseIngredient;
                topping = inventory.Topping;
            }

            if (weaponController != null &&
                weaponController.IsMixing &&
                weaponController.PendingRecipe != null)
            {
                baseIngredient =
                    weaponController.PendingRecipe.BaseIngredient;
                topping = weaponController.PendingRecipe.Topping;
            }
        }

        private IngredientDefinition lastLoggedBase;
        private IngredientDefinition lastLoggedTopping;
        private bool loggedGunHud;

        private void LogGunHudIfChanged(
            IngredientDefinition baseIngredient,
            IngredientDefinition topping)
        {
            if (loggedGunHud &&
                lastLoggedBase == baseIngredient &&
                lastLoggedTopping == topping)
            {
                return;
            }

            loggedGunHud = true;
            lastLoggedBase = baseIngredient;
            lastLoggedTopping = topping;
            Debug.Log(
                "Player " + playerId +
                " HUD gun swatches: base=" +
                DescribeIngredient(baseIngredient) +
                ", topping=" +
                DescribeIngredient(topping) +
                ", baseSwatchBound=" + (baseItemSwatch != null) +
                ", toppingSwatchBound=" + (toppingItemSwatch != null),
                this);
        }

        private static string DescribeIngredient(
            IngredientDefinition ingredient)
        {
            return ingredient == null
                ? "empty"
                : ingredient.DisplayName + " (" + ingredient.IngredientId + ")";
        }

        private void ApplyIngredientIcon(
            RawImage swatch,
            HudIconMotion motion,
            IngredientDefinition ingredient)
        {
            if (swatch == null)
            {
                return;
            }

            bool hasItem = ingredient != null && ingredient.Icon != null;
            swatch.enabled = hasItem;
            if (hasItem)
            {
                swatch.texture = ingredient.Icon;
                swatch.color = Color.white;
            }

            if (motion != null)
            {
                motion.SetPlaying(hasItem);
            }
        }

        private void ApplyIceCreamIcon(bool revealReady)
        {
            if (fullIceCreamIcon == null)
            {
                return;
            }

            IceCreamRecipe recipe =
                weaponController == null
                    ? null
                    : weaponController.DisplayRecipe;
            Sprite icon =
                revealReady && recipe != null
                    ? recipe.Icon
                    : null;
            fullIceCreamIcon.enabled = icon != null;
            fullIceCreamIcon.sprite = icon;
            fullIceCreamIcon.preserveAspect = true;
            if (iceCreamMotion != null)
            {
                iceCreamMotion.SetPlaying(icon != null);
            }
        }

        private void ApplyIceCreamBackground(bool mixing, bool revealReady)
        {
            if (fullIceCreamBackground == null)
            {
                return;
            }

            bool playMix = mixing && !revealReady && mixAnimator != null;
            if (mixAnimator != null)
            {
                mixAnimator.enabled = playMix;
            }

            if (playMix)
            {
                mixAnimator.SetDriveFromProgress(true);
                mixAnimator.SetSpriteSheet(mixSheet);
                mixAnimator.SetProgress(weaponController.MixProgress01);
                backgroundSpin = 0f;
                fullIceCreamBackground.rectTransform.localRotation =
                    Quaternion.identity;
                return;
            }

            Texture2D background = revealReady
                ? readyIceCreamBackground
                : emptyIceCreamBackground;
            if (background != null)
            {
                fullIceCreamBackground.texture = background;
            }

            fullIceCreamBackground.uvRect = new Rect(0f, 0f, 1f, 1f);

            RectTransform rect =
                fullIceCreamBackground.rectTransform;
            if (revealReady)
            {
                backgroundSpin +=
                    readyBackgroundSpinSpeed * Time.deltaTime;
                rect.localRotation =
                    Quaternion.Euler(0f, 0f, backgroundSpin);
            }
            else
            {
                backgroundSpin = 0f;
                rect.localRotation = Quaternion.identity;
            }
        }

        private void ApplyChargeIcon()
        {
            if (weaponController == null)
            {
                return;
            }

            displayedCharge01 = Mathf.Lerp(
                displayedCharge01,
                weaponController.GunCharge01,
                1f - Mathf.Exp(-sliderLerpSpeed * Time.deltaTime));

            if (chargeAnimator != null)
            {
                bool lowCharge =
                    weaponController.GunCharge01 < lowChargeThreshold;
                Texture2D sheet = lowCharge
                    ? chargeSheetEmpty
                    : chargeSheetFull;
                chargeAnimator.SetSpriteSheet(sheet);
            }

            ApplyChargeSlider();
        }

        private void CaptureChargeSliderRest()
        {
            if (chargeSlider == null)
            {
                return;
            }

            chargeSliderRect = chargeSlider.rectTransform;
            chargeSliderRestPosition = chargeSliderRect.anchoredPosition;
            chargeSliderRestCaptured = true;
            chargeSlider.type = Image.Type.Filled;
            chargeSlider.fillMethod = Image.FillMethod.Horizontal;
            chargeSlider.fillOrigin = (int)Image.OriginHorizontal.Right;
        }

        private void ApplyChargeSlider()
        {
            if (chargeSlider == null)
            {
                return;
            }

            if (!chargeSliderRestCaptured)
            {
                CaptureChargeSliderRest();
            }

            chargeSlider.fillAmount = displayedCharge01;
            chargeSlider.color = EvaluateChargeColor(displayedCharge01);

            if (chargeSliderRect == null)
            {
                return;
            }

            float width = chargeSliderRect.rect.width;
            float leftShift = width * (1f - displayedCharge01);
            chargeSliderRect.anchoredPosition = new Vector2(
                chargeSliderRestPosition.x - leftShift,
                chargeSliderRestPosition.y);
        }

        private Color EvaluateChargeColor(float charge01)
        {
            if (charge01 >= highChargeThreshold)
            {
                return ChargeGreen;
            }

            if (charge01 >= lowChargeThreshold)
            {
                float t =
                    (charge01 - lowChargeThreshold) /
                    Mathf.Max(0.0001f, highChargeThreshold - lowChargeThreshold);
                return Color.Lerp(ChargeYellow, ChargeGreen, t);
            }

            float redT =
                charge01 / Mathf.Max(0.0001f, lowChargeThreshold);
            return Color.Lerp(ChargeRed, ChargeYellow, redT);
        }

        private void RefreshReticle()
        {
            if (aimReticle == null)
            {
                return;
            }

            bool ready =
                weaponController != null &&
                weaponController.IsReady;
            SpriteSheetAnimator animator =
                aimReticle.GetComponent<SpriteSheetAnimator>();
            if (ready && aimReadySheet != null)
            {
                if (animator == null)
                {
                    animator =
                        aimReticle.gameObject.AddComponent<SpriteSheetAnimator>();
                }

                if (!readyReticleActive)
                {
                    animator.enabled = true;
                    animator.Configure(
                        aimReadySheet,
                        aimReadyColumns,
                        aimReadyRows);
                    animator.SetLoop(true);
                    readyReticleActive = true;
                }
            }
            else
            {
                readyReticleActive = false;
                if (animator != null)
                {
                    animator.enabled = false;
                }

                if (aimTexture != null)
                {
                    aimReticle.texture = aimTexture;
                }

                aimReticle.uvRect = new Rect(0f, 0f, 1f, 1f);
            }

            aimReticle.enabled = true;
            aimReticle.color = Color.white;
        }

        private static HudIconMotion GetMotion(Component target)
        {
            return target == null
                ? null
                : GetMotion(target.transform);
        }

        private static HudIconMotion GetMotion(Transform target)
        {
            return target == null
                ? null
                : target.GetComponent<HudIconMotion>();
        }
    }
}
