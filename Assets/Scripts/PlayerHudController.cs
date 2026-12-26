using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class PlayerHudController : MonoBehaviour
    {
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private PlayerPickupController pickupController;
        [SerializeField] private Camera playerCamera;
        [SerializeField] private int playerId = 1;
        [SerializeField] private float aimDistance = 12f;
        [SerializeField] private Rect playerViewport =
            new Rect(0f, 0f, 0.5f, 1f);

        private GUIStyle titleStyle;
        private GUIStyle itemStyle;
        private GUIStyle scoreLabelStyle;
        private GUIStyle scoreNumberStyle;
        private bool aimingAtCustomer;

        public void Configure(
            PlayerInventory playerInventory,
            PlayerController controller,
            PlayerPickupController pickup,
            Camera camera,
            int id,
            Rect viewport)
        {
            inventory = playerInventory;
            playerController = controller;
            pickupController = pickup;
            playerCamera = camera;
            playerId = id;
            playerViewport = viewport;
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

            if (pickupController == null)
            {
                pickupController =
                    GetComponent<PlayerPickupController>();
            }

            if (playerCamera == null)
            {
                playerCamera = GetComponentInChildren<Camera>();
            }
        }

        private void Update()
        {
            aimingAtCustomer = false;
            if (playerCamera == null)
            {
                return;
            }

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

        private void OnGUI()
        {
            if (inventory == null)
            {
                return;
            }

            EnsureStyles();

            GUI.depth = 50;
            DrawScore();
            DrawAimReticle();
            DrawDirtyVision();

            float panelWidth = 220f;
            float panelHeight = 94f;
            Rect panelRect = new Rect(
                playerViewport.xMin * Screen.width + 20f,
                Screen.height - panelHeight - 20f,
                panelWidth,
                panelHeight);

            GUI.Box(panelRect, GUIContent.none);
            GUI.Label(
                new Rect(
                    panelRect.x + 12f,
                    panelRect.y + 8f,
                    panelRect.width - 24f,
                    24f),
                $"P{playerId} ITEMS",
                titleStyle);

            DrawItem(
                panelRect.x + 12f,
                panelRect.y + 36f,
                "BASE",
                inventory.BaseIngredient);
            DrawItem(
                panelRect.x + 112f,
                panelRect.y + 36f,
                "TOPPING",
                inventory.Topping);

            if (playerController != null)
            {
                DrawDashCharge(
                    panelRect.x + 12f,
                    panelRect.y + 78f,
                    panelRect.width - 24f,
                    playerController.DashCharge01);
            }

            if (pickupController != null &&
                pickupController.CanCollect)
            {
                GUI.Label(
                    new Rect(
                        panelRect.x + 12f,
                        panelRect.y - 34f,
                        panelRect.width - 24f,
                        28f),
                    $"Press {pickupController.PickupKeyName} to collect",
                    titleStyle);
            }
        }

        private void DrawScore()
        {
            float badgeWidth = 150f;
            float badgeHeight = 56f;
            float x =
                playerId == 1
                    ? playerViewport.xMin * Screen.width + 20f
                    : playerViewport.xMax * Screen.width -
                      badgeWidth - 20f;
            float y = 20f;
            Rect badgeRect =
                new Rect(x, y, badgeWidth, badgeHeight);

            Color previousColor = GUI.color;
            GUI.color =
                playerId == 1
                    ? new Color(0.08f, 0.32f, 0.72f, 1f)
                    : new Color(0.82f, 0.12f, 0.48f, 1f);
            GUI.DrawTexture(
                badgeRect,
                Texture2D.whiteTexture);
            GUI.color = previousColor;

            GUI.Label(
                new Rect(
                    badgeRect.x + 10f,
                    badgeRect.y + 8f,
                    34f,
                    40f),
                "\u265B",
                scoreLabelStyle);
            GUI.Label(
                new Rect(
                    badgeRect.x + 48f,
                    badgeRect.y + 5f,
                    40f,
                    46f),
                ScoreManager.GetScore(playerId).ToString(),
                scoreNumberStyle);
            GUI.Label(
                new Rect(
                    badgeRect.x + 92f,
                    badgeRect.y + 10f,
                    48f,
                    36f),
                $"P{playerId}",
                scoreLabelStyle);
        }

        private void DrawDirtyVision()
        {
            if (playerController == null ||
                !playerController.IsHitDebuffed)
            {
                return;
            }

            Rect viewportRect = new Rect(
                playerViewport.xMin * Screen.width,
                (1f - playerViewport.yMax) * Screen.height,
                playerViewport.width * Screen.width,
                playerViewport.height * Screen.height);
            Color previousColor = GUI.color;
            GUI.color = new Color(0.25f, 0.18f, 0.12f, 0.42f);
            GUI.DrawTexture(
                viewportRect,
                Texture2D.whiteTexture);
            GUI.color = previousColor;
        }

        private void DrawAimReticle()
        {
            float centerX =
                (playerViewport.xMin +
                 playerViewport.width * 0.5f) *
                Screen.width;
            float centerY =
                (1f - playerViewport.yMin -
                 playerViewport.height * 0.5f) *
                Screen.height;
            float size = 18f;
            float thickness = 2f;
            float gap = 5f;
            Color previousColor = GUI.color;
            GUI.color = aimingAtCustomer
                ? new Color(0.2f, 1f, 0.35f, 1f)
                : Color.white;

            GUI.DrawTexture(
                new Rect(
                    centerX - size,
                    centerY - thickness * 0.5f,
                    size - gap,
                    thickness),
                Texture2D.whiteTexture);
            GUI.DrawTexture(
                new Rect(
                    centerX + gap,
                    centerY - thickness * 0.5f,
                    size - gap,
                    thickness),
                Texture2D.whiteTexture);
            GUI.DrawTexture(
                new Rect(
                    centerX - thickness * 0.5f,
                    centerY - size,
                    thickness,
                    size - gap),
                Texture2D.whiteTexture);
            GUI.DrawTexture(
                new Rect(
                    centerX - thickness * 0.5f,
                    centerY + gap,
                    thickness,
                    size - gap),
                Texture2D.whiteTexture);
            GUI.DrawTexture(
                new Rect(
                    centerX - 2f,
                    centerY - 2f,
                    4f,
                    4f),
                Texture2D.whiteTexture);

            GUI.color = previousColor;
        }

        private void DrawItem(
            float x,
            float y,
            string label,
            IngredientDefinition ingredient)
        {
            Color previousColor = GUI.color;
            GUI.color =
                ingredient == null
                    ? new Color(0.35f, 0.35f, 0.35f, 1f)
                    : ingredient.Color;
            GUI.DrawTexture(
                new Rect(x, y, 18f, 18f),
                Texture2D.whiteTexture);
            GUI.color = previousColor;

            GUI.Label(
                new Rect(x + 24f, y - 2f, 76f, 22f),
                ingredient == null
                    ? label
                    : ingredient.DisplayName,
                itemStyle);
        }

        private void DrawDashCharge(
            float x,
            float y,
            float width,
            float charge)
        {
            GUI.Box(
                new Rect(x, y, width, 8f),
                GUIContent.none);
            Color previousColor = GUI.color;
            GUI.color = charge >= 1f
                ? new Color(0.2f, 0.8f, 1f, 1f)
                : new Color(0.5f, 0.55f, 0.65f, 1f);
            GUI.DrawTexture(
                new Rect(x + 2f, y + 2f, (width - 4f) * charge, 4f),
                Texture2D.whiteTexture);
            GUI.color = previousColor;
        }

        private void EnsureStyles()
        {
            if (titleStyle == null)
            {
                titleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 16,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.UpperLeft
                };
                titleStyle.normal.textColor = Color.white;
            }

            if (itemStyle == null)
            {
                itemStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 11,
                    alignment = TextAnchor.UpperLeft,
                    clipping = TextClipping.Clip
                };
                itemStyle.normal.textColor = Color.white;
            }

            if (scoreLabelStyle == null)
            {
                scoreLabelStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 20,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                scoreLabelStyle.normal.textColor = Color.white;
            }

            if (scoreNumberStyle == null)
            {
                scoreNumberStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 30,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                scoreNumberStyle.normal.textColor = Color.white;
            }
        }
    }
}
