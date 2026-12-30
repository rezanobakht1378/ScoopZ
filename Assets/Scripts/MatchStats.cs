using UnityEngine;

namespace ScoopZ
{
    public static class MatchStats
    {
        private static readonly int[] CorrectDeliveries = new int[3];
        private static readonly int[] WrongDeliveries = new int[3];
        private static readonly int[] Splashed = new int[3];

        public static int GetCorrectDeliveries(int playerId)
        {
            return GetValue(CorrectDeliveries, playerId);
        }

        public static int GetWrongDeliveries(int playerId)
        {
            return GetValue(WrongDeliveries, playerId);
        }

        public static int GetSplashed(int playerId)
        {
            return GetValue(Splashed, playerId);
        }

        public static void RecordCorrectDelivery(int playerId)
        {
            Add(CorrectDeliveries, playerId, 1);
        }

        public static void RecordWrongDelivery(int playerId)
        {
            Add(WrongDeliveries, playerId, 1);
        }

        public static void RecordSplash(int playerId)
        {
            Add(Splashed, playerId, 1);
        }

        public static void Reset()
        {
            Clear(CorrectDeliveries);
            Clear(WrongDeliveries);
            Clear(Splashed);
        }

        private static int GetValue(int[] values, int playerId)
        {
            if (playerId < 1 || playerId >= values.Length)
            {
                return 0;
            }

            return values[playerId];
        }

        private static void Add(int[] values, int playerId, int amount)
        {
            if (playerId < 1 || playerId >= values.Length)
            {
                return;
            }

            values[playerId] = Mathf.Max(0, values[playerId] + amount);
        }

        private static void Clear(int[] values)
        {
            for (int i = 0; i < values.Length; i++)
            {
                values[i] = 0;
            }
        }
    }
}
