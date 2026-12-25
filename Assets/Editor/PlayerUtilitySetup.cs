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
                    rotateLeft = UnityEngine.InputSystem.Key.Z,
                    rotateRight = UnityEngine.InputSystem.Key.C
                },
                new Rect(0.03f, 0.03f, 0.18f, 0.18f));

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
                    rotateRight = UnityEngine.InputSystem.Key.Numpad6
                },
                new Rect(0.53f, 0.03f, 0.18f, 0.18f));

            ConfigureTimer();

            EditorSceneManager.MarkSceneDirty(
                EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
        }

        private static void ConfigurePlayer(
            string playerName,
            PlayerInputHandler.KeyboardKeyBindings bindings,
            Rect minimapRect)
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

            string minimapName = $"{playerName} Minimap Camera";
            GameObject minimapObject =
                GameObject.Find(minimapName);
            if (minimapObject == null)
            {
                minimapObject = new GameObject(minimapName);
            }

            Camera minimapCamera =
                minimapObject.GetComponent<Camera>();
            if (minimapCamera == null)
            {
                minimapCamera =
                    minimapObject.AddComponent<Camera>();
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
                minimapCamera,
                minimapRect);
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
