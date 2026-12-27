using UnityEngine;
using UnityEngine.UI;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class MinimapController : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private RectTransform mapArea;
        [SerializeField] private RectTransform northPole;
        [SerializeField] private RawImage[] markers;
        [SerializeField] private MinimapFieldMap fieldMap;
        [SerializeField] private IngredientSpawner ingredientSpawner;
        [SerializeField] private CustomerSpawner customerSpawner;
        [SerializeField] private RawImage groundImage;
        [SerializeField] private Texture2D markerTexture;
        [SerializeField] private float markerSize = 14f;
        [SerializeField] private float ingredientIconSize = 20f;
        [SerializeField] private float customerIconSize = 24f;
        [SerializeField] private int playerId = 1;

        public void Configure(
            Transform playerTarget,
            RectTransform area,
            RectTransform pole,
            RawImage[] markerImages,
            MinimapFieldMap map,
            IngredientSpawner ingredients,
            CustomerSpawner customers,
            int id)
        {
            target = playerTarget;
            mapArea = area;
            northPole = pole;
            markers = markerImages;
            fieldMap = map;
            ingredientSpawner = ingredients;
            customerSpawner = customers;
            playerId = id;
        }

        private void Awake()
        {
            EnsureGroundImage();
            EnsureMarkerTexture();
        }

        private void EnsureMarkerTexture()
        {
            if (markerTexture != null || markers == null)
            {
                return;
            }

            for (int i = 0; i < markers.Length; i++)
            {
                if (markers[i] != null &&
                    markers[i].texture is Texture2D texture)
                {
                    markerTexture = texture;
                    return;
                }
            }
        }

        private void EnsureGroundImage()
        {
            if (groundImage == null)
            {
                return;
            }

            groundImage.transform.SetAsFirstSibling();
            groundImage.enabled = true;
            groundImage.color = Color.white;
            if (groundImage.texture == null)
            {
                groundImage.texture = Texture2D.whiteTexture;
                groundImage.color = new Color(0.93f, 0.89f, 0.76f, 1f);
            }
        }

        private void LateUpdate()
        {
            RotateMinimap();
            UpdateMarkers();
            KeepMarkersUpright();
            UpdateNorthPole();
        }

        private void UpdateMarkers()
        {
            if (markers == null || mapArea == null)
            {
                return;
            }

            int markerIndex = 0;
            if (target != null)
            {
                markerIndex = PlaceMarker(
                    markerIndex,
                    target.position,
                    playerId == 1
                        ? new Color(0.55f, 0.28f, 0.95f, 1f)
                        : new Color(1f, 0.62f, 0.18f, 1f),
                    markerTexture,
                    markerSize,
                    null);
            }

            Transform otherPlayer = GetOtherPlayer();
            if (otherPlayer != null)
            {
                markerIndex = PlaceMarker(
                    markerIndex,
                    otherPlayer.position,
                    playerId == 1
                        ? new Color(1f, 0.62f, 0.18f, 1f)
                        : new Color(0.55f, 0.28f, 0.95f, 1f),
                    markerTexture,
                    markerSize,
                    null);
            }

            if (ingredientSpawner != null)
            {
                foreach (IngredientPickup ingredient in
                    ingredientSpawner.ActiveIngredients)
                {
                    if (ingredient == null)
                    {
                        continue;
                    }

                    IngredientIdentity identity =
                        ingredient.GetComponent<IngredientIdentity>();
                    Texture2D icon =
                        identity != null &&
                        identity.Definition != null
                            ? identity.Definition.Icon
                            : null;
                    markerIndex = PlaceMarker(
                        markerIndex,
                        ingredient.transform.position,
                        Color.white,
                        icon != null ? icon : markerTexture,
                        ingredientIconSize,
                        null);
                }
            }

            if (customerSpawner != null)
            {
                foreach (CustomerController customer in
                    customerSpawner.ActiveCustomers)
                {
                    if (customer == null)
                    {
                        continue;
                    }

                    bool showOrderIcon =
                        customer.CurrentOrder.IsValid &&
                        (customer.CurrentState ==
                            CustomerController.State.OrderAssigned ||
                         customer.CurrentState ==
                            CustomerController.State.WaitingForOrder ||
                         customer.CurrentState ==
                            CustomerController.State.RespondingToOtherPlayer ||
                         customer.CurrentState ==
                            CustomerController.State.EnteringArena);
                    Sprite orderIcon = showOrderIcon
                        ? customer.CurrentOrder.Recipe.Icon
                        : null;
                    markerIndex = PlaceMarker(
                        markerIndex,
                        customer.Position,
                        Color.white,
                        orderIcon != null
                            ? orderIcon.texture
                            : markerTexture,
                        customerIconSize,
                        orderIcon);
                }
            }

            for (int i = markerIndex; i < markers.Length; i++)
            {
                if (markers[i] != null)
                {
                    markers[i].enabled = false;
                }
            }
        }

        private int PlaceMarker(
            int markerIndex,
            Vector3 worldPosition,
            Color color,
            Texture texture,
            float size,
            Sprite sprite)
        {
            if (markerIndex >= markers.Length ||
                markers[markerIndex] == null)
            {
                return markerIndex + 1;
            }

            RawImage marker = markers[markerIndex];
            RectTransform markerRect = marker.rectTransform;
            markerRect.sizeDelta = new Vector2(size, size);
            ApplyMarkerVisual(marker, texture, sprite);
            Vector2 normalized =
                fieldMap != null
                    ? fieldMap.WorldToNormalized(worldPosition)
                    : Vector2.zero;
            float radius =
                Mathf.Min(mapArea.rect.width, mapArea.rect.height) * 0.5f;
            float markerRadius = size * 0.5f;
            Vector2 offset = normalized * Mathf.Max(0f, radius - markerRadius);
            if (offset.sqrMagnitude >
                (radius - markerRadius) * (radius - markerRadius))
            {
                offset = offset.normalized *
                    Mathf.Max(0f, radius - markerRadius);
            }

            markerRect.anchoredPosition = offset;
            marker.color = color;
            marker.enabled = true;
            return markerIndex + 1;
        }

        private void RotateMinimap()
        {
            if (target == null)
            {
                return;
            }

            float yaw = target.eulerAngles.y;
            Vector3 rotation = new Vector3(0f, 0f, -yaw);
            if (mapArea != null)
            {
                mapArea.localEulerAngles = rotation;
            }

            if (groundImage != null)
            {
                groundImage.rectTransform.localEulerAngles = rotation;
            }
        }

        private void KeepMarkersUpright()
        {
            if (markers == null || target == null)
            {
                return;
            }

            Vector3 upright = new Vector3(0f, 0f, target.eulerAngles.y);
            for (int i = 0; i < markers.Length; i++)
            {
                if (markers[i] != null)
                {
                    markers[i].rectTransform.localEulerAngles = upright;
                }
            }
        }

        private void UpdateNorthPole()
        {
            if (northPole == null || mapArea == null || target == null)
            {
                return;
            }

            if (northPole.parent != mapArea)
            {
                northPole.SetParent(mapArea, false);
            }

            float radius =
                Mathf.Min(mapArea.rect.width, mapArea.rect.height) * 0.5f -
                Mathf.Min(northPole.rect.width, northPole.rect.height) * 0.42f;
            northPole.anchoredPosition = new Vector2(0f, radius);
            northPole.localEulerAngles =
                new Vector3(0f, 0f, target.eulerAngles.y);
        }

        private static void ApplyMarkerVisual(
            RawImage marker,
            Texture texture,
            Sprite sprite)
        {
            if (sprite != null && sprite.texture != null)
            {
                Texture spriteTexture = sprite.texture;
                Rect spriteRect = sprite.textureRect;
                marker.texture = spriteTexture;
                marker.uvRect = new Rect(
                    spriteRect.x / spriteTexture.width,
                    spriteRect.y / spriteTexture.height,
                    spriteRect.width / spriteTexture.width,
                    spriteRect.height / spriteTexture.height);
                return;
            }

            if (texture != null)
            {
                marker.texture = texture;
            }

            marker.uvRect = new Rect(0f, 0f, 1f, 1f);
        }

        private Transform GetOtherPlayer()
        {
            if (GameController.Instance == null)
            {
                return null;
            }

            PlayerController other =
                playerId == 1
                    ? GameController.Instance.PlayerTwo
                    : GameController.Instance.PlayerOne;
            return other == null ? null : other.transform;
        }
    }
}
