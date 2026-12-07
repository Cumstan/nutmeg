using System;
using System.Collections.Generic;

namespace Krakatuk.Core
{
    public enum RainKind { Nut, Coal, Heal, Slow, Wide, Shield }

    public sealed class RainItem
    {
        public RainKind Kind;
        public int Variant;              // which nut sprite
        public float X, Y, Vx, Vy, Spin, Angle;
        public float Radius;
        public bool Alive = true;
    }

    /// <summary>
    /// Fruit-Ninja-style mini-game: items are thrown up from below the screen, the player taps
    /// them. Nuts score, coal costs a tooth (shared with the main game), boosters are collected.
    /// World units: screen is about ±8.9 × ±5.
    /// </summary>
    public sealed class NutRain : IMiniGame
    {
        public const float Gravity = -9f;
        public const float SpawnY = -6f, KillY = -6.5f;
        public const int PointsPerNut = 50, PerfectBonus = 200;
        const float Lead = 1.2f;         // seconds before the first throw (banner time)

        readonly List<(float time, RainItem item)> schedule = new();
        readonly List<RainItem> items = new();
        float time;
        int scheduled;

        public NutRain(int level, Random rng, float halfWidth = 7f)
        {
            int nuts = 6 + 2 * level;
            int coal = level;                                // L1: 1, L2: 2, L3: 3
            const int boosts = 2;
            int total = nuts + coal + boosts;
            float span = 4.5f + 0.5f * level;                // throws spread over this many seconds

            var kinds = new List<RainKind>();
            for (int i = 0; i < nuts; i++) kinds.Add(RainKind.Nut);
            for (int i = 0; i < coal; i++) kinds.Add(RainKind.Coal);
            for (int i = 0; i < boosts; i++) kinds.Add((RainKind)rng.Next((int)RainKind.Heal, (int)RainKind.Shield + 1));
            Shuffle(kinds, rng);

            for (int i = 0; i < total; i++)
            {
                float x = Lerp(-halfWidth, halfWidth, (float)rng.NextDouble());
                var item = new RainItem
                {
                    Kind = kinds[i],
                    Variant = rng.Next(4),
                    X = x,
                    Y = SpawnY,
                    Vx = -x * 0.25f + Lerp(-1f, 1f, (float)rng.NextDouble()),   // lean toward the centre
                    Vy = Lerp(10.5f, 12.5f, (float)rng.NextDouble()),           // apex ≈ y 0.1 … 2.7
                    Spin = Lerp(-200f, 200f, (float)rng.NextDouble()),
                    Radius = kinds[i] == RainKind.Nut || kinds[i] == RainKind.Coal ? 0.75f : 0.65f,
                };
                schedule.Add((Lead + span * i / total, item));
            }
            NutsTotal = nuts;
        }

        public IReadOnlyList<RainItem> Items => items;
        public int NutsTotal { get; }
        public int NutsCracked { get; private set; }
        public int NutsMissed { get; private set; }
        public bool Started => time >= Lead;
        public bool IsDone => scheduled == schedule.Count && items.Count == 0;
        public bool Perfect => IsDone && NutsCracked == NutsTotal;

        // ---- IMiniGame ----
        public string TitleKey => "rain_title";
        public string HintKey => "rain_hint";
        public int GoodHits => NutsCracked;

        static readonly string[] NutLooks = { "hazel", "walnut", "almond", "coconut" };

        public bool TryHit(float x, float y, out MiniHit hit)
        {
            var it = Hit(x, y);
            hit = it == null ? default : it.Kind switch
            {
                RainKind.Nut => new MiniHit(MiniKind.Good, it.X, it.Y, PointsPerNut, NutLooks[it.Variant % NutLooks.Length]),
                RainKind.Coal => new MiniHit(MiniKind.Hazard, it.X, it.Y, 0, "coal"),
                _ => new MiniHit(MiniKind.Boost, it.X, it.Y, 0, "gift", ToBoost(it.Kind)),
            };
            return it != null;
        }

        public void Tick(float dt)
        {
            time += dt;
            while (scheduled < schedule.Count && schedule[scheduled].time <= time)
                items.Add(schedule[scheduled++].item);

            for (int i = items.Count - 1; i >= 0; i--)
            {
                var it = items[i];
                it.Vy += Gravity * dt;
                it.X += it.Vx * dt;
                it.Y += it.Vy * dt;
                it.Angle += it.Spin * dt;
                if (it.Y < KillY && it.Vy < 0f)
                {
                    if (it.Kind == RainKind.Nut) NutsMissed++;
                    it.Alive = false;
                    items.RemoveAt(i);
                }
            }
        }

        /// <summary>Tap at a world point: removes and returns the closest item under it, or null.</summary>
        public RainItem Hit(float x, float y)
        {
            RainItem best = null;
            float bestD = float.MaxValue;
            foreach (var it in items)
            {
                float dx = it.X - x, dy = it.Y - y, d = dx * dx + dy * dy;
                if (d <= it.Radius * it.Radius && d < bestD) { best = it; bestD = d; }
            }
            if (best == null) return null;
            best.Alive = false;
            items.Remove(best);
            if (best.Kind == RainKind.Nut) NutsCracked++;
            return best;
        }

        public static Boost ToBoost(RainKind kind) => kind switch
        {
            RainKind.Heal => Boost.Heal,
            RainKind.Slow => Boost.Slow,
            RainKind.Wide => Boost.Wide,
            RainKind.Shield => Boost.Shield,
            _ => throw new ArgumentException($"{kind} is not a booster"),
        };

        static float Lerp(float a, float b, float t) => a + (b - a) * t;

        static void Shuffle<T>(IList<T> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
