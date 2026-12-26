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

            Scores[playerId] += points;
        }
    }
}
