#if UNITY_EDITOR
using ScoopZ;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ScoopZ.Editor
{
    [InitializeOnLoad]
    public static class ComicStorySetup
    {
        private const string ScenePath = "Assets/Scenes/ComicStory.unity";
        private const string PrototypeScenePath = "Assets/Scenes/ScoopZPrototype.unity";
        private const string PanelFolder = "Assets/ART/Textures/Comic Panels";
        private const string StoryBackgroundPath = "Assets/ART/Audios/Story background.mp3";

        private static int spriteRetryCount;

        private static readonly Rect[] PanelRects =
        {
            new Rect(9f, 8f, 479f, 505f),
            new Rect(440f, 9f, 296f, 505f),
            new Rect(665f, 8f, 409f, 509f),
            new Rect(1021f, 10f, 508f, 531f),
            new Rect(7f, 521f, 617f, 491f),
            new Rect(573f, 521f, 404f, 491f),
            new Rect(916f, 526f, 614f, 485f)
        };

        static ComicStorySetup()
        {
            EditorApplication.delayCall += Setup;
        }

        [MenuItem("ScoopZ/Setup Comic Story")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            if (!EnsureSpritesImported())
            {
                spriteRetryCount++;
                if (spriteRetryCount < 20)
                {
                    EditorApplication.delayCall += Setup;
                }

                return;
            }

            spriteRetryCount = 0;

            EnsureBuildSettings();

            if (!System.IO.File.Exists(ScenePath))
            {
                CreateComicScene();
                return;
            }

            string sceneText = System.IO.File.ReadAllText(ScenePath);
            if (sceneText.Contains("c1a0b2c3d4e546f7a8b9c0d1e2f3a420") &&
                sceneText.Contains("c1a0b2c3d4e546f7a8b9c0d1e2f3a411") &&
                sceneText.Contains("ScoopZPrototype") &&
                sceneText.Contains("d5d188752b357944288bfac530cc22d1") &&
                !sceneText.Contains("backgroundSprite:"))
            {
                return;
            }

            RepairExistingScene();
        }

        private static bool EnsureSpritesImported()
        {
            bool ready = true;
            for (int i = 1; i <= 7; i++)
            {
                ready &= ConfigureSprite(PanelFolder + "/Panel " + i + ".png");
            }

            return ready;
        }

        private static bool ConfigureSprite(string path)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                importer = AssetImporter.GetAtPath(path) as TextureImporter;
            }

            if (importer == null)
            {
                return false;
            }

            bool changed = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                changed = true;
            }

            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                changed = true;
            }

            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                changed = true;
            }

            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                changed = true;
            }

            if (importer.npotScale != TextureImporterNPOTScale.None)
            {
                importer.npotScale = TextureImporterNPOTScale.None;
                changed = true;
            }

            if (importer.maxTextureSize < 2048)
            {
                importer.maxTextureSize = 2048;
                changed = true;
            }

            if (changed)
            {
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path) != null;
        }

        private static void EnsureBuildSettings()
        {
            string comicGuid = AssetDatabase.AssetPathToGUID(ScenePath);
            string prototypeGuid = AssetDatabase.AssetPathToGUID(PrototypeScenePath);
            if (string.IsNullOrEmpty(comicGuid) || string.IsNullOrEmpty(prototypeGuid))
            {
                return;
            }

            EditorBuildSettingsScene[] current = EditorBuildSettings.scenes;
            bool comicFirst =
                current.Length >= 2 &&
                current[0].path == ScenePath &&
                current[0].enabled &&
                current[1].path == PrototypeScenePath &&
                current[1].enabled;
            if (comicFirst)
            {
                return;
            }

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true),
                new EditorBuildSettingsScene(PrototypeScenePath, true)
            };
        }

        private static void CreateComicScene()
        {
            Scene previous = SceneManager.GetActiveScene();
            Scene comicScene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene,
                NewSceneMode.Additive);
            SceneManager.SetActiveScene(comicScene);
            BuildSceneContents();
            EditorSceneManager.SaveScene(comicScene, ScenePath);
            EditorSceneManager.CloseScene(comicScene, true);
            if (previous.IsValid())
            {
                SceneManager.SetActiveScene(previous);
            }

            AssetDatabase.Refresh();
            EnsureBuildSettings();
        }

        private static void RepairExistingScene()
        {
            Scene alreadyOpen = default;
            bool wasOpen = false;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene openScene = SceneManager.GetSceneAt(i);
                if (openScene.path == ScenePath)
                {
                    alreadyOpen = openScene;
                    wasOpen = true;
                    break;
                }
            }

            Scene comicScene = wasOpen
                ? alreadyOpen
                : EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            ComicStoryController controller = FindInScene<ComicStoryController>(comicScene);
            bool needsRepair =
                controller == null ||
                FindInScene<Camera>(comicScene) == null;

            if (controller != null)
            {
                SerializedObject serialized = new SerializedObject(controller);
                SerializedProperty panels = serialized.FindProperty("panelSprites");
                SerializedProperty storyClip = serialized.FindProperty("storyBackgroundClip");
                needsRepair |= panels == null || panels.arraySize != 7;
                needsRepair |= storyClip == null || storyClip.objectReferenceValue == null;
                if (panels != null && panels.arraySize == 7)
                {
                    for (int i = 0; i < 7; i++)
                    {
                        if (panels.GetArrayElementAtIndex(i).objectReferenceValue == null)
                        {
                            needsRepair = true;
                            break;
                        }
                    }
                }
            }

            if (needsRepair)
            {
                Scene previous = SceneManager.GetActiveScene();
                SceneManager.SetActiveScene(comicScene);
                ClearSceneRoots(comicScene);
                BuildSceneContents();
                EditorSceneManager.SaveScene(comicScene);
                if (previous.IsValid())
                {
                    SceneManager.SetActiveScene(previous);
                }
            }

            if (!wasOpen)
            {
                EditorSceneManager.CloseScene(comicScene, true);
            }
        }

        private static void BuildSceneContents()
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.11f, 0.03f, 0.2f, 1f);
            camera.orthographic = true;
            cameraObject.AddComponent<AudioListener>();
            cameraObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();

            GameObject canvasObject = new GameObject(
                "Comic Canvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster),
                typeof(ComicStoryController));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            ComicStoryController controller =
                canvasObject.GetComponent<ComicStoryController>();
            SerializedObject serialized = new SerializedObject(controller);
            SerializedProperty panels = serialized.FindProperty("panelSprites");
            SerializedProperty rects = serialized.FindProperty("panelRects");
            panels.arraySize = 7;
            rects.arraySize = 7;
            for (int i = 0; i < 7; i++)
            {
                panels.GetArrayElementAtIndex(i).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<Sprite>(
                        PanelFolder + "/Panel " + (i + 1) + ".png");
                rects.GetArrayElementAtIndex(i).rectValue = PanelRects[i];
            }

            serialized.FindProperty("sourceSize").vector2Value = new Vector2(1536f, 1024f);
            serialized.FindProperty("panelIntervalSeconds").floatValue = 3f;
            serialized.FindProperty("fadeDuration").floatValue = 0.7f;
            serialized.FindProperty("holdAfterLastPanelSeconds").floatValue = 3f;
            serialized.FindProperty("nextSceneName").stringValue = "ScoopZPrototype";
            serialized.FindProperty("storyBackgroundClip").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<AudioClip>(StoryBackgroundPath);
            serialized.FindProperty("storyBackgroundVolume").floatValue = 0.7f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            GameObject eventSystemObject = new GameObject("EventSystem");
            eventSystemObject.AddComponent<EventSystem>();
            eventSystemObject.AddComponent<InputSystemUIInputModule>();
        }

        private static void ClearSceneRoots(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                Object.DestroyImmediate(roots[i]);
            }
        }

        private static T FindInScene<T>(Scene scene) where T : Component
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                T component = roots[i].GetComponentInChildren<T>(true);
                if (component != null)
                {
                    return component;
                }
            }

            return null;
        }
    }
}
#endif

