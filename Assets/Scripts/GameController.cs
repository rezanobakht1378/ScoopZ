using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Serialization;

namespace ScoopZ
{
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SplitScreenManager))]
    public sealed class GameController : MonoBehaviour
    {
        public static GameController Instance { get; private set; }

        [Header("Players")]
        [SerializeField] private PlayerController playerOne;
        [SerializeField] private PlayerController playerTwo;
        [SerializeField] private Camera playerOneCamera;
        [SerializeField] private Camera playerTwoCamera;
        [SerializeField] private Transform playerOneBase;
        [SerializeField] private Transform playerTwoBase;
        [SerializeField] private PlayerIdentityIcon playerOneIcon;
        [SerializeField] private PlayerIdentityIcon playerTwoIcon;
        [SerializeField] private GameObject playerVisualPrefab;
        [SerializeField] private Vector3 playerVisualLocalPosition =
            Vector3.zero;
        [SerializeField] private Vector3 playerVisualLocalEuler =
            Vector3.zero;
        [SerializeField] private float playerVisualScale = 1f;
        [SerializeField] private RuntimeAnimatorController playerWalkController;

        [Header("Systems")]
        [SerializeField] private MatchTimer matchTimer;
        [SerializeField] private CustomerSpawner customerSpawner;
        [SerializeField] private OrderGenerator orderGenerator;
        [SerializeField] private IngredientSpawner ingredientSpawner;
        [SerializeField] private ArenaGround arenaGround;
        [SerializeField] private MinimapFieldMap fieldMap;
        [SerializeField] private AudioController audioController;
        [SerializeField] private PlayerHitHandler playerHitHandler;

        [System.Serializable]
        public struct RecipeDisplayEntry
        {
            public IceCreamRecipe Recipe;
            public GameObject Prefab;
        }

        [Header("Customer Orders")]
        [SerializeField] private RecipeDisplayEntry[] recipeDisplays;

        [Header("Match")]
        [SerializeField] private float matchDuration = 120f;
        [SerializeField] private float overtimeDuration = 60f;
        [SerializeField] private float warmupStartSeconds = 30f;
        [SerializeField] private float warmupCustomerSpeedBonus = 0.35f;
        [SerializeField] private float warmupPlayerSpeedBonus = 0.25f;
        [SerializeField] private float ingredientSpoilSeconds = 20f;
        [SerializeField] private float fullIceCreamSpoilSeconds = 20f;
        [SerializeField] private float warmupSpoilSpeed = 1.5f;
        [SerializeField] private int warmupMaxCustomers = 6;
        [SerializeField] private float warmupCustomerSpawnInterval = 6f;
        [SerializeField] private float warmupChargeBonus = 0.4f;

        [Header("Arena")]
        [SerializeField] private Vector2 arenaMin = new Vector2(-18f, -18f);
        [SerializeField] private Vector2 arenaMax = new Vector2(18f, 18f);
        [SerializeField] private int ingredientCopiesPerCustomer = 2;
        [SerializeField] private float ingredientSpawnSpacing = 2.2f;
        [SerializeField] private float ingredientScale = 1f;
        [SerializeField] private float ingredientSpawnHeight = 0.6f;
        [SerializeField] private float ingredientAreaScale = 0.8f;

        [Header("Customers")]
        [SerializeField] private int maxCustomers = 4;
        [SerializeField] private float customerSpawnInterval = 8f;
        [FormerlySerializedAs("customerMoveSpeed")]
        [SerializeField] private float customerMoveSpeedMin = 1.2f;
        [SerializeField] private float customerMoveSpeedMax = 2f;
        [SerializeField] private float minimumSpawnDistanceFromPlayers = 3f;
        [SerializeField] private float customerAreaScale = 1f;
        [SerializeField] private Texture2D customerFeedbackSheet;
        [SerializeField] private float customerFeedbackSize = 0.9f;
        [SerializeField] private Vector3 customerFeedbackOffset =
            new Vector3(0f, 2.6f, 0f);

        [Header("Orders")]
        [SerializeField] private RecipeBook recipeBook;
        [SerializeField] private bool avoidRepeatingOrders = true;

        [Header("Player Rules")]
        [SerializeField] private float playerMoveSpeed = 5f;
        [SerializeField] private float pickupDistance = 3f;
        [SerializeField] private float pickupPromptHeight = 0.45f;
        [SerializeField] private Sprite pickupKeyboardPlayerOne;
        [SerializeField] private Sprite pickupKeyboardPlayerTwo;
        [SerializeField] private Sprite pickupJoystick;
        [SerializeField] private Sprite pickupSlash;
        [SerializeField] private Texture2D bananaSplash;
        [SerializeField] private Texture2D chocolateSplash;
        [SerializeField] private Texture2D strawberrySplash;
        [SerializeField] private Texture2DArray lowChargeFeedback;
        [SerializeField] private Texture2DArray chargingGunFeedback;
        [SerializeField] private Texture2D baseChargeLocation;
        [SerializeField] private float projectileSpeed = 18f;
        [SerializeField] private float lookYawSpeed = 90f;
        [SerializeField] private float lookPitchSpeed = 90f;
        [SerializeField] private float maxLookUp = 60f;
        [SerializeField] private float maxLookDown = 60f;
        [SerializeField] private float gunMaxCharge = 100f;
        [FormerlySerializedAs("gunBaseCharge")]
        [SerializeField] private float gunChargeRate = 8f;
        [SerializeField] private float gunChargeRange = 6f;
        [SerializeField] private float ingredientShotCost = 12f;
        [SerializeField] private float iceCreamShotCost = 28f;
        [SerializeField] private float mixDuration = 1.5f;

        [Header("Player Hits")]
        [SerializeField] private float playerHitDropDistance = 3f;
        [SerializeField] private float iceCreamHitStunDuration = 5f;

        private IceCreamRecipe lastRecipe;
        private bool matchActive;
        private Vector3 playerOneStartPosition;
        private Vector3 playerTwoStartPosition;
        private Quaternion playerOneStartRotation;
        private Quaternion playerTwoStartRotation;

        public bool IsMatchActive => matchActive;

        public PlayerController PlayerOne => playerOne;
        public PlayerController PlayerTwo => playerTwo;
        public Camera PlayerOneCamera => playerOneCamera;
        public Camera PlayerTwoCamera => playerTwoCamera;
        public Vector2 ArenaMin => arenaMin;
        public Vector2 ArenaMax => arenaMax;
        public RecipeBook RecipeBook => recipeBook;
        public AudioController Audio => audioController;
        public IngredientSpawner Ingredients => ingredientSpawner;
        public ArenaGround Ground => arenaGround;
        public float IceCreamHitStunDuration => iceCreamHitStunDuration;
        public float WarmupStartSeconds =>
            Mathf.Max(0f, warmupStartSeconds);
        public bool IsWarmupActive
        {
            get
            {
                if (!matchActive || matchTimer == null)
                {
                    return false;
                }

                if (matchTimer.CurrentSession ==
                    MatchTimer.SessionType.Overtime)
                {
                    return matchTimer.IsRunning;
                }

                if (matchTimer.CurrentSession !=
                    MatchTimer.SessionType.MainMatch)
                {
                    return false;
                }

                return matchTimer.IsRunning &&
                       matchTimer.RemainingSeconds <= WarmupStartSeconds;
            }
        }
        public float IngredientSpoilSeconds =>
            Mathf.Max(0.1f, ingredientSpoilSeconds);
        public float FullIceCreamSpoilSeconds =>
            Mathf.Max(0.1f, fullIceCreamSpoilSeconds);
        public float SpoilSpeedMultiplier =>
            IsWarmupActive
                ? Mathf.Max(1f, warmupSpoilSpeed)
                : 1f;
        public float WarmupCustomerSpeedMultiplier =>
            IsWarmupActive
                ? 1f + Mathf.Max(0f, warmupCustomerSpeedBonus)
                : 1f;
        public float WarmupPlayerSpeedMultiplier =>
            IsWarmupActive
                ? 1f + Mathf.Max(0f, warmupPlayerSpeedBonus)
                : 1f;
        public int CurrentMaxCustomers =>
            IsWarmupActive
                ? Mathf.Max(1, warmupMaxCustomers)
                : Mathf.Max(1, maxCustomers);
        public float CurrentCustomerSpawnInterval =>
            IsWarmupActive
                ? Mathf.Max(0.1f, warmupCustomerSpawnInterval)
                : Mathf.Max(0.1f, customerSpawnInterval);
        public float WarmupChargeMultiplier =>
            IsWarmupActive
                ? 1f + Mathf.Max(0f, warmupChargeBonus)
                : 1f;
        public bool IsPanAttackPlaying
        {
            get
            {
                if (customerSpawner == null)
                {
                    return false;
                }

                var customers = customerSpawner.ActiveCustomers;
                if (customers == null)
                {
                    return false;
                }

                for (int i = 0; i < customers.Count; i++)
                {
                    CustomerController customer = customers[i];
                    if (customer != null && customer.IsPanAttacking)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public GameObject GetRecipeDisplayPrefab(IceCreamRecipe recipe)
        {
            if (recipe == null || recipeDisplays == null)
            {
                return null;
            }

            for (int i = 0; i < recipeDisplays.Length; i++)
            {
                if (recipeDisplays[i].Recipe == recipe)
                {
                    return recipeDisplays[i].Prefab;
                }
            }

            return null;
        }

        private void Awake()
        {
            Instance = this;

            SplitScreenManager splitScreenManager =
                GetComponent<SplitScreenManager>();
            splitScreenManager.Initialize(playerOneCamera, playerTwoCamera);
            if (!splitScreenManager.Configure())
            {
                enabled = false;
                return;
            }

            if (playerOne == null || playerTwo == null)
            {
                Debug.LogError(
                    "GameController requires both PlayerController references.",
                    this);
                enabled = false;
                return;
            }

            ScoreManager.Reset();
            MatchStats.Reset();
            ApplyMatchSettings();
            ApplyCustomerSettings();
            ApplyOrderSettings();
            ApplyIngredientSettings();
            ApplyHitSettings();
            SnapPlayersToGround();
            CachePlayerStartPoses();
            ApplyPlayerSettings(playerOne);
            ApplyPlayerSettings(playerTwo);
            ApplyLookSettings(playerOneCamera);
            ApplyLookSettings(playerTwoCamera);
            ApplyPromptCameraMasks();
            ApplyChargeVfxCameraMasks();
            ApplyPlayerVisuals();
            EnsureChargeBaseVfx();
            ApplyIdentityIcons();
            EnableCameraPostProcessing(playerOneCamera);
            EnableCameraPostProcessing(playerTwoCamera);
        }

        public void EndMatch()
        {
            matchActive = false;
            if (matchTimer != null)
            {
                matchTimer.ResetTimer();
            }
        }

        public void PrepareRematch()
        {
            matchActive = false;
            ScoreManager.Reset();
            MatchStats.Reset();
            if (customerSpawner != null)
            {
                customerSpawner.ResetSpawner();
            }

            if (ingredientSpawner != null)
            {
                ingredientSpawner.ResetSpawner();
            }

            ClearPlayerInventory(playerOne);
            ClearPlayerInventory(playerTwo);
            ResetPlayersForNewMatch();
            RestorePlayerStartPose(playerOne, playerOneStartPosition, playerOneStartRotation);
            RestorePlayerStartPose(playerTwo, playerTwoStartPosition, playerTwoStartRotation);
            if (matchTimer != null)
            {
                matchTimer.ResetTimer();
            }
        }

        public void StartMatch()
        {
            if (matchActive)
            {
                return;
            }

            matchActive = true;
            ScoreManager.Reset();
            MatchStats.Reset();
            ResetPlayersForNewMatch();
            if (matchTimer != null)
            {
                matchTimer.StartMainMatch();
            }

            if (audioController != null)
            {
                audioController.PlayMatchBackground();
            }

            if (customerSpawner != null)
            {
                customerSpawner.BeginMatch();
            }
        }

        public void StartOvertime()
        {
            if (!matchActive || matchTimer == null)
            {
                return;
            }

            matchTimer.StartOvertime();
        }

        public Texture2D GetSplashTexture(IngredientDefinition swatch)
        {
            string swatchId =
                swatch == null ? string.Empty : swatch.IngredientId;
            string swatchName =
                swatch == null ? "none" : swatch.DisplayName;
            Texture2D splash = bananaSplash;
            string splashName = "Banana Spalsh";
            string reason =
                "defaulted to banana because the hit swatch was empty or not chocolate/strawberry";

            if (swatch != null &&
                IsSwatch(swatch, "Chocolate"))
            {
                splash = chocolateSplash;
                splashName = "Chocolate Splash";
                reason = "hit swatch id/name matched Chocolate";
            }
            else if (swatch != null &&
                     IsSwatch(swatch, "Strawberry"))
            {
                splash = strawberrySplash;
                splashName = "Strawberry Spalsh";
                reason = "hit swatch id/name matched Strawberry";
            }
            else if (swatch != null &&
                     IsSwatch(swatch, "Banana"))
            {
                splash = bananaSplash;
                splashName = "Banana Spalsh";
                reason = "hit swatch id/name matched Banana";
            }

            Debug.Log(
                "Splash select: swatchId='" + swatchId +
                "', swatchName='" + swatchName +
                "', texture='" + splashName +
                "', assigned=" + (splash != null) +
                ", reason=" + reason +
                ". bananaSplash=" + DescribeTexture(bananaSplash) +
                ", chocolateSplash=" + DescribeTexture(chocolateSplash) +
                ", strawberrySplash=" + DescribeTexture(strawberrySplash),
                this);
            return splash;
        }

        private static bool IsSwatch(
            IngredientDefinition swatch,
            string expected)
        {
            return string.Equals(
                       swatch.IngredientId,
                       expected,
                       System.StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(
                       swatch.DisplayName,
                       expected,
                       System.StringComparison.OrdinalIgnoreCase) ||
                   swatch.DisplayName.IndexOf(
                       expected,
                       System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string DescribeTexture(Texture2D texture)
        {
            return texture == null ? "MISSING" : texture.name;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public PlayerController GetPlayer(int playerId)
        {
            if (playerOne != null && playerOne.PlayerId == playerId)
            {
                return playerOne;
            }

            if (playerTwo != null && playerTwo.PlayerId == playerId)
            {
                return playerTwo;
            }

            return null;
        }

        public bool TryCreateOrder(out CustomerOrder order)
        {
            order = default;

            RecipeBook book = recipeBook;
            if (book == null || book.Recipes.Count == 0)
            {
                Debug.LogError(
                    "GameController requires a non-empty RecipeBook.",
                    this);
                return false;
            }

            IceCreamRecipe recipe = PickRecipe(book);
            if (recipe == null)
            {
                Debug.LogError(
                    "RecipeBook contains a null recipe.",
                    this);
                return false;
            }

            lastRecipe = recipe;
            order = new CustomerOrder
            {
                Recipe = recipe
            };
            return order.IsValid;
        }

        private IceCreamRecipe PickRecipe(RecipeBook book)
        {
            int recipeCount = book.Recipes.Count;
            if (!avoidRepeatingOrders ||
                lastRecipe == null ||
                recipeCount == 1)
            {
                return book.Recipes[Random.Range(0, recipeCount)];
            }

            for (int attempt = 0; attempt < 8; attempt++)
            {
                IceCreamRecipe candidate =
                    book.Recipes[Random.Range(0, recipeCount)];
                if (candidate != null && candidate != lastRecipe)
                {
                    return candidate;
                }
            }

            for (int i = 0; i < recipeCount; i++)
            {
                IceCreamRecipe candidate = book.Recipes[i];
                if (candidate != null && candidate != lastRecipe)
                {
                    return candidate;
                }
            }

            return lastRecipe;
        }

        private void ApplyMatchSettings()
        {
            if (matchTimer != null)
            {
                matchTimer.Configure(
                    matchDuration,
                    overtimeDuration);
            }
        }

        private void ApplyCustomerSettings()
        {
            if (customerSpawner == null)
            {
                return;
            }

            customerSpawner.ApplyRules(
                maxCustomers,
                customerSpawnInterval,
                customerMoveSpeedMin,
                customerMoveSpeedMax,
                minimumSpawnDistanceFromPlayers,
                arenaMin,
                arenaMax);
            customerSpawner.ConfigureGround(arenaGround);
            customerSpawner.ConfigureField(fieldMap, customerAreaScale);
            customerSpawner.ConfigureFeedback(
                customerFeedbackSheet,
                customerFeedbackSize,
                customerFeedbackOffset);
        }

        private void ApplyOrderSettings()
        {
            if (orderGenerator != null && recipeBook != null)
            {
                orderGenerator.Configure(recipeBook);
            }
        }

        private void ApplyHitSettings()
        {
            if (playerHitHandler == null)
            {
                return;
            }

            playerHitHandler.Configure(
                ingredientSpawner,
                arenaGround,
                audioController,
                playerHitDropDistance,
                iceCreamHitStunDuration,
                ingredientSpawnHeight);
        }

        private void ApplyIngredientSettings()
        {
            if (ingredientSpawner == null)
            {
                return;
            }

            ingredientSpawner.ApplyRules(
                arenaGround,
                arenaMin,
                arenaMax,
                ingredientCopiesPerCustomer,
                ingredientSpawnSpacing);
            ingredientSpawner.ApplyPresentation(
                ingredientScale,
                ingredientSpawnHeight);
            ingredientSpawner.ConfigureField(fieldMap, ingredientAreaScale);
        }

        private void ApplyIdentityIcons()
        {
            if (playerOneIcon != null)
            {
                playerOneIcon.Configure(playerTwoCamera, null);
            }

            if (playerTwoIcon != null)
            {
                playerTwoIcon.Configure(playerOneCamera, null);
            }
        }

        private void ApplyPlayerVisuals()
        {
            EnsurePlayerVisual(playerOne, 1);
            EnsurePlayerVisual(playerTwo, 2);
            ApplyBodyCameraMasks();
        }

        private void EnsurePlayerVisual(
            PlayerController player,
            int playerId)
        {
            if (player == null)
            {
                return;
            }

            Transform existing = player.transform.Find("Player Visual");
            GameObject visual = existing == null
                ? null
                : existing.gameObject;
            if (visual == null)
            {
                if (playerVisualPrefab == null)
                {
                    Debug.LogError(
                        "Player " + playerId +
                        " visual prefab is missing, so no body was created.",
                        this);
                    return;
                }

                visual = Instantiate(playerVisualPrefab, player.transform);
            }
            visual.name = "Player Visual";
            visual.transform.localPosition = playerVisualLocalPosition;
            visual.transform.localRotation =
                Quaternion.Euler(playerVisualLocalEuler);
            visual.transform.localScale =
                Vector3.one * Mathf.Max(0.01f, playerVisualScale);

            int layer = LayerMask.NameToLayer(
                playerId == 2 ? "Player 2 Body" : "Player 1 Body");
            if (layer >= 0)
            {
                SetLayerRecursively(visual.transform, layer);
            }

            Animator animator = visual.GetComponent<Animator>();
            if (animator == null)
            {
                animator = visual.GetComponentInChildren<Animator>(true);
            }

            if (animator == null)
            {
                animator = visual.AddComponent<Animator>();
            }

            StripVisualControllers(visual);
            player.ConfigureVisual(animator, playerWalkController);
        }

        private static void StripVisualControllers(GameObject visual)
        {
            if (visual == null)
            {
                return;
            }

            DestroyVisualComponent<CharacterController>(visual);

            MonoBehaviour[] behaviours =
                visual.GetComponents<MonoBehaviour>();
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
                    Destroy(behaviour);
                }
            }
        }

        private static void DestroyVisualComponent<T>(GameObject visual)
            where T : Component
        {
            T component = visual.GetComponent<T>();
            if (component != null)
            {
                Destroy(component);
            }
        }

        private void ApplyBodyCameraMasks()
        {
            int playerOneLayer = LayerMask.NameToLayer("Player 1 Body");
            int playerTwoLayer = LayerMask.NameToLayer("Player 2 Body");
            if (playerOneCamera != null && playerOneLayer >= 0)
            {
                playerOneCamera.cullingMask &= ~(1 << playerOneLayer);
            }

            if (playerTwoCamera != null && playerTwoLayer >= 0)
            {
                playerTwoCamera.cullingMask &= ~(1 << playerTwoLayer);
            }
        }

        private static void SetLayerRecursively(Transform root, int layer)
        {
            root.gameObject.layer = layer;
            for (int i = 0; i < root.childCount; i++)
            {
                SetLayerRecursively(root.GetChild(i), layer);
            }
        }

        private void ApplyChargeVfxCameraMasks()
        {
            int playerOneLayer = LayerMask.NameToLayer("Player 1 Charge VFX");
            int playerTwoLayer = LayerMask.NameToLayer("Player 2 Charge VFX");
            if (playerOneCamera != null && playerTwoLayer >= 0)
            {
                playerOneCamera.cullingMask &= ~(1 << playerTwoLayer);
            }

            if (playerTwoCamera != null && playerOneLayer >= 0)
            {
                playerTwoCamera.cullingMask &= ~(1 << playerOneLayer);
            }
        }

        private void EnsureChargeBaseVfx()
        {
            EnsureChargeBaseVfx(
                playerOne,
                playerOneBase,
                playerOneCamera,
                1);
            EnsureChargeBaseVfx(
                playerTwo,
                playerTwoBase,
                playerTwoCamera,
                2);
        }

        private void EnsureChargeBaseVfx(
            PlayerController player,
            Transform chargeBase,
            Camera ownerCamera,
            int playerId)
        {
            if (chargeBase == null)
            {
                return;
            }

            string vfxName = "Player " + playerId + " Charge Base VFX";
            GameObject vfxObject = GameObject.Find(vfxName);
            if (vfxObject == null)
            {
                vfxObject = new GameObject(vfxName);
            }

            vfxObject.transform.SetParent(null, true);
            vfxObject.transform.localScale = Vector3.one;

            ChargeBaseVfx vfx = vfxObject.GetComponent<ChargeBaseVfx>();
            if (vfx == null)
            {
                vfx = vfxObject.AddComponent<ChargeBaseVfx>();
            }

            WeaponController weapon = player == null
                ? null
                : player.GetComponent<WeaponController>();
            vfx.Configure(
                playerId,
                weapon,
                chargeBase,
                ownerCamera,
                baseChargeLocation);
        }

        private void ApplyPromptCameraMasks()
        {
            int playerOneLayer = LayerMask.NameToLayer("Player 1 Prompt");
            int playerTwoLayer = LayerMask.NameToLayer("Player 2 Prompt");
            if (playerOneCamera != null && playerTwoLayer >= 0)
            {
                playerOneCamera.cullingMask &= ~(1 << playerTwoLayer);
            }

            if (playerTwoCamera != null && playerOneLayer >= 0)
            {
                playerTwoCamera.cullingMask &= ~(1 << playerOneLayer);
            }
        }

        private void ApplyPlayerSettings(PlayerController player)
        {
            player.ApplyMoveSpeed(playerMoveSpeed);
            player.ConfigureArena(fieldMap, arenaMin, arenaMax);

            PlayerPickupController pickup =
                player.GetComponent<PlayerPickupController>();
            if (pickup != null)
            {
                pickup.ApplyPickupDistance(pickupDistance);
                pickup.ApplyPromptHeight(pickupPromptHeight);
                pickup.ApplyPromptSprites(
                    player.PlayerId == 1
                        ? pickupKeyboardPlayerOne
                        : pickupKeyboardPlayerTwo,
                    pickupJoystick,
                    pickupSlash);
            }

            WeaponController weapon =
                player.GetComponent<WeaponController>();
            if (weapon != null)
            {
                weapon.ApplyProjectileSpeed(projectileSpeed);
                weapon.ApplyGunSettings(
                    gunMaxCharge,
                    gunChargeRate,
                    gunChargeRange,
                    ingredientShotCost,
                    iceCreamShotCost,
                    mixDuration);
                weapon.ConfigureChargeBase(
                    player.PlayerId == 1
                        ? playerOneBase
                        : playerTwoBase);
            }
        }

        private void ApplyLookSettings(Camera camera)
        {
            if (camera == null)
            {
                return;
            }

            PlayerCameraController cameraController =
                camera.GetComponent<PlayerCameraController>();
            if (cameraController != null)
            {
                cameraController.ApplyLookSettings(
                    lookYawSpeed,
                    lookPitchSpeed,
                    maxLookUp,
                    maxLookDown);
            }
        }

        private void CachePlayerStartPoses()
        {
            if (playerOne != null)
            {
                playerOneStartPosition = playerOne.transform.position;
                playerOneStartRotation = playerOne.transform.rotation;
            }

            if (playerTwo != null)
            {
                playerTwoStartPosition = playerTwo.transform.position;
                playerTwoStartRotation = playerTwo.transform.rotation;
            }
        }

        private void ResetPlayersForNewMatch()
        {
            ResetPlayerForNewMatch(playerOne);
            ResetPlayerForNewMatch(playerTwo);
            ClearMatchLeftovers();
        }

        private static void ResetPlayerForNewMatch(PlayerController player)
        {
            if (player == null)
            {
                return;
            }

            player.ResetForNewMatch();
            WeaponController weapon = player.GetComponent<WeaponController>();
            if (weapon != null)
            {
                weapon.ResetForNewMatch();
            }

            PlayerHudController hud = player.GetComponent<PlayerHudController>();
            if (hud != null)
            {
                hud.ResetForNewMatch();
            }
        }

        private static void ClearMatchLeftovers()
        {
            ProjectileController[] projectiles =
                FindObjectsByType<ProjectileController>(
                    FindObjectsInactive.Include,
                    FindObjectsSortMode.None);
            for (int i = 0; i < projectiles.Length; i++)
            {
                if (projectiles[i] != null)
                {
                    Destroy(projectiles[i].gameObject);
                }
            }

            FullIceCreamPickup[] iceCreams =
                FindObjectsByType<FullIceCreamPickup>(
                    FindObjectsInactive.Include,
                    FindObjectsSortMode.None);
            for (int i = 0; i < iceCreams.Length; i++)
            {
                if (iceCreams[i] != null)
                {
                    Destroy(iceCreams[i].gameObject);
                }
            }
        }

        private static void ClearPlayerInventory(PlayerController player)
        {
            if (player == null)
            {
                return;
            }

            PlayerInventory inventory = player.GetComponent<PlayerInventory>();
            if (inventory != null)
            {
                inventory.Clear();
            }
        }

        private static void RestorePlayerStartPose(
            PlayerController player,
            Vector3 position,
            Quaternion rotation)
        {
            if (player == null)
            {
                return;
            }

            CharacterController controller =
                player.GetComponent<CharacterController>();
            if (controller != null)
            {
                controller.enabled = false;
            }

            player.transform.SetPositionAndRotation(position, rotation);
            if (controller != null)
            {
                controller.enabled = true;
            }
        }

        private void SnapPlayersToGround()
        {
            SnapPlayerToGround(playerOne);
            SnapPlayerToGround(playerTwo);
        }

        private void SnapPlayerToGround(PlayerController player)
        {
            if (player == null || arenaGround == null)
            {
                return;
            }

            CharacterController controller =
                player.GetComponent<CharacterController>();
            Vector3 position = player.transform.position;
            if (!arenaGround.TryGetHeight(position, out float groundY))
            {
                return;
            }

            position.y = groundY;
            if (controller != null)
            {
                controller.enabled = false;
            }

            player.transform.position = position;
            if (controller != null)
            {
                controller.enabled = true;
            }
        }

        private static void EnableCameraPostProcessing(Camera camera)
        {
            if (camera == null)
            {
                return;
            }

            UniversalAdditionalCameraData cameraData =
                camera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = true;
            cameraData.antialiasing =
                AntialiasingMode.FastApproximateAntialiasing;
        }

        private void OnDrawGizmos()
        {
            float groundY = 0.7f;
            if (arenaGround != null &&
                arenaGround.TryGetHeight(Vector3.zero, out float sampledY))
            {
                groundY = sampledY;
            }

            DrawFieldGizmo(groundY);
        }

        private void DrawFieldGizmo(float groundY)
        {
            Gizmos.color = new Color(0.2f, 0.85f, 1f, 0.95f);
            if (fieldMap != null && fieldMap.FieldPoints != null)
            {
                Transform[] points = fieldMap.FieldPoints;
                Transform previous = null;
                Transform first = null;
                for (int i = 0; i < points.Length; i++)
                {
                    Transform point = points[i];
                    if (point == null)
                    {
                        continue;
                    }

                    Vector3 position = point.position;
                    position.y = groundY;
                    Gizmos.DrawSphere(position, 0.28f);
                    if (first == null)
                    {
                        first = point;
                    }

                    if (previous != null)
                    {
                        Vector3 previousPosition = previous.position;
                        previousPosition.y = groundY;
                        Gizmos.DrawLine(previousPosition, position);
                    }

                    previous = point;
                }

                if (previous != null && first != null)
                {
                    Vector3 previousPosition = previous.position;
                    Vector3 firstPosition = first.position;
                    previousPosition.y = groundY;
                    firstPosition.y = groundY;
                    Gizmos.DrawLine(previousPosition, firstPosition);
                }
            }

            DrawCustomerAreaGizmo(groundY);

            Gizmos.color = new Color(1f, 0.82f, 0.2f, 0.9f);
            Vector3 min = new Vector3(arenaMin.x, groundY, arenaMin.y);
            Vector3 max = new Vector3(arenaMax.x, groundY, arenaMax.y);
            Vector3 a = new Vector3(min.x, groundY, min.z);
            Vector3 b = new Vector3(max.x, groundY, min.z);
            Vector3 c = new Vector3(max.x, groundY, max.z);
            Vector3 d = new Vector3(min.x, groundY, max.z);
            Gizmos.DrawLine(a, b);
            Gizmos.DrawLine(b, c);
            Gizmos.DrawLine(c, d);
            Gizmos.DrawLine(d, a);
        }

        private void DrawCustomerAreaGizmo(float groundY)
        {
            if (fieldMap == null || fieldMap.FieldPoints == null)
            {
                return;
            }

            Transform[] points = fieldMap.FieldPoints;
            Vector2 center = Vector2.zero;
            int count = 0;
            for (int i = 0; i < points.Length; i++)
            {
                if (points[i] == null)
                {
                    continue;
                }

                center += new Vector2(
                    points[i].position.x,
                    points[i].position.z);
                count++;
            }

            if (count < 3)
            {
                return;
            }

            center /= count;
            float scale = Mathf.Clamp(customerAreaScale, 0.1f, 1f);
            Gizmos.color = new Color(0.35f, 1f, 0.45f, 0.95f);
            Vector3 previous = Vector3.zero;
            Vector3 first = Vector3.zero;
            bool hasPrevious = false;
            for (int i = 0; i < points.Length; i++)
            {
                if (points[i] == null)
                {
                    continue;
                }

                Vector2 offset = new Vector2(
                    points[i].position.x - center.x,
                    points[i].position.z - center.y);
                Vector2 scaled = center + offset * scale;
                Vector3 position = new Vector3(
                    scaled.x,
                    groundY,
                    scaled.y);
                Gizmos.DrawSphere(position, 0.2f);
                if (!hasPrevious)
                {
                    first = position;
                    previous = position;
                    hasPrevious = true;
                    continue;
                }

                Gizmos.DrawLine(previous, position);
                previous = position;
            }

            if (hasPrevious)
            {
                Gizmos.DrawLine(previous, first);
            }
        }
    }
}
