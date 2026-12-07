using System.Collections.Generic;
using UnityEngine;

namespace Krakatuk
{
    /// <summary>
    /// Strings from Resources/loc.csv: key;ru;kk;en (semicolon-separated, '#' = comment).
    /// Missing translation falls back to ru, missing key returns the key itself.
    /// </summary>
    public static class Loc
    {
        public static readonly string[] Languages = { "ru", "kk", "en" };
        const string PrefKey = "lang";

        static Dictionary<string, string[]> table;
        static int lang = -1;

        public static event System.Action Changed;

        public static string Current => Languages[Lang];

        static int Lang
        {
            get
            {
                if (lang < 0) lang = Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, 0), 0, Languages.Length - 1);
                return lang;
            }
        }

        public static void Next()
        {
            lang = (Lang + 1) % Languages.Length;
            PlayerPrefs.SetInt(PrefKey, lang);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static string T(string key)
        {
            Load();
            if (!table.TryGetValue(key, out var row)) return key;
            var s = row[Lang];
            return string.IsNullOrEmpty(s) ? row[0] : s;
        }

        public static string T(string key, params object[] args) => string.Format(T(key), args);

        static void Load()
        {
            if (table != null) return;
            table = new Dictionary<string, string[]>();
            var asset = Resources.Load<TextAsset>("loc");
            if (asset == null) { Debug.LogError("[Loc] Resources/loc.csv not found"); return; }

            foreach (var raw in asset.text.Split('\n'))
            {
                var line = raw.TrimEnd('\r');
                if (line.Length == 0 || line[0] == '#') continue;
                var cols = line.Split(';');
                var row = new string[Languages.Length];
                for (int i = 0; i < row.Length; i++)
                    row[i] = i + 1 < cols.Length ? cols[i + 1].Replace("\\n", "\n") : "";
                table[cols[0]] = row;
            }
        }
    }
}
