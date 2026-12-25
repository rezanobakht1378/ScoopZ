using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class OrderDisplay : MonoBehaviour
    {
        [SerializeField] private Vector3 displayOffset =
            new Vector3(0f, 2.2f, 0f);
        [SerializeField] private float indicatorSize = 0.35f;

        private TextMesh textMesh;
        private GameObject baseIndicator;
        private GameObject toppingIndicator;

        public void Show(CustomerOrder order)
        {
            EnsureVisuals();

            if (!order.IsValid)
            {
                textMesh.text = "No Order";
                baseIndicator.SetActive(false);
                toppingIndicator.SetActive(false);
                return;
            }

            textMesh.text = order.DisplayName;
            baseIndicator.SetActive(true);
            toppingIndicator.SetActive(true);

            ApplyColor(
                baseIndicator,
                order.Recipe.BaseIngredient.Color);
            ApplyColor(
                toppingIndicator,
                order.Recipe.Topping.Color);
        }

        public void Hide()
        {
            if (textMesh != null)
            {
                textMesh.text = string.Empty;
            }

            if (baseIndicator != null)
            {
                baseIndicator.SetActive(false);
            }

            if (toppingIndicator != null)
            {
                toppingIndicator.SetActive(false);
            }
        }

        private void EnsureVisuals()
        {
            if (textMesh != null)
            {
                return;
            }

            GameObject textObject = new GameObject("Order Text");
            textObject.transform.SetParent(transform, false);
            textObject.transform.localPosition =
                displayOffset + Vector3.up * 0.35f;
            textMesh = textObject.AddComponent<TextMesh>();
            textMesh.anchor = TextAnchor.MiddleCenter;
            textMesh.alignment = TextAlignment.Center;
            textMesh.characterSize = 0.12f;
            textMesh.fontSize = 32;
            textMesh.color = Color.white;
            textMesh.text = string.Empty;

            baseIndicator = CreateIndicator(
                "Base Indicator",
                PrimitiveType.Sphere,
                displayOffset + Vector3.left * 0.35f);
            toppingIndicator = CreateIndicator(
                "Topping Indicator",
                PrimitiveType.Cube,
                displayOffset + Vector3.right * 0.35f);
        }

        private GameObject CreateIndicator(
            string name,
            PrimitiveType primitive,
            Vector3 localPosition)
        {
            GameObject indicator =
                GameObject.CreatePrimitive(primitive);
            indicator.name = name;
            indicator.transform.SetParent(transform, false);
            indicator.transform.localPosition = localPosition;
            indicator.transform.localScale =
                Vector3.one * indicatorSize;

            Collider collider =
                indicator.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
            }

            return indicator;
        }

        private static void ApplyColor(
            GameObject indicator,
            Color color)
        {
            Renderer renderer = indicator.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial =
                    new Material(Shader.Find(
                        "Universal Render Pipeline/Lit"))
                    {
                        color = color
                    };
            }
        }
    }
}
