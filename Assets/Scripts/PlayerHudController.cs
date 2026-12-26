using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class PlayerHudController : MonoBehaviour
    {
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private PlayerPickupController pickupController;
        [SerializeField] private int playerId = 1;
        [SerializeField] private Rect playerViewport =
            new Rect(0f, 0f, 0.5f, 1f);

        private GUIStyle titleStyle;
        private GUIStyle itemStyle;

        public void Configure(
            PlayerInventory playerInventory,
            PlayerController controller,
            PlayerPickupController pickup,
            int id,
            Rect viewport)
        {
            inventory = playerInventory;
            playerController = controller;
            pickupController = pickup;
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
        }

        private void OnGUI()
        {
            if (inventory == null)
            {
                return;
            }

            EnsureStyles();

            GUI.depth = 50;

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
        }
    }
}
