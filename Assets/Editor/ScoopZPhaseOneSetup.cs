#if UNITY_EDITOR
using ScoopZ;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace ScoopZ.Editor
{
    public static class ScoopZPhaseOneSetup
    {
        private const string ScenePath = "Assets/Scenes/ScoopZPrototype.unity";

        [MenuItem("ScoopZ/Setup Phase 1 Scene")]
        public static void Create()
        {
            Scene scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene,
                NewSceneMode.Single);

            CreateDirectionalLight();
            CreateArena();

            PlayerController playerOne = CreatePlayer(
                "Player 1",
                new Vector3(-3f, 0f, 0f),
                new PlayerInputHandler.KeyboardKeyBindings
                {
                    forward = UnityEngine.InputSystem.Key.W,
                    backward = UnityEngine.InputSystem.Key.S,
                    left = UnityEngine.InputSystem.Key.A,
                    right = UnityEngine.InputSystem.Key.D,
                    pickup = UnityEngine.InputSystem.Key.E,
                    shoot = UnityEngine.InputSystem.Key.Space
                },
                "MainCamera",
                true);

            PlayerController playerTwo = CreatePlayer(
                "Player 2",
                new Vector3(3f, 0f, 0f),
                new PlayerInputHandler.KeyboardKeyBindings
                {
                    forward = UnityEngine.InputSystem.Key.UpArrow,
                    backward = UnityEngine.InputSystem.Key.DownArrow,
                    left = UnityEngine.InputSystem.Key.LeftArrow,
                    right = UnityEngine.InputSystem.Key.RightArrow,
                    pickup = UnityEngine.InputSystem.Key.RightCtrl,
                    shoot = UnityEngine.InputSystem.Key.RightShift
                },
                "Untagged",
                false);

            Camera playerOneCamera = playerOne.GetComponentInChildren<Camera>();
            Camera playerTwoCamera = playerTwo.GetComponentInChildren<Camera>();

            GameObject bootstrapperObject = new GameObject("Game Bootstrapper");
            SplitScreenManager splitScreenManager =
                bootstrapperObject.AddComponent<SplitScreenManager>();
            splitScreenManager.Initialize(playerOneCamera, playerTwoCamera);

            GameBootstrapper bootstrapper =
                bootstrapperObject.AddComponent<GameBootstrapper>();
            bootstrapper.Configure(
                splitScreenManager,
                new[] { playerOne, playerTwo });

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings();
            AssetDatabase.Refresh();
        }

        private static PlayerController CreatePlayer(
            string playerName,
            Vector3 position,
            PlayerInputHandler.KeyboardKeyBindings keyBindings,
            string cameraTag,
            bool addAudioListener)
        {
            GameObject playerObject = new GameObject(playerName);
            playerObject.transform.position = position;

            CharacterController characterController =
                playerObject.AddComponent<CharacterController>();
            characterController.height = 1.8f;
            characterController.radius = 0.35f;
            characterController.center = new Vector3(0f, 0.9f, 0f);
            characterController.skinWidth = 0.08f;
            characterController.stepOffset = 0.3f;

            PlayerInputHandler inputHandler =
                playerObject.AddComponent<PlayerInputHandler>();
            inputHandler.Configure(keyBindings);

            PlayerController controller =
                playerObject.AddComponent<PlayerController>();
            controller.Configure(inputHandler, 5f, 2f);

            GameObject cameraObject = new GameObject($"{playerName} Camera");
            cameraObject.tag = cameraTag;
            cameraObject.transform.SetParent(playerObject.transform);

            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.05f, 0.08f, 0.12f);
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;
            cameraObject.AddComponent<UniversalAdditionalCameraData>();

            if (addAudioListener)
            {
                cameraObject.AddComponent<AudioListener>();
            }

            PlayerCameraController cameraController =
                cameraObject.AddComponent<PlayerCameraController>();
            cameraController.Configure(60f, new Vector3(0f, 1.6f, 0f));

            return controller;
        }

        private static void CreateArena()
        {
            CreateCube("Ground", new Vector3(0f, -0.1f, 0f), new Vector3(20f, 0.2f, 20f));
            CreateCube("North Wall", new Vector3(0f, 1.5f, 10f), new Vector3(20f, 3f, 0.5f));
            CreateCube("South Wall", new Vector3(0f, 1.5f, -10f), new Vector3(20f, 3f, 0.5f));
            CreateCube("West Wall", new Vector3(-10f, 1.5f, 0f), new Vector3(0.5f, 3f, 20f));
            CreateCube("East Wall", new Vector3(10f, 1.5f, 0f), new Vector3(0.5f, 3f, 20f));
        }

        private static void CreateCube(string name, Vector3 position, Vector3 scale)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.position = position;
            cube.transform.localScale = scale;
        }

        private static void CreateDirectionalLight()
        {
            GameObject lightObject = new GameObject("Directional Light");
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1f;
            lightObject.transform.rotation =
                Quaternion.Euler(50f, -30f, 0f);
        }

        private static void AddSceneToBuildSettings()
        {
            EditorBuildSettingsScene[] existingScenes =
                EditorBuildSettings.scenes;
            EditorBuildSettingsScene[] updatedScenes =
                new EditorBuildSettingsScene[existingScenes.Length + 1];

            for (int i = 0; i < existingScenes.Length; i++)
            {
                updatedScenes[i] = existingScenes[i];
            }

            updatedScenes[existingScenes.Length] =
                new EditorBuildSettingsScene(ScenePath, true);
            EditorBuildSettings.scenes = updatedScenes;
        }
    }
}
#endif
