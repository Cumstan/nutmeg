using UnityEngine;

namespace Krakatuk
{
    /// <summary>Unlocked levels and best score per level in PlayerPrefs (IndexedDB on WebGL).</summary>
    public static class Progress
    {
        const string UnlockedKey = "unlocked";

        public static int Unlocked => Mathf.Max(1, PlayerPrefs.GetInt(UnlockedKey, 1));

        public static bool IsUnlocked(int level) => level <= Unlocked;

        public static int Best(int level) => PlayerPrefs.GetInt(BestKey(level), 0);

        /// <returns>true if this is a new record for the level.</returns>
        public static bool Submit(int level, int score, bool won, int levelCount)
        {
            if (won && level < levelCount && level + 1 > Unlocked)
                PlayerPrefs.SetInt(UnlockedKey, level + 1);

            bool record = score > Best(level);
            if (record) PlayerPrefs.SetInt(BestKey(level), score);
            PlayerPrefs.Save();
            return record;
        }

        static string BestKey(int level) => $"best_{level}";
    }
}
