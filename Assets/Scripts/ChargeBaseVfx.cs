using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class ChargeBaseVfx : MonoBehaviour
    {
        [SerializeField] private float emergencyChargeThreshold = 0.4f;
        [SerializeField] private float markerHeight = 10f;
        [SerializeField] private float warmupMarkerHeight = 13f;
        [SerializeField] private float frontPadding = 0.75f;
        [SerializeField] private float bobAmplitude = 0.55f;
        [SerializeField] private float bobSpeed = 5.5f;
        [SerializeField] private float restHeight = 0.4f;

        private WeaponController weaponController;
        private Camera ownerCamera;
        private Transform marker;
        private MeshRenderer markerRenderer;
        private Material markerMaterial;
        private BoxCollider baseCollider;
        private Texture2D markerTexture;
        private bool configured;
        private float fadeAlpha;

        public void Configure(
            int playerId,
            WeaponController weapon,
            Transform chargeBase,
            Camera camera,
            Texture2D marker)
        {
            weaponController = weapon;
            ownerCamera = camera;
            markerTexture = marker;
            baseCollider = chargeBase == null
                ? null
                : chargeBase.GetComponent<BoxCollider>();

            int layer = LayerMask.NameToLayer(
                playerId == 2
                    ? "Player 2 Charge VFX"
                    : "Player 1 Charge VFX");
            if (layer >= 0)
            {
                gameObject.layer = layer;
            }

            EnsureMarker(layer);
            PlaceInFrontOfCollider();
            configured = true;
            fadeAlpha = 0f;
            ApplyFade();
            SetVisible(false);
        }

        private void LateUpdate()
        {
            if (!configured)
            {
                return;
            }

            bool warmup =
                GameController.Instance != null &&
                GameController.Instance.IsWarmupActive;
            bool show = ShouldShow();
            UpdateFade(show);
            if (fadeAlpha <= 0.001f)
            {
                SetVisible(false);
                return;
            }

            SetVisible(true);
            ApplyMarkerSize(warmup);
            ApplyFade();
            FaceOwnerCamera(warmup);
        }

        private bool ShouldShow()
        {
            if (weaponController == null ||
                GameController.Instance == null ||
                !GameController.Instance.IsMatchActive)
            {
                return false;
            }

            if (IsPlayerInsideBase())
            {
                return false;
            }

            return weaponController.GunCharge01 < emergencyChargeThreshold;
        }

        private bool IsPlayerInsideBase()
        {
            if (baseCollider == null || weaponController == null)
            {
                return false;
            }

            Vector3 local = baseCollider.transform.InverseTransformPoint(
                weaponController.transform.position);
            local -= baseCollider.center;
            Vector3 half = baseCollider.size * 0.5f;
            return Mathf.Abs(local.x) <= half.x &&
                   Mathf.Abs(local.z) <= half.z;
        }

        private void UpdateFade(bool show)
        {
            fadeAlpha = Mathf.MoveTowards(
                fadeAlpha,
                show ? 1f : 0f,
                Time.deltaTime / 0.35f);
        }

        private void ApplyFade()
        {
            if (markerMaterial == null)
            {
                return;
            }

            Color color = Color.white;
            color.a = fadeAlpha;
            markerMaterial.color = color;
        }

        private void OnDestroy()
        {
            if (markerMaterial != null)
            {
                Destroy(markerMaterial);
                markerMaterial = null;
            }
        }

        private void EnsureMarker(int layer)
        {
            if (marker != null)
            {
                return;
            }

            GameObject markerObject = GameObject.CreatePrimitive(PrimitiveType.Quad);
            markerObject.name = "Charge Location Marker";
            Collider quadCollider = markerObject.GetComponent<Collider>();
            if (quadCollider != null)
            {
                Destroy(quadCollider);
            }

            marker = markerObject.transform;
            marker.SetParent(transform, false);
            if (layer >= 0)
            {
                markerObject.layer = layer;
            }

            markerRenderer = markerObject.GetComponent<MeshRenderer>();
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }

            markerMaterial = new Material(shader);
            markerMaterial.name = "Charge Location Marker";
            if (markerTexture != null)
            {
                markerMaterial.mainTexture = markerTexture;
            }

            markerRenderer.sharedMaterial = markerMaterial;
            markerRenderer.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            markerRenderer.receiveShadows = false;
            ApplyMarkerSize(false);
        }

        private void PlaceInFrontOfCollider()
        {
            Vector3 position = transform.position;
            if (baseCollider != null)
            {
                Bounds bounds = baseCollider.bounds;
                Vector3 toArena = new Vector3(-bounds.center.x, 0f, -bounds.center.z);
                if (toArena.sqrMagnitude < 0.01f)
                {
                    toArena = Vector3.forward;
                }

                toArena.Normalize();
                float extent =
                    Mathf.Abs(toArena.x) * bounds.extents.x +
                    Mathf.Abs(toArena.z) * bounds.extents.z;
                position = bounds.center + toArena * (extent + frontPadding);
                transform.rotation = Quaternion.LookRotation(toArena, Vector3.up);
            }

            position.y = 0f;
            transform.position = position;
        }

        private void ApplyMarkerSize(bool warmup)
        {
            if (marker == null)
            {
                return;
            }

            float height = warmup ? warmupMarkerHeight : markerHeight;
            float aspect = markerTexture == null || markerTexture.height <= 0
                ? 0.5625f
                : (float)markerTexture.width / markerTexture.height;
            marker.localScale = new Vector3(height * aspect, height, 1f);
        }

        private void FaceOwnerCamera(bool warmup)
        {
            if (marker == null || ownerCamera == null)
            {
                return;
            }

            Vector3 toCamera = ownerCamera.transform.position - transform.position;
            toCamera.y = 0f;
            if (toCamera.sqrMagnitude < 0.001f)
            {
                return;
            }

            float height = warmup ? warmupMarkerHeight : markerHeight;
            float bob = Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
            marker.rotation = Quaternion.LookRotation(toCamera.normalized, Vector3.up);
            marker.position =
                transform.position +
                Vector3.up * (restHeight + height * 0.5f + bob);
        }

        private void SetVisible(bool visible)
        {
            if (markerRenderer != null)
            {
                markerRenderer.enabled = visible;
            }
        }
    }
}
