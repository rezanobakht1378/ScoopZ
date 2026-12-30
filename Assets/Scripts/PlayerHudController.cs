using System.Collections.Generic;
using TMPro;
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
        [SerializeField] private TMP_Text scoreText;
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
        [SerializeField] private float pickupFlyDuration = 0.45f;
        [SerializeField] private float pickupFlyStartSize = 160f;
        [SerializeField] private int splashColumns = 4;
        [SerializeField] private int splashRows = 4;
        [SerializeField] private float splashFramesPerSecond = 18f;

        private bool aimingAtCustomer;
        private bool readyReticleActive;
        private bool dirtyOverlayVisible;
        private IngredientDefinition lastDirtySwatch;
        private SpriteSheetAnimator splashAnimator;
        private PlayerPickupController pickupController;
        private readonly List<PickupFly> pickupFlies =
            new List<PickupFly>();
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

        public void ResetForNewMatch()
        {
            displayedCharge01 = 1f;
            readyReticleActive = false;
            dirtyOverlayVisible = false;
            lastDirtySwatch = null;
            RefreshReticle();
            RefreshGunHud();
            RefreshSplashOverlay();
        }

        public void BindHud(
            TMP_Text score,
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

            if (pickupController == null)
            {
                pickupController =
                    GetComponent<PlayerPickupController>();
            }

            HideWorldHeldIcons();
            BindGunHud();
            RefreshReticle();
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

        private void OnEnable()
        {
            if (pickupController == null)
            {
                pickupController =
                    GetComponent<PlayerPickupController>();
            }

            if (pickupController == null)
            {
                return;
            }

            pickupController.IngredientCollected -= HandleIngredientCollected;
            pickupController.IngredientCollected += HandleIngredientCollected;
            pickupController.IceCreamCollected -= HandleIceCreamCollected;
            pickupController.IceCreamCollected += HandleIceCreamCollected;
        }

        private void OnDisable()
        {
            if (pickupController == null)
            {
                return;
            }

            pickupController.IngredientCollected -= HandleIngredientCollected;
            pickupController.IceCreamCollected -= HandleIceCreamCollected;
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

            RefreshSplashOverlay();
        }

        private void RefreshSplashOverlay()
        {
            if (dirtyOverlay == null)
            {
                return;
            }

            bool showDirty =
                playerController != null &&
                playerController.ShowsDirtyOverlay;
            IngredientDefinition swatch =
                playerController == null
                    ? null
                    : playerController.DirtySwatch;
            if (!showDirty)
            {
                dirtyOverlay.enabled = false;
                if (splashAnimator != null)
                {
                    splashAnimator.enabled = false;
                }

                dirtyOverlayVisible = false;
                lastDirtySwatch = null;
                return;
            }

            dirtyOverlay.enabled = true;
            if (!dirtyOverlayVisible || lastDirtySwatch != swatch)
            {
                PlaySplashAnimation(swatch);
            }

            dirtyOverlayVisible = true;
            lastDirtySwatch = swatch;
        }

        private void PlaySplashAnimation(IngredientDefinition swatch)
        {
            if (dirtyOverlay == null ||
                GameController.Instance == null)
            {
                return;
            }

            Texture2D splash =
                GameController.Instance.GetSplashTexture(swatch);
            if (splash == null)
            {
                return;
            }

            if (splashAnimator == null)
            {
                splashAnimator =
                    dirtyOverlay.GetComponent<SpriteSheetAnimator>();
            }

            if (splashAnimator == null)
            {
                splashAnimator =
                    dirtyOverlay.gameObject.AddComponent<SpriteSheetAnimator>();
            }

            dirtyOverlay.texture = splash;
            dirtyOverlay.uvRect = new Rect(0f, 0f, 1f, 1f);
            splashAnimator.enabled = true;
            splashAnimator.SetLoop(false);
            splashAnimator.SetKeyBlackBackground(false);
            splashAnimator.SetFramesPerSecond(splashFramesPerSecond);
            splashAnimator.Configure(
                splash,
                splashColumns,
                splashRows);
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

            ApplyIngredientIcon(
                baseItemSwatch,
                baseMotion,
                IsFlyingTo(baseItemSwatch) ? null : baseIngredient);
            ApplyIngredientIcon(
                toppingItemSwatch,
                toppingMotion,
                IsFlyingTo(toppingItemSwatch) ? null : topping);
            LogGunHudIfChanged(baseIngredient, topping);
            ApplyIceCreamIcon(revealReady && !IsFlyingTo(fullIceCreamIcon));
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
            UpdatePickupFlies();
            RefreshReticle();
        }

        private void HandleIngredientCollected(
            IngredientDefinition ingredient)
        {
            if (ingredient == null)
            {
                return;
            }

            RectTransform destination =
                ingredient.Category == IngredientCategory.Base
                    ? baseItemSwatch == null
                        ? null
                        : baseItemSwatch.rectTransform
                    : toppingItemSwatch == null
                        ? null
                        : toppingItemSwatch.rectTransform;
            BeginPickupFly(
                destination,
                ingredient.Icon,
                null);
        }

        private void HandleIceCreamCollected(IceCreamRecipe recipe)
        {
            if (recipe == null || fullIceCreamIcon == null)
            {
                return;
            }

            BeginPickupFly(
                fullIceCreamIcon.rectTransform,
                null,
                recipe.Icon);
        }

        private void BeginPickupFly(
            RectTransform destination,
            Texture2D texture,
            Sprite sprite)
        {
            if (destination == null ||
                (texture == null && sprite == null))
            {
                return;
            }

            RectTransform hudRoot = GetPickupFlyRoot();
            if (hudRoot == null)
            {
                return;
            }

            PickupFly fly = CreatePickupFly(hudRoot);
            fly.destination = destination;
            fly.texture = texture;
            fly.sprite = sprite;
            fly.elapsed = 0f;
            fly.active = true;
            fly.startSize = Vector2.one * Mathf.Max(24f, pickupFlyStartSize);
            fly.endSize = destination.rect.size;
            fly.startPosition = GetHudLocalPoint(
                hudRoot,
                aimReticle == null
                    ? hudRoot
                    : aimReticle.rectTransform);
            fly.endPosition = GetHudLocalPoint(hudRoot, destination);

            if (fly.rawImage != null)
            {
                fly.rawImage.enabled = texture != null || sprite != null;
                if (texture != null)
                {
                    fly.rawImage.texture = texture;
                    fly.rawImage.uvRect = new Rect(0f, 0f, 1f, 1f);
                }
                else if (sprite != null && sprite.texture != null)
                {
                    Texture2D spriteTexture = sprite.texture;
                    Rect spriteRect = sprite.textureRect;
                    fly.rawImage.texture = spriteTexture;
                    fly.rawImage.uvRect = new Rect(
                        spriteRect.x / spriteTexture.width,
                        spriteRect.y / spriteTexture.height,
                        spriteRect.width / spriteTexture.width,
                        spriteRect.height / spriteTexture.height);
                }
            }

            fly.rect.anchoredPosition = fly.startPosition;
            fly.rect.sizeDelta = fly.startSize;
            fly.rect.localScale = Vector3.one;
            fly.rect.gameObject.SetActive(true);
            pickupFlies.Add(fly);
        }

        private void UpdatePickupFlies()
        {
            float duration = Mathf.Max(0.05f, pickupFlyDuration);
            for (int i = pickupFlies.Count - 1; i >= 0; i--)
            {
                PickupFly fly = pickupFlies[i];
                if (fly == null || fly.rect == null || !fly.active)
                {
                    pickupFlies.RemoveAt(i);
                    continue;
                }

                fly.elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(fly.elapsed / duration);
                float eased = t * t * (3f - 2f * t);
                fly.rect.anchoredPosition = Vector2.Lerp(
                    fly.startPosition,
                    fly.endPosition,
                    eased);
                fly.rect.sizeDelta = Vector2.Lerp(
                    fly.startSize,
                    fly.endSize,
                    eased);
                if (t < 1f)
                {
                    continue;
                }

                fly.active = false;
                fly.rect.gameObject.SetActive(false);
                pickupFlies.RemoveAt(i);
                HudIconMotion motion = GetMotion(fly.destination);
                if (motion != null)
                {
                    motion.PlayPop();
                }
            }
        }

        private bool IsFlyingTo(Component destination)
        {
            if (destination == null)
            {
                return false;
            }

            RectTransform rect = destination.transform as RectTransform;
            for (int i = 0; i < pickupFlies.Count; i++)
            {
                PickupFly fly = pickupFlies[i];
                if (fly != null &&
                    fly.active &&
                    fly.destination == rect)
                {
                    return true;
                }
            }

            return false;
        }

        private RectTransform GetPickupFlyRoot()
        {
            if (aimReticle != null)
            {
                return aimReticle.rectTransform.parent as RectTransform;
            }

            if (baseItemSwatch != null)
            {
                Canvas canvas =
                    baseItemSwatch.GetComponentInParent<Canvas>();
                return canvas == null
                    ? null
                    : canvas.transform as RectTransform;
            }

            return null;
        }

        private PickupFly CreatePickupFly(RectTransform hudRoot)
        {
            GameObject flyObject = new GameObject("Pickup Fly Icon");
            RectTransform rect = flyObject.AddComponent<RectTransform>();
            rect.SetParent(hudRoot, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            RawImage rawImage = flyObject.AddComponent<RawImage>();
            rawImage.raycastTarget = false;
            flyObject.SetActive(false);
            return new PickupFly
            {
                rect = rect,
                rawImage = rawImage
            };
        }

        private static Vector2 GetHudLocalPoint(
            RectTransform hudRoot,
            RectTransform target)
        {
            if (hudRoot == null || target == null)
            {
                return Vector2.zero;
            }

            Vector3 world = target.TransformPoint(target.rect.center);
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(
                null,
                world);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                hudRoot,
                screen,
                null,
                out Vector2 localPoint);
            return localPoint;
        }

        private sealed class PickupFly
        {
            public RectTransform rect;
            public RawImage rawImage;
            public RectTransform destination;
            public Texture2D texture;
            public Sprite sprite;
            public Vector2 startPosition;
            public Vector2 endPosition;
            public Vector2 startSize;
            public Vector2 endSize;
            public float elapsed;
            public bool active;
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
            if (ready && aimReadySheet != null)
            {
                ShowReadyReticle();
            }
            else
            {
                ShowIdleAimReticle();
            }

            aimReticle.enabled = true;
            aimReticle.color = Color.white;
        }

        private void ShowReadyReticle()
        {
            SpriteSheetAnimator animator =
                aimReticle.GetComponent<SpriteSheetAnimator>();
            if (animator == null)
            {
                animator =
                    aimReticle.gameObject.AddComponent<SpriteSheetAnimator>();
                animator.enabled = false;
            }

            if (!readyReticleActive)
            {
                animator.Configure(
                    aimReadySheet,
                    aimReadyColumns,
                    aimReadyRows);
                animator.SetLoop(true);
                animator.enabled = true;
                readyReticleActive = true;
            }
        }

        private void ShowIdleAimReticle()
        {
            readyReticleActive = false;
            SpriteSheetAnimator[] animators =
                aimReticle.GetComponents<SpriteSheetAnimator>();
            for (int i = 0; i < animators.Length; i++)
            {
                if (animators[i] != null)
                {
                    animators[i].StopAndDetach();
                }
            }

            if (aimTexture != null)
            {
                aimReticle.texture = aimTexture;
            }

            aimReticle.uvRect = new Rect(0f, 0f, 1f, 1f);
            aimReticle.material = null;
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
