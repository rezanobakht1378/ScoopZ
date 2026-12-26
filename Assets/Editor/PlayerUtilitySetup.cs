#if UNITY_EDITOR
using ScoopZ;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ScoopZ.Editor
{
    [InitializeOnLoad]
    public static class PlayerUtilitySetup
    {
        static PlayerUtilitySetup()
        {
            EditorApplication.delayCall += Setup;
        }

        [MenuItem("ScoopZ/Setup Player Utilities")]
        public static void Setup()
        {
            if (EditorApplication.isPlaying)
            {
                return;
            }

            ConfigurePlayer(
                "Player 1",
                new PlayerInputHandler.KeyboardKeyBindings
                {
                    forward = UnityEngine.InputSystem.Key.W,
                    backward = UnityEngine.InputSystem.Key.S,
                    left = UnityEngine.InputSystem.Key.A,
                    right = UnityEngine.InputSystem.Key.D,
                    pickup = UnityEngine.InputSystem.Key.E,
                    shoot = UnityEngine.InputSystem.Key.Space,
                    rotateLeft = UnityEngine.InputSystem.Key.Q,
                    rotateRight = UnityEngine.InputSystem.Key.R,
                    dash = UnityEngine.InputSystem.Key.LeftShift
                },
                1,
                new Rect(0.03f, 0.79f, 0.18f, 0.18f),
                new Rect(0f, 0f, 0.5f, 1f));

            ConfigurePlayer(
                "Player 2",
                new PlayerInputHandler.KeyboardKeyBindings
                {
                    forward = UnityEngine.InputSystem.Key.UpArrow,
                    backward = UnityEngine.InputSystem.Key.DownArrow,
                    left = UnityEngine.InputSystem.Key.LeftArrow,
                    right = UnityEngine.InputSystem.Key.RightArrow,
                    pickup = UnityEngine.InputSystem.Key.RightCtrl,
                    shoot = UnityEngine.InputSystem.Key.RightShift,
                    rotateLeft = UnityEngine.InputSystem.Key.Numpad4,
                    rotateRight = UnityEngine.InputSystem.Key.Numpad6,
                    dash = UnityEngine.InputSystem.Key.Numpad0
                },
                2,
                new Rect(0.53f, 0.79f, 0.18f, 0.18f),
                new Rect(0.5f, 0f, 0.5f, 1f));

            ConfigureTimer();

            EditorSceneManager.MarkSceneDirty(
                EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
        }

        private static void ConfigurePlayer(
            string playerName,
            PlayerInputHandler.KeyboardKeyBindings bindings,
            int playerId,
            Rect minimapRect,
            Rect playerViewport)
        {
            GameObject player = GameObject.Find(playerName);
            if (player == null)
            {
                Debug.LogError(
                    $"Player utility setup could not find '{playerName}'.");
                return;
            }

            PlayerInputHandler inputHandler =
                player.GetComponent<PlayerInputHandler>();
            if (inputHandler == null)
            {
                inputHandler =
                    player.AddComponent<PlayerInputHandler>();
            }
            inputHandler.Configure(bindings);

            Camera playerCamera =
                player.GetComponentInChildren<Camera>();
            PlayerCameraController cameraController =
                playerCamera?.GetComponent<PlayerCameraController>();
            if (cameraController != null)
            {
                cameraController.Configure(
                    60f,
                    new Vector3(0f, 1.6f, 0f),
                    inputHandler,
                    90f);
            }

            string minimapName = $"{playerName} Minimap";
            GameObject minimapObject =
                GameObject.Find(minimapName);
            if (minimapObject == null)
            {
                minimapObject = new GameObject(minimapName);
            }

            Camera minimapCamera =
                minimapObject.GetComponent<Camera>();
            if (minimapCamera != null)
            {
                UnityEngine.Object.DestroyImmediate(minimapCamera);
            }

            MinimapController minimapController =
                minimapObject.GetComponent<MinimapController>();
            if (minimapController == null)
            {
                minimapController =
                    minimapObject.AddComponent<MinimapController>();
            }

            minimapController.Configure(
                player.transform,
                AssetDatabase.LoadAssetAtPath<Texture2D>(
                    "Assets/ART/Textures/ArenaField.png"),
                minimapRect,
                GameObject.Find("Ingredient Spawner")
                    ?.GetComponent<IngredientSpawner>());

            PlayerHudController hudController =
                player.GetComponent<PlayerHudController>();
            if (hudController == null)
            {
                hudController =
                    player.AddComponent<PlayerHudController>();
            }

            hudController.Configure(
                player.GetComponent<PlayerInventory>(),
                player.GetComponent<PlayerController>(),
                player.GetComponent<PlayerPickupController>(),
                playerCamera,
                playerId,
                playerViewport);
        }

        private static void ConfigureTimer()
        {
            GameObject timerObject =
                GameObject.Find("Match Timer");
            if (timerObject == null)
            {
                timerObject = new GameObject("Match Timer");
            }

            MatchTimer matchTimer =
                timerObject.GetComponent<MatchTimer>();
            if (matchTimer == null)
            {
                matchTimer =
                    timerObject.AddComponent<MatchTimer>();
            }
            matchTimer.Configure(180f, 60f, 60f);

            TimerDisplay timerDisplay =
                timerObject.GetComponent<TimerDisplay>();
            if (timerDisplay == null)
            {
                timerDisplay =
                    timerObject.AddComponent<TimerDisplay>();
            }
            timerDisplay.Configure(matchTimer);
        }
    }
}
#endif
