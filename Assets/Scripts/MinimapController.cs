using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class MinimapController : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Rect minimapRect;
        [SerializeField] private Texture2D minimapImage;
        [SerializeField] private IngredientSpawner ingredientSpawner;
        [SerializeField] private Vector2 arenaMin = new Vector2(-10f, -10f);
        [SerializeField] private Vector2 arenaMax = new Vector2(10f, 10f);

        private Texture2D hexagonMask;
        private Texture2D hexagonBorder;
        private Material hexagonMaterial;

        public void Configure(
            Transform playerTarget,
            Texture2D image,
            Rect viewport,
            IngredientSpawner spawner)
        {
            target = playerTarget;
            minimapImage = image;
            minimapRect = viewport;
            ingredientSpawner = spawner;
            EnsureResources();
        }

        private void Awake()
        {
            EnsureResources();
        }

        private void OnGUI()
        {
            if (minimapImage == null ||
                hexagonMaterial == null ||
                hexagonBorder == null)
            {
                return;
            }

            float rectWidth =
                minimapRect.width * Screen.width;
            float rectHeight =
                minimapRect.height * Screen.height;
            float side = Mathf.Min(rectWidth, rectHeight);
            float rectX =
                minimapRect.xMin * Screen.width +
                (rectWidth - side) * 0.5f;
            float rectY =
                (1f - minimapRect.yMax) * Screen.height +
                (rectHeight - side) * 0.5f;
            Rect screenRect = new Rect(
                rectX,
                rectY,
                side,
                side);

            GUI.depth = 50;
            Graphics.DrawTexture(
                screenRect,
                minimapImage,
                hexagonMaterial);
            GUI.DrawTexture(
                screenRect,
                hexagonBorder,
                ScaleMode.StretchToFill,
                true);

            if (target != null)
            {
                float normalizedX =
                    Mathf.InverseLerp(
                        arenaMin.x,
                        arenaMax.x,
                        target.position.x);
                float normalizedY =
                    Mathf.InverseLerp(
                        arenaMin.y,
                        arenaMax.y,
                        target.position.z);
                float markerSize =
                    Mathf.Min(screenRect.width, screenRect.height) * 0.07f;
                Rect markerRect = new Rect(
                    screenRect.x +
                    normalizedX * screenRect.width -
                    markerSize * 0.5f,
                    screenRect.y +
                    (1f - normalizedY) * screenRect.height -
                    markerSize * 0.5f,
                    markerSize,
                    markerSize);
                Color previousColor = GUI.color;
                GUI.color = Color.yellow;
                GUI.DrawTexture(
                    markerRect,
                    Texture2D.whiteTexture);
                GUI.color = previousColor;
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

                    DrawIngredientMarker(
                        screenRect,
                        ingredient);
                }
            }
        }

        private void DrawIngredientMarker(
            Rect screenRect,
            IngredientPickup ingredient)
        {
            float normalizedX =
                Mathf.InverseLerp(
                    arenaMin.x,
                    arenaMax.x,
                    ingredient.transform.position.x);
            float normalizedY =
                Mathf.InverseLerp(
                    arenaMin.y,
                    arenaMax.y,
                    ingredient.transform.position.z);
            float markerSize =
                Mathf.Min(screenRect.width, screenRect.height) * 0.045f;
            Rect markerRect = new Rect(
                screenRect.x +
                normalizedX * screenRect.width -
                markerSize * 0.5f,
                screenRect.y +
                (1f - normalizedY) * screenRect.height -
                markerSize * 0.5f,
                markerSize,
                markerSize);

            IngredientIdentity identity =
                ingredient.GetComponent<IngredientIdentity>();
            Color previousColor = GUI.color;
            GUI.color =
                identity != null &&
                identity.Definition != null
                    ? identity.Definition.Color
                    : Color.white;
            GUI.DrawTexture(
                markerRect,
                Texture2D.whiteTexture);
            GUI.color = previousColor;
        }

        private void OnDestroy()
        {
            if (hexagonMaterial != null)
            {
                Destroy(hexagonMaterial);
            }

            if (hexagonMask != null)
            {
                Destroy(hexagonMask);
            }

            if (hexagonBorder != null)
            {
                Destroy(hexagonBorder);
            }
        }

        private void EnsureResources()
        {
            if (hexagonMask == null)
            {
                hexagonMask = CreateHexagonTexture(128, false);
            }

            if (hexagonBorder == null)
            {
                hexagonBorder = CreateHexagonTexture(128, true);
            }

            if (hexagonMaterial == null)
            {
                Shader shader =
                    Shader.Find("ScoopZ/HexagonMask");
                if (shader == null)
                {
                    Debug.LogError(
                        "MinimapController could not find the HexagonMask shader.",
                        this);
                    return;
                }

                hexagonMaterial = new Material(shader)
                {
                    name = $"{name} Hexagon Material"
                };
                hexagonMaterial.SetTexture("_MaskTex", hexagonMask);
            }
        }

        private static Texture2D CreateHexagonTexture(
            int size,
            bool borderOnly)
        {
            Texture2D texture = new Texture2D(
                size,
                size,
                TextureFormat.ARGB32,
                false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            float innerRadius = borderOnly ? 0.86f : 0f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float normalizedX =
                        (x + 0.5f) / size * 2f - 1f;
                    float normalizedY =
                        (y + 0.5f) / size * 2f - 1f;
                    bool insideOuter =
                        IsInsideHexagon(normalizedX, normalizedY, 1f);
                    bool insideInner =
                        innerRadius > 0f &&
                        IsInsideHexagon(
                            normalizedX,
                            normalizedY,
                            innerRadius);
                    bool visible =
                        insideOuter &&
                        (!borderOnly || !insideInner);
                    texture.SetPixel(
                        x,
                        y,
                        visible ? Color.white : Color.clear);
                }
            }

            texture.Apply();
            return texture;
        }

        private static bool IsInsideHexagon(
            float x,
            float y,
            float radius)
        {
            float qx = Mathf.Abs(x) / radius;
            float qy = Mathf.Abs(y) / radius;
            return qy <= 0.8660254f &&
                   qx + qy * 0.5773503f <= 1f;
        }
    }
}
