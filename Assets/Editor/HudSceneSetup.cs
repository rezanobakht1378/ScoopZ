#if UNITY_EDITOR
using ScoopZ;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ScoopZ.Editor
{
    [InitializeOnLoad]
    public static class HudSceneSetup
    {
        private const string GroundTexturePath =
            "Assets/ART/Textures/Minimap Ground.png";
        private const string MarkerTexturePath =
            "Assets/ART/Textures/Minimap Marker.png";

        static HudSceneSetup()
        {
            EditorApplication.delayCall += Setup;
        }

        [MenuItem("ScoopZ/Setup Scene HUD")]
        public static void Setup()
        {
            if (EditorApplication.isPlaying)
            {
                return;
            }

            if (GameObject.Find("HUD Canvas") != null &&
                GameObject.Find("Minimap Field Points") != null)
            {
                return;
            }

            EnsureCircleTexture(
                GroundTexturePath,
                new Color(0.93f, 0.89f, 0.76f, 1f));
            EnsureCircleTexture(MarkerTexturePath, Color.white);

            MinimapFieldMap fieldMap = EnsureFieldPoints();
            Canvas canvas = EnsureCanvas();
            EnsureSplitter(canvas.transform);
            EnsureTimer(canvas.transform);

            SetupPlayerHud(
                canvas.transform,
                "Player 1",
                1,
                fieldMap,
                "Assets/ART/Textures/Player 1 Panel Sprite Sheet.png",
                "Assets/ART/Textures/Player 1 Dash.png",
                "Assets/ART/Textures/Player 1 Map Frame.png",
                "Assets/ART/Textures/Player 1 N Pole .png");
            SetupPlayerHud(
                canvas.transform,
                "Player 2",
                2,
                fieldMap,
                "Assets/ART/Textures/Player 2 Panel Sprite Sheet.png",
                "Assets/ART/Textures/Player 2 Dash.png",
                "Assets/ART/Textures/Player 2 Map Frame.png",
                "Assets/ART/Textures/Player 2 N Pole.png");

            EditorSceneManager.MarkSceneDirty(
                EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
        }

        private static MinimapFieldMap EnsureFieldPoints()
        {
            GameObject root = GameObject.Find("Minimap Field Points");
            if (root == null)
            {
                root = new GameObject("Minimap Field Points");
                GameObject field = GameObject.Find("ScoopZ Field V3");
                if (field == null)
                {
                    field = GameObject.Find("ScoopZ Field V2");
                }
                if (field != null)
                {
                    root.transform.SetParent(field.transform, false);
                }
            }

            MinimapFieldMap fieldMap =
                root.GetComponent<MinimapFieldMap>();
            if (fieldMap == null)
            {
                fieldMap = root.AddComponent<MinimapFieldMap>();
            }

            Transform[] points = new Transform[8];
            float radius = 9.2f;
            for (int i = 0; i < 8; i++)
            {
                string pointName = $"Field Point {i + 1}";
                Transform point = root.transform.Find(pointName);
                if (point == null)
                {
                    GameObject pointObject = new GameObject(pointName);
                    pointObject.transform.SetParent(root.transform, false);
                    float angle = -i * 45f * Mathf.Deg2Rad;
                    pointObject.transform.position = new Vector3(
                        Mathf.Sin(angle) * radius,
                        0.7f,
                        Mathf.Cos(angle) * radius);
                    point = pointObject.transform;
                }

                points[i] = point;
            }

            fieldMap.Configure(points);
            EditorUtility.SetDirty(fieldMap);
            return fieldMap;
        }

        private static Canvas EnsureCanvas()
        {
            GameObject canvasObject = GameObject.Find("HUD Canvas");
            if (canvasObject == null)
            {
                canvasObject = new GameObject(
                    "HUD Canvas",
                    typeof(RectTransform),
                    typeof(Canvas),
                    typeof(CanvasScaler),
                    typeof(GraphicRaycaster));
                GameObject hud = GameObject.Find("HUD");
                if (hud != null)
                {
                    canvasObject.transform.SetParent(hud.transform, false);
                }
            }

            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            CanvasScaler scaler =
                canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode =
                CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        private static void EnsureSplitter(Transform canvas)
        {
            RawImage splitter = EnsureRawImage(
                canvas,
                "Screen Splitter",
                LoadTexture("Assets/ART/Textures/Screen Splitor.png"),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(42f, 1080f));
            RectTransform rect = splitter.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(42f, 0f);
        }

        private static void EnsureTimer(Transform canvas)
        {
            RawImage timerFrame = EnsureRawImage(
                canvas,
                "Match Timer Text",
                LoadTexture("Assets/ART/Textures/Timer v2.jpeg"),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 451f),
                new Vector2(200f, 200f));
            AttachSpriteSheet(
                timerFrame,
                "Assets/ART/Textures/Timer v2.jpeg");

            Text timerText = EnsureText(
                timerFrame.transform,
                "Match Timer Text",
                "03:00",
                36,
                TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, -28f),
                new Vector2(150f, 48f));
            timerText.color = new Color(0.36f, 0.18f, 0.08f, 1f);

            TimerDisplay timerDisplay =
                Object.FindFirstObjectByType<TimerDisplay>();
            if (timerDisplay != null)
            {
                timerDisplay.BindTimerText(timerText);
                EditorUtility.SetDirty(timerDisplay);
            }
        }

        private static void SetupPlayerHud(
            Transform canvas,
            string playerName,
            int playerId,
            MinimapFieldMap fieldMap,
            string panelPath,
            string dashPath,
            string framePath,
            string polePath)
        {
            bool isPlayerOne = playerId == 1;
            RectTransform hudRoot = EnsureRect(
                canvas,
                $"{playerName} HUD",
                isPlayerOne ? new Vector2(0f, 0f) : new Vector2(0.5f, 0f),
                isPlayerOne ? new Vector2(0.5f, 1f) : new Vector2(1f, 1f),
                Vector2.zero,
                Vector2.zero);
            hudRoot.offsetMin = Vector2.zero;
            hudRoot.offsetMax = Vector2.zero;

            RawImage overlay = EnsureRawImage(
                hudRoot,
                "Dirty Overlay",
                Texture2D.whiteTexture,
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero);
            overlay.rectTransform.offsetMin = Vector2.zero;
            overlay.rectTransform.offsetMax = Vector2.zero;
            overlay.color = new Color(0.25f, 0.18f, 0.12f, 0.42f);
            overlay.enabled = false;
            overlay.raycastTarget = false;

            RawImage reticle = CreateReticle(hudRoot);
            RectTransform panel = CreatePanel(
                hudRoot,
                playerId,
                panelPath,
                dashPath,
                out Text scoreText,
                out RawImage[] dashImages,
                out Text prompt,
                out RawImage baseSwatch,
                out RawImage toppingSwatch);
            CreateMinimap(
                hudRoot,
                playerName,
                playerId,
                fieldMap,
                framePath,
                polePath);

            GameObject player = GameObject.Find(playerName);
            PlayerHudController hudController =
                player != null
                    ? player.GetComponent<PlayerHudController>()
                    : null;
            if (hudController != null)
            {
                hudController.BindHud(
                    scoreText,
                    dashImages,
                    overlay,
                    reticle,
                    prompt,
                    baseSwatch,
                    toppingSwatch);
                EditorUtility.SetDirty(hudController);
            }

            _ = panel;
        }

        private static RectTransform CreatePanel(
            Transform hudRoot,
            int playerId,
            string panelPath,
            string dashPath,
            out Text scoreText,
            out RawImage[] dashImages,
            out Text prompt,
            out RawImage baseSwatch,
            out RawImage toppingSwatch)
        {
            bool isPlayerOne = playerId == 1;
            RawImage panelImage = EnsureRawImage(
                hudRoot,
                $"Player {playerId} Panel",
                LoadTexture(panelPath),
                isPlayerOne ? new Vector2(0f, 1f) : new Vector2(1f, 1f),
                isPlayerOne ? new Vector2(0f, 1f) : new Vector2(1f, 1f),
                isPlayerOne
                    ? new Vector2(375.2f, -109f)
                    : new Vector2(-375.2f, -109f),
                new Vector2(284.4444f, 142.2222f));
            AttachSpriteSheet(panelImage, panelPath);

            RawImage kingImage = EnsureRawImage(
                panelImage.transform,
                "King Icon",
                LoadTexture("Assets/ART/Textures/King Sprite Sheet.png"),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                isPlayerOne
                    ? new Vector2(-14.6f, 15.3f)
                    : new Vector2(14.6f, 15.3f),
                new Vector2(48f, 48f));
            AttachSpriteSheet(
                kingImage,
                "Assets/ART/Textures/King Sprite Sheet.png");

            scoreText = EnsureText(
                panelImage.transform,
                "Score",
                "0",
                34,
                TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                isPlayerOne
                    ? new Vector2(36f, 28f)
                    : new Vector2(-36f, 28f),
                new Vector2(80f, 44f));

            dashImages = new RawImage[3];
            Texture2D dashTexture = LoadTexture(dashPath);
            float dashStart = isPlayerOne ? -70f : -70f;
            for (int i = 0; i < 3; i++)
            {
                dashImages[i] = EnsureRawImage(
                    panelImage.transform,
                    $"Dash {i + 1}",
                    dashTexture,
                    new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f),
                    new Vector2(dashStart + i * 70f, -35f),
                    new Vector2(42.66667f, 21.333336f));
            }

            baseSwatch = EnsureRawImage(
                panelImage.transform,
                "Base Swatch",
                Texture2D.whiteTexture,
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(28f, -18f),
                new Vector2(16f, 16f));
            toppingSwatch = EnsureRawImage(
                panelImage.transform,
                "Topping Swatch",
                Texture2D.whiteTexture,
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(150f, -18f),
                new Vector2(16f, 16f));
            prompt = EnsureText(
                panelImage.transform,
                "Pickup Prompt",
                string.Empty,
                16,
                TextAnchor.MiddleLeft,
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(120f, -40f),
                new Vector2(240f, 22f));
            prompt.enabled = false;

            return panelImage.rectTransform;
        }

        private static void CreateMinimap(
            Transform hudRoot,
            string playerName,
            int playerId,
            MinimapFieldMap fieldMap,
            string framePath,
            string polePath)
        {
            bool isPlayerOne = playerId == 1;
            RectTransform minimapRoot = EnsureRect(
                hudRoot,
                $"{playerName} Map",
                isPlayerOne ? new Vector2(0f, 1f) : new Vector2(1f, 1f),
                isPlayerOne ? new Vector2(0f, 1f) : new Vector2(1f, 1f),
                isPlayerOne
                    ? new Vector2(125f, -125f)
                    : new Vector2(-125f, -125f),
                new Vector2(230f, 230f));

            EnsureRawImage(
                minimapRoot,
                "Ground",
                LoadTexture(GroundTexturePath),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(158f, 158f));

            RectTransform mapArea = EnsureRect(
                minimapRoot,
                "Map Area",
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(158f, 158f));

            RawImage[] markers = new RawImage[24];
            Texture2D markerTexture = LoadTexture(MarkerTexturePath);
            for (int i = 0; i < markers.Length; i++)
            {
                markers[i] = EnsureRawImage(
                    mapArea,
                    $"Marker {i + 1:00}",
                    markerTexture,
                    new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f),
                    Vector2.zero,
                    new Vector2(14f, 14f));
                markers[i].enabled = false;
            }

            EnsureRawImage(
                minimapRoot,
                "Frame",
                LoadTexture(framePath),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(230f, 230f));

            RawImage pole = EnsureRawImage(
                minimapRoot,
                "North Pole",
                LoadTexture(polePath),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 86f),
                new Vector2(42f, 38f));

            MinimapController controller =
                minimapRoot.GetComponent<MinimapController>();
            if (controller == null)
            {
                controller =
                    minimapRoot.gameObject.AddComponent<MinimapController>();
            }

            GameObject player = GameObject.Find(playerName);
            controller.Configure(
                player != null ? player.transform : null,
                mapArea,
                pole.rectTransform,
                markers,
                fieldMap,
                Object.FindFirstObjectByType<IngredientSpawner>(),
                Object.FindFirstObjectByType<CustomerSpawner>(),
                playerId);
            EditorUtility.SetDirty(controller);
        }

        private static RawImage CreateReticle(Transform hudRoot)
        {
            Texture2D aimTexture =
                AssetDatabase.LoadAssetAtPath<Texture2D>(
                    "Assets/ART/Textures/Aim.png");
            return EnsureRawImage(
                hudRoot,
                "Aim Reticle",
                aimTexture != null ? aimTexture : Texture2D.whiteTexture,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(64f, 64f));
        }

        private static RectTransform EnsureRect(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 anchoredPosition,
            Vector2 sizeDelta)
        {
            Transform existing = parent.Find(name);
            GameObject target =
                existing != null
                    ? existing.gameObject
                    : new GameObject(name, typeof(RectTransform));
            if (existing == null)
            {
                target.transform.SetParent(parent, false);
            }

            RectTransform rect = target.GetComponent<RectTransform>();
            if (existing == null)
            {
                rect.anchorMin = anchorMin;
                rect.anchorMax = anchorMax;
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = anchoredPosition;
                rect.sizeDelta = sizeDelta;
                rect.localScale = Vector3.one;
                rect.localRotation = Quaternion.identity;
            }

            return rect;
        }

        private static RawImage EnsureRawImage(
            Transform parent,
            string name,
            Texture texture,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 anchoredPosition,
            Vector2 sizeDelta)
        {
            RectTransform rect = EnsureRect(
                parent,
                name,
                anchorMin,
                anchorMax,
                anchoredPosition,
                sizeDelta);
            RawImage image = rect.GetComponent<RawImage>();
            if (image == null)
            {
                image = rect.gameObject.AddComponent<RawImage>();
                image.texture = texture;
                image.raycastTarget = false;
            }
            else if (image.texture == null)
            {
                image.texture = texture;
            }

            return image;
        }

        private static void AttachSpriteSheet(RawImage image, string sheetPath)
        {
            if (image == null)
            {
                return;
            }

            Texture2D sheet = LoadTexture(sheetPath);
            if (sheet != null)
            {
                image.texture = sheet;
            }

            image.uvRect = new Rect(0f, 1f - 1f / 6f, 1f / 6f, 1f / 6f);
            SpriteSheetAnimator animator =
                image.GetComponent<SpriteSheetAnimator>();
            if (animator == null)
            {
                animator = image.gameObject.AddComponent<SpriteSheetAnimator>();
            }

            SerializedObject serialized = new SerializedObject(animator);
            serialized.FindProperty("spriteSheet").objectReferenceValue = sheet;
            serialized.FindProperty("columns").intValue = 6;
            serialized.FindProperty("rows").intValue = 6;
            serialized.FindProperty("framesPerSecond").floatValue = 12f;
            serialized.FindProperty("keyBlackBackground").boolValue = true;
            serialized.FindProperty("blackKeyThreshold").intValue = 18;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Text EnsureText(
            Transform parent,
            string name,
            string value,
            int fontSize,
            TextAnchor alignment,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 anchoredPosition,
            Vector2 sizeDelta)
        {
            RectTransform rect = EnsureRect(
                parent,
                name,
                anchorMin,
                anchorMax,
                anchoredPosition,
                sizeDelta);
            Text text = rect.GetComponent<Text>();
            if (text == null)
            {
                text = rect.gameObject.AddComponent<Text>();
                text.font =
                    Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                text.fontSize = fontSize;
                text.alignment = alignment;
                text.color = Color.white;
                text.fontStyle = FontStyle.Bold;
                text.raycastTarget = false;
                text.text = value;
            }

            return text;
        }

        private static Texture2D LoadTexture(string path)
        {
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void EnsureCircleTexture(string path, Color color)
        {
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(path) != null)
            {
                return;
            }

            const int size = 128;
            Texture2D texture = new Texture2D(
                size,
                size,
                TextureFormat.ARGB32,
                false);
            float radius = (size - 1) * 0.5f;
            Vector2 center = new Vector2(radius, radius);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance =
                        Vector2.Distance(new Vector2(x, y), center);
                    texture.SetPixel(
                        x,
                        y,
                        distance <= radius ? color : Color.clear);
                }
            }

            texture.Apply();
            System.IO.File.WriteAllBytes(
                path,
                texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            TextureImporter importer =
                AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
        }
    }
}
#endif
