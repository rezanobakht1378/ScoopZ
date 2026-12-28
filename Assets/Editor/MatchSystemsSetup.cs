#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using ScoopZ;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

namespace ScoopZ.Editor
{
    [InitializeOnLoad]
    public static class MatchSystemsSetup
    {
        private const string MixerPath =
            "Assets/ART/Audios/ScoopZMixer.mixer";
        private const string TimerSheetPath =
            "Assets/ART/Textures/Timer v2.jpeg";
        private const string OrderPrefabFolder =
            "Assets/Prefabs/Full Icecream";

        static MatchSystemsSetup()
        {
            EditorApplication.delayCall += Setup;
        }

        [MenuItem("ScoopZ/Setup Match Systems")]
        public static void Setup()
        {
            if (EditorApplication.isPlaying)
            {
                return;
            }

            if (GameObject.Find("GameController") == null)
            {
                return;
            }

            ConfigureTimerSheet();
            ConfigureTimerHud();
            ConfigureAudio();
            ConfigureCreditsHud();
            ConfigurePlayerIcons();
            ConfigureRecipeDisplays();
            ConfigureHitHandler();

            EditorSceneManager.MarkSceneDirty(
                EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
        }

        private static void ConfigureTimerSheet()
        {
            TextureImporter importer =
                AssetImporter.GetAtPath(TimerSheetPath) as TextureImporter;
            if (importer == null)
            {
                return;
            }

            bool dirty = false;
            if (!importer.isReadable)
            {
                importer.isReadable = true;
                dirty = true;
            }

            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                dirty = true;
            }

            if (importer.textureType != TextureImporterType.Default)
            {
                importer.textureType = TextureImporterType.Default;
                dirty = true;
            }

            if (importer.spriteImportMode != SpriteImportMode.None)
            {
                importer.spriteImportMode = SpriteImportMode.None;
                dirty = true;
            }

            if (importer.npotScale != TextureImporterNPOTScale.ToNearest)
            {
                importer.npotScale = TextureImporterNPOTScale.ToNearest;
                dirty = true;
            }

            if (dirty)
            {
                importer.SaveAndReimport();
            }
        }

