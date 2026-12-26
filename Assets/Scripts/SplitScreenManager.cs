using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class SplitScreenManager : MonoBehaviour
    {
        [SerializeField] private Camera playerOneCamera;
        [SerializeField] private Camera playerTwoCamera;
        [SerializeField] private float splitBorderWidth = 4f;
        [SerializeField] private Color splitBorderColor =
            new Color(0.08f, 0.12f, 0.22f, 1f);

        private bool configured;

        public void Initialize(Camera firstCamera, Camera secondCamera)
        {
            playerOneCamera = firstCamera;
            playerTwoCamera = secondCamera;
        }

        public bool Configure()
        {
            if (playerOneCamera == null || playerTwoCamera == null)
            {
                Debug.LogError("SplitScreenManager requires two camera references.", this);
                return false;
            }

            playerOneCamera.rect = new Rect(0f, 0f, 0.5f, 1f);
            playerTwoCamera.rect = new Rect(0.5f, 0f, 0.5f, 1f);
            playerOneCamera.depth = 0f;
            playerTwoCamera.depth = 1f;
            configured = true;
            return true;
        }

        private void OnGUI()
        {
            if (!configured)
            {
                return;
            }

            Rect borderRect = new Rect(
                Screen.width * 0.5f - splitBorderWidth * 0.5f,
                0f,
                splitBorderWidth,
                Screen.height);
            Color previousColor = GUI.color;
            GUI.color = splitBorderColor;
            GUI.DrawTexture(
                borderRect,
                Texture2D.whiteTexture);
            GUI.color = previousColor;
        }
    }
}
