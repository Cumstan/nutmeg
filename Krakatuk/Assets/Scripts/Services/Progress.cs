using UnityEngine;

namespace Krakatuk
{
    /// <summary>Unlocked levels, best score and stars per level in PlayerPrefs (IndexedDB on WebGL).</summary>
    public static class Progress
    {
        const string UnlockedKey = "unlocked";

        public static int Unlocked => Mathf.Max(1, PlayerPrefs.GetInt(UnlockedKey, 1));

        public static bool IsUnlocked(int level) => level <= Unlocked;

        public static int Best(int level) => PlayerPrefs.GetInt(BestKey(level), 0);

        /// <summary>Best star rating (0–3) for the level.</summary>
        public static int Stars(int level) => PlayerPrefs.GetInt($"stars_{level}", 0);

        /// <returns>true if this is a new record for the level.</returns>
        public static bool Submit(int level, int score, bool won, int levelCount, int stars = 0)
        {
            if (stars > Stars(level)) PlayerPrefs.SetInt($"stars_{level}", stars);
            if (won && level < levelCount && level + 1 > Unlocked)
                PlayerPrefs.SetInt(UnlockedKey, level + 1);

            bool record = score > Best(level);
            if (record) PlayerPrefs.SetInt(BestKey(level), score);
            PlayerPrefs.Save();
            return record;
        }

        static string BestKey(int level) => $"best_{level}";

        /// <summary>
        /// Save v2 put the platformer in as level 3, so the old level 3 (two nutcrackers) is now level 4:
        /// move its record and stars. Old unlocks stay valid (unlocking 3 used to mean the finale).
        /// </summary>
        public static void Migrate()
        {
            if (PlayerPrefs.GetInt("save_v", 1) >= 2) return;
            if (PlayerPrefs.HasKey(BestKey(3)))
            {
                PlayerPrefs.SetInt(BestKey(4), PlayerPrefs.GetInt(BestKey(3)));
                PlayerPrefs.SetInt("stars_4", PlayerPrefs.GetInt("stars_3", 0));
                PlayerPrefs.DeleteKey(BestKey(3));
                PlayerPrefs.DeleteKey("stars_3");
            }
            PlayerPrefs.SetInt("save_v", 2);
            PlayerPrefs.Save();
        }
    }
}
