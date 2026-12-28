#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ScoopZ.Editor
{
    [InitializeOnLoad]
    public static class LightingCloseupCapture
    {
        private const string Folder = "Temp/LightingCloseups";
        private const string RequestPath = Folder + "/request.txt";
        private const string ReadyPath = Folder + "/ready.txt";

        private struct Shot
        {
            public Vector3 Target;
            public Vector3 Euler;
            public float Size;
        }

        private static readonly Shot[] Shots =
        {
            new Shot { Target = new Vector3(0f, 1.7f, -4f), Euler = new Vector3(6f, 0f, 0f), Size = 6.2f },
            new Shot { Target = new Vector3(0f, 1.7f, 4f), Euler = new Vector3(6f, 180f, 0f), Size = 6.2f },
            new Shot { Target = new Vector3(-4f, 1.7f, 0f), Euler = new Vector3(6f, 90f, 0f), Size = 6.2f },
            new Shot { Target = new Vector3(4f, 1.7f, 0f), Euler = new Vector3(6f, -90f, 0f), Size = 6.2f },
            new Shot { Target = new Vector3(0f, 2.1f, -8f), Euler = new Vector3(8f, 0f, 0f), Size = 2.6f },
            new Shot { Target = new Vector3(0f, 2.1f, -8f), Euler = new Vector3(8f, 180f, 0f), Size = 2.6f }
        };

        private static int lastFramed = -1;

        static LightingCloseupCapture()
        {
            Directory.CreateDirectory(Folder);
            EditorApplication.update += Tick;
        }

        private static void Tick()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            if (!File.Exists(RequestPath))
            {
                return;
            }

            string raw;
            try
            {
                raw = File.ReadAllText(RequestPath).Trim();
            }
            catch (IOException)
            {
                return;
            }

            if (!int.TryParse(raw, out int index))
            {
                return;
            }

            if (index < 0 || index >= Shots.Length || index == lastFramed)
            {
                return;
            }

            SceneView sceneView = SceneView.lastActiveSceneView;
            if (sceneView == null)
            {
                return;
            }

            Shot shot = Shots[index];
            sceneView.sceneLighting = true;
            sceneView.sceneViewState.showImageEffects = true;
            sceneView.LookAt(shot.Target, Quaternion.Euler(shot.Euler), shot.Size);
            sceneView.Focus();
            sceneView.Repaint();
            lastFramed = index;
            File.WriteAllText(ReadyPath, index.ToString());
        }
    }
}
#endif
