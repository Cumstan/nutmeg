using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace Krakatuk
{
    [Serializable]
    public sealed class ScoreRow
    {
        public string name;
        public int score;
        public int waves;
    }

    /// <summary>
    /// Endless-mode leaderboard on Supabase (REST, table «scores», see tools/leaderboard.sql).
    /// Config: Resources/leaderboard.json = { "url": "https://xxx.supabase.co", "key": "&lt;anon public key&gt;" }.
    /// Without it the feature hides itself. The anon key is meant to ship in clients; row-level security
    /// lets it only read and insert.
    /// </summary>
    public static class Leaderboard
    {
        public const int NameMax = 16, TopCount = 10;

        [Serializable] sealed class Config { public string url; public string key; }
        [Serializable] sealed class Rows { public ScoreRow[] items; }

        static Config cfg;
        static bool loaded;
        static Runner runner;

        public static bool Enabled
        {
            get
            {
                if (!loaded)
                {
                    loaded = true;
                    var t = Resources.Load<TextAsset>("leaderboard");
                    if (t != null) cfg = JsonUtility.FromJson<Config>(t.text);
                }
                return cfg != null && !string.IsNullOrEmpty(cfg.url) && !string.IsNullOrEmpty(cfg.key) && cfg.key.StartsWith("eyJ");
            }
        }

        public static string PlayerName
        {
            get => PlayerPrefs.GetString("lb_name", "");
            set { PlayerPrefs.SetString("lb_name", value); PlayerPrefs.Save(); }
        }

        /// <summary>Trim, cut to <see cref="NameMax"/>, drop control characters. Empty when nothing usable is left.</summary>
        public static string CleanName(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            var sb = new System.Text.StringBuilder();
            foreach (char ch in raw.Trim())
                if (!char.IsControl(ch) && sb.Length < NameMax) sb.Append(ch);
            return sb.ToString().Trim();
        }

        /// <summary>Top scores, best first; null on any error.</summary>
        public static void Top(Action<ScoreRow[]> done) => Run(TopRoutine(done));

        /// <summary>Adds a row; done(true) on success.</summary>
        public static void Submit(string name, int score, int waves, Action<bool> done) => Run(SubmitRoutine(name, score, waves, done));

        /// <summary>Is the nickname already on the board? done(null) when the board can't be reached.</summary>
        public static void NameTaken(string name, Action<bool?> done) => Run(NameTakenRoutine(name, done));

        static IEnumerator NameTakenRoutine(string name, Action<bool?> done)
        {
            if (!Enabled) { done?.Invoke(false); yield break; }
            using var req = UnityWebRequest.Get($"{cfg.url.TrimEnd('/')}/rest/v1/scores?select=name&name=eq.{UnityWebRequest.EscapeURL(name)}&limit=1");
            Auth(req);
            req.timeout = 8;
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success) { done?.Invoke(null); yield break; }
            done?.Invoke(req.downloadHandler.text.Trim() != "[]");
        }

        static IEnumerator TopRoutine(Action<ScoreRow[]> done)
        {
            if (!Enabled) { done?.Invoke(null); yield break; }
            using var req = UnityWebRequest.Get($"{cfg.url.TrimEnd('/')}/rest/v1/scores?select=name,score,waves&order=score.desc&limit={TopCount * 5}");
            Auth(req);
            req.timeout = 10;
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success) { Debug.LogWarning("[Leaderboard] top: " + req.error); done?.Invoke(null); yield break; }
            var rows = JsonUtility.FromJson<Rows>("{\"items\":" + req.downloadHandler.text + "}");
            // One line per nickname (its best run): rows come best first, keep the first of each name.
            var seen = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var best = new System.Collections.Generic.List<ScoreRow>();
            foreach (var r in rows?.items ?? Array.Empty<ScoreRow>())
                if (best.Count < TopCount && seen.Add(r.name)) best.Add(r);
            done?.Invoke(best.ToArray());
        }

        static IEnumerator SubmitRoutine(string name, int score, int waves, Action<bool> done)
        {
            name = CleanName(name);
            if (!Enabled || name.Length == 0) { done?.Invoke(false); yield break; }
            var body = JsonUtility.ToJson(new ScoreRow { name = name, score = score, waves = waves });
            using var req = new UnityWebRequest($"{cfg.url.TrimEnd('/')}/rest/v1/scores", "POST");
            req.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(body));
            req.downloadHandler = new DownloadHandlerBuffer();
            Auth(req);
            req.SetRequestHeader("Content-Type", "application/json");
            req.SetRequestHeader("Prefer", "return=minimal");
            req.timeout = 10;
            yield return req.SendWebRequest();
            bool ok = req.result == UnityWebRequest.Result.Success;
            if (!ok) Debug.LogWarning("[Leaderboard] submit: " + req.error + " " + req.downloadHandler.text);
            done?.Invoke(ok);
        }

        static void Auth(UnityWebRequest req)
        {
            req.SetRequestHeader("apikey", cfg.key);
            req.SetRequestHeader("Authorization", "Bearer " + cfg.key);
        }

        static void Run(IEnumerator routine)
        {
            if (runner == null)
            {
                var go = new GameObject("Leaderboard");
                UnityEngine.Object.DontDestroyOnLoad(go);
                runner = go.AddComponent<Runner>();
            }
            runner.StartCoroutine(routine);
        }

        sealed class Runner : MonoBehaviour { }
    }
}
