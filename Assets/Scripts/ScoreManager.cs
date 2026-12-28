using UnityEngine;

namespace ScoopZ
{
    public static class ScoreManager
    {
        private static readonly int[] Scores =
            new int[3];

        public static int GetScore(int playerId)
        {
            if (playerId < 1 || playerId >= Scores.Length)
            {
                return 0;
            }

            return Scores[playerId];
        }

        public static void AddScore(int playerId, int points)
        {
            if (playerId < 1 || playerId >= Scores.Length)
            {
                return;
            }

            Scores[playerId] = Mathf.Max(0, Scores[playerId] + points);
        }

        public static void Reset()
        {
            for (int i = 0; i < Scores.Length; i++)
            {
                Scores[i] = 0;
            }
        }

        public static bool HasLead(int playerId)
        {
            int otherPlayerId = playerId == 1 ? 2 : 1;
            return GetScore(playerId) > GetScore(otherPlayerId);
        }
    }
}
