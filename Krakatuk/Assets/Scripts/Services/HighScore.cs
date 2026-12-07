using UnityEngine;

namespace Krakatuk
{
    /// <summary>Best score in PlayerPrefs (IndexedDB on WebGL).</summary>
    public static class HighScore
    {
        const string Key = "best";

        public static int Best => PlayerPrefs.GetInt(Key, 0);

        /// <returns>true if this is a new record.</returns>
        public static bool Submit(int score)
        {
            if (score <= Best) return false;
            PlayerPrefs.SetInt(Key, score);
            PlayerPrefs.Save();
            return true;
        }
    }
}