        private static void ConfigureTimerHud()
        {
            GameObject timerObject = FindTimerFrame();
            if (timerObject == null)
            {
                return;
            }

            Texture2D sheet =
                AssetDatabase.LoadAssetAtPath<Texture2D>(TimerSheetPath);
            RawImage image = timerObject.GetComponent<RawImage>();
            if (image != null && sheet != null)
            {
                image.texture = sheet;
                image.uvRect = new Rect(0f, 1f - 1f / 6f, 1f / 6f, 1f / 6f);
                EditorUtility.SetDirty(image);
            }

            RectTransform rect = timerObject.GetComponent<RectTransform>();
            if (rect != null)
            {
                rect.sizeDelta = new Vector2(320f, 180f);
                EditorUtility.SetDirty(rect);
            }

            SpriteSheetAnimator animator =
                timerObject.GetComponent<SpriteSheetAnimator>();
            if (animator != null && sheet != null)
            {
                SerializedObject serialized = new SerializedObject(animator);
                serialized.FindProperty("spriteSheet").objectReferenceValue =
                    sheet;
                serialized.FindProperty("columns").intValue = 6;
                serialized.FindProperty("rows").intValue = 6;
                serialized.FindProperty("framesPerSecond").floatValue = 12f;
                serialized.FindProperty("keyBlackBackground").boolValue = true;
                serialized.FindProperty("blackKeyThreshold").intValue = 28;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void ConfigureAudio()
        {
            EnsureFolder("Assets/ART", "Audios");
            SetClipsTwoDimensional("Assets/ART/Audios");

            AudioMixer mixer = EnsureMixer();
            AudioMixerGroup musicGroup = FindGroup(mixer, "Music");
            AudioMixerGroup voiceGroup = FindGroup(mixer, "Voice");
            AudioMixerGroup sfxGroup = FindGroup(mixer, "SFX");

            GameObject audioObject = GameObject.Find("Audio Controller");
            if (audioObject == null)
            {
                audioObject = new GameObject("Audio Controller");
                GameObject match = GameObject.Find("Match");
                if (match != null)
                {
                    audioObject.transform.SetParent(match.transform, false);
                }
            }

            AudioController controller =
                audioObject.GetComponent<AudioController>();
            if (controller == null)
            {
                controller = audioObject.AddComponent<AudioController>();
            }

            AudioClip background = controller.MatchBackground;
            if (background == null)
            {
                background = AssetDatabase.LoadAssetAtPath<AudioClip>(
                    "Assets/ART/Audios/game background.wav");
            }

            controller.Configure(
                mixer,
                musicGroup,
                voiceGroup,
                sfxGroup,
                background,
                LoadClips("Assets/ART/Audios/Customer Intro"),
                LoadClips("Assets/ART/Audios/Good Feedback"),
                LoadClips("Assets/ART/Audios/Bad Feedback"));
            EditorUtility.SetDirty(controller);

            GameController gameController =
                Object.FindFirstObjectByType<GameController>();
            if (gameController != null)
            {
                SerializedObject serialized =
                    new SerializedObject(gameController);
                serialized.FindProperty("audioController")
                    .objectReferenceValue = controller;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void ConfigureCreditsHud()
        {
            BindKing("Player 1", "Player 1 Panel");
            BindKing("Player 2", "Player 2 Panel");
        }

        private static void BindKing(string playerName, string panelName)
        {
            GameObject player = GameObject.Find(playerName);
            GameObject panel = GameObject.Find(panelName);
            if (player == null || panel == null)
            {
                return;
            }

            Transform king = panel.transform.Find("King");
            PlayerHudController hud =
                player.GetComponent<PlayerHudController>();
            if (hud == null || king == null)
            {
                return;
            }

            SerializedObject serialized = new SerializedObject(hud);
            serialized.FindProperty("kingIndicator").objectReferenceValue =
                king.gameObject;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            king.gameObject.SetActive(false);
        }

        private static void ConfigurePlayerIcons()
        {
            BindPlayerIcon(
                "Player 1",
                "Player 2 Camera",
                "Assets/ART/Textures/Player 1.png");
            BindPlayerIcon(
                "Player 2",
                "Player 1 Camera",
                "Assets/ART/Textures/player 2.png");
        }

        private static void BindPlayerIcon(
            string playerName,
            string cameraName,
            string spritePath)
        {
            GameObject player = GameObject.Find(playerName);
            GameObject cameraObject = GameObject.Find(cameraName);
            if (player == null)
            {
                return;
            }

            Transform existing = player.transform.Find("Player Icon");
            GameObject iconObject =
                existing != null
                    ? existing.gameObject
                    : new GameObject("Player Icon");
            iconObject.transform.SetParent(player.transform, false);
            iconObject.transform.localPosition =
                new Vector3(0f, 2.35f, 0f);

            PlayerIdentityIcon icon =
                iconObject.GetComponent<PlayerIdentityIcon>();
            if (icon == null)
            {
                icon = iconObject.AddComponent<PlayerIdentityIcon>();
            }

            Sprite sprite = LoadSprite(spritePath);
            Camera camera =
                cameraObject == null
                    ? null
                    : cameraObject.GetComponent<Camera>();
            icon.Configure(camera, sprite);
            EditorUtility.SetDirty(icon);
        }

        private static void ConfigureRecipeDisplays()
        {
            RecipeBook book =
                AssetDatabase.LoadAssetAtPath<RecipeBook>(
                    "Assets/ART/Data/RecipeBook.asset");
            GameController gameController =
                Object.FindFirstObjectByType<GameController>();
            if (book == null || gameController == null)
            {
                return;
            }

            SerializedObject serialized =
                new SerializedObject(gameController);
            SerializedProperty displays =
                serialized.FindProperty("recipeDisplays");
            displays.arraySize = book.Recipes.Count;
            for (int i = 0; i < book.Recipes.Count; i++)
            {
                IceCreamRecipe recipe = book.Recipes[i];
                SerializedProperty entry =
                    displays.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("Recipe").objectReferenceValue =
                    recipe;
                SerializedProperty prefabProperty =
                    entry.FindPropertyRelative("Prefab");
                if (prefabProperty.objectReferenceValue == null)
                {
                    prefabProperty.objectReferenceValue =
                        LoadFullIceCreamPrefab(recipe);
                }
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject LoadFullIceCreamPrefab(IceCreamRecipe recipe)
        {
            if (recipe == null)
            {
                return null;
            }

            string[] names =
            {
                recipe.RecipeId,
                recipe.RecipeId.Replace("ChocolateBar", "Chocolate bar"),
                recipe.RecipeId.Replace("Chery", "cherry"),
                recipe.RecipeId.Replace("Chery", "Cherry")
            };
            for (int i = 0; i < names.Length; i++)
            {
                GameObject prefab =
                    AssetDatabase.LoadAssetAtPath<GameObject>(
                        $"{OrderPrefabFolder}/{names[i]}.prefab");
                if (prefab != null)
                {
                    return prefab;
                }
            }

            return null;
        }

        private static void ConfigureHitHandler()
        {
            DeliveryHandler deliveryHandler =
                Object.FindFirstObjectByType<DeliveryHandler>();
            GameObject deliveryObject =
                deliveryHandler == null
                    ? null
                    : deliveryHandler.gameObject;
            if (deliveryObject == null)
            {
                return;
            }

            PlayerHitHandler hitHandler =
                deliveryObject.GetComponent<PlayerHitHandler>();
            if (hitHandler == null)
            {
                hitHandler =
                    deliveryObject.AddComponent<PlayerHitHandler>();
            }

            IngredientSpawner ingredientSpawner =
                Object.FindFirstObjectByType<IngredientSpawner>();
            ArenaGround arenaGround =
                Object.FindFirstObjectByType<ArenaGround>();
            AudioController audioController =
                Object.FindFirstObjectByType<AudioController>();
            hitHandler.Configure(
                ingredientSpawner,
                arenaGround,
                audioController,
                3f,
                5f,
                0.6f);
            EditorUtility.SetDirty(hitHandler);

            GameController gameController =
                Object.FindFirstObjectByType<GameController>();
            if (gameController != null)
            {
                SerializedObject serialized =
                    new SerializedObject(gameController);
                serialized.FindProperty("playerHitHandler")
                    .objectReferenceValue = hitHandler;
                serialized.FindProperty("playerHitDropDistance").floatValue =
                    3f;
                serialized.FindProperty("iceCreamHitStunDuration").floatValue =
                    5f;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static GameObject FindTimerFrame()
        {
            SpriteSheetAnimator[] animators =
                Object.FindObjectsByType<SpriteSheetAnimator>(
                    FindObjectsInactive.Include,
                    FindObjectsSortMode.None);
            for (int i = 0; i < animators.Length; i++)
            {
                if (animators[i] != null &&
                    animators[i].GetComponent<RawImage>() != null &&
                    animators[i].name == "Match Timer Text")
                {
                    return animators[i].gameObject;
                }
            }

            return GameObject.Find("Match Timer Text");
        }

        private static AudioMixer EnsureMixer()
        {
            AudioMixer existing =
                AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            if (existing != null)
            {
                EnsureMixerGroups(existing);
                return existing;
            }

            System.Type mixerType =
                typeof(UnityEditor.Editor).Assembly.GetType(
                    "UnityEditor.Audio.AudioMixerController");
            if (mixerType == null)
            {
                Debug.LogWarning(
                    "ScoopZ could not create an AudioMixer automatically.");
                return null;
            }

            MethodInfo createMethod = mixerType.GetMethod(
                "CreateMixerControllerAtPath",
                BindingFlags.Public | BindingFlags.Static);
            object controller = createMethod == null
                ? null
                : createMethod.Invoke(null, new object[] { MixerPath });
            AudioMixer mixer = controller as AudioMixer;
            if (mixer == null)
            {
                mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            }

            EnsureMixerGroups(mixer);
            return mixer;
        }

        private static void EnsureMixerGroups(AudioMixer mixer)
        {
            if (mixer == null)
            {
                return;
            }

            CreateGroupIfMissing(mixer, "Music");
            CreateGroupIfMissing(mixer, "Voice");
            CreateGroupIfMissing(mixer, "SFX");
        }

        private static void CreateGroupIfMissing(
            AudioMixer mixer,
            string groupName)
        {
            if (FindGroup(mixer, groupName) != null)
            {
                return;
            }

            System.Type mixerType = mixer.GetType();
            MethodInfo createGroup = mixerType.GetMethod(
                "CreateNewGroup",
                BindingFlags.Public | BindingFlags.Instance);
            MethodInfo addChild = mixerType.GetMethod(
                "AddChildToParent",
                BindingFlags.Public | BindingFlags.Instance);
            PropertyInfo master = mixerType.GetProperty(
                "masterGroup",
                BindingFlags.Public | BindingFlags.Instance);
            if (createGroup == null || addChild == null || master == null)
            {
                return;
            }

            object group = createGroup.Invoke(
                mixer,
                new object[] { groupName, false });
            object masterGroup = master.GetValue(mixer);
            addChild.Invoke(mixer, new[] { group, masterGroup });
            EditorUtility.SetDirty(mixer);
        }

        private static AudioMixerGroup FindGroup(
            AudioMixer mixer,
            string groupName)
        {
            if (mixer == null)
            {
                return null;
            }

            AudioMixerGroup[] groups =
                mixer.FindMatchingGroups(groupName);
            if (groups == null)
            {
                return null;
            }

            for (int i = 0; i < groups.Length; i++)
            {
                if (groups[i] != null && groups[i].name == groupName)
                {
                    return groups[i];
                }
            }

            return groups.Length > 0 ? groups[0] : null;
        }

        private static AudioClip[] LoadClips(string folder)
        {
            string[] guids = AssetDatabase.FindAssets(
                "t:AudioClip",
                new[] { folder });
            List<AudioClip> clips = new List<AudioClip>();
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                AudioClip clip =
                    AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip != null)
                {
                    clips.Add(clip);
                }
            }

            return clips.ToArray();
        }

        private static void SetClipsTwoDimensional(string folder)
        {
            string[] guids = AssetDatabase.FindAssets(
                "t:AudioClip",
                new[] { folder });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                AudioImporter importer =
                    AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null)
                {
                    continue;
                }

                SerializedObject serialized = new SerializedObject(importer);
                SerializedProperty threeD =
                    serialized.FindProperty("m_3D");
                if (threeD != null && threeD.boolValue)
                {
                    threeD.boolValue = false;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    importer.SaveAndReimport();
                }
            }
        }

        private static Sprite LoadSprite(string path)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null)
            {
                return sprite;
            }

            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is Sprite found)
                {
                    return found;
                }
            }

            return null;
        }

        private static void EnsureFolder(string parent, string child)
        {
            string path = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.CreateFolder(parent, child);
            }

            _ = Directory.Exists(path);
        }
    }
}
#endif
