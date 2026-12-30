#if UNITY_EDITOR
using ScoopZ;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ScoopZ.Editor
{
    [InitializeOnLoad]
    public static class WinShowStatsSetup
    {
        private const string ScenePath = "Assets/Scenes/ScoopZPrototype.unity";

        static WinShowStatsSetup()
        {
            EditorApplication.delayCall += Setup;
        }

        [MenuItem("ScoopZ/Setup Win Show Stats")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != ScenePath)
            {
                return;
            }

            WinShowStatsView statsView =
                Object.FindFirstObjectByType<WinShowStatsView>(
                    FindObjectsInactive.Include);
            if (statsView == null)
            {
                return;
            }

            statsView.ApplySceneVisuals();
            EditorUtility.SetDirty(statsView);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }
    }
}
#endif
