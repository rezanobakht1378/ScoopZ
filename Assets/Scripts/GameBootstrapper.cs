using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SplitScreenManager))]
    public sealed class GameBootstrapper : MonoBehaviour
    {
        [SerializeField] private SplitScreenManager splitScreenManager;
        [SerializeField] private PlayerController[] players;

        public void Configure(SplitScreenManager manager, PlayerController[] playerControllers)
        {
            splitScreenManager = manager;
            players = playerControllers;
        }

        private void Awake()
        {
            if (splitScreenManager == null)
            {
                splitScreenManager = GetComponent<SplitScreenManager>();
            }

            if (splitScreenManager == null)
            {
                Debug.LogError("GameBootstrapper requires a SplitScreenManager.", this);
                enabled = false;
                return;
            }

            if (!splitScreenManager.Configure())
            {
                enabled = false;
                return;
            }

            if (players == null || players.Length != 2)
            {
                Debug.LogError("GameBootstrapper requires exactly two PlayerController instances.", this);
                enabled = false;
            }
        }
    }
}
