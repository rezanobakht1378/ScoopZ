using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class SplitScreenManager : MonoBehaviour
    {
        [SerializeField] private Camera playerOneCamera;
        [SerializeField] private Camera playerTwoCamera;

        public void Initialize(Camera firstCamera, Camera secondCamera)
        {
            playerOneCamera = firstCamera;
            playerTwoCamera = secondCamera;
        }

        public bool Configure()
        {
            if (playerOneCamera == null || playerTwoCamera == null)
            {
                Debug.LogError(
                    "SplitScreenManager requires two camera references.",
                    this);
                return false;
            }

            playerOneCamera.rect = new Rect(0f, 0f, 0.5f, 1f);
            playerTwoCamera.rect = new Rect(0.5f, 0f, 0.5f, 1f);
            playerOneCamera.depth = 0f;
            playerTwoCamera.depth = 1f;
            return true;
        }
    }
}
