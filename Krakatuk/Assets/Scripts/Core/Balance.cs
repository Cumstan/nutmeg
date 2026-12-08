using System.Collections.Generic;

namespace Krakatuk.Core
{
    /// <summary>All tunable numbers in one place. See PLAN.md → «Баланс».</summary>
    public static class Balance
    {
        // ---- nuts (time limit is set per level) ----

        // Tutorial only: generous zone, calm gauge.
        static NutSpec Starter() => new()
        { Id = "hazel", ZoneCenter = 0.60f, ZoneWidth = 0.28f, FillSpeed = 0.65f, Points = 100, TimeLimit = 6f };

        static NutSpec Hazel(float t) => new()
        { Id = "hazel", ZoneCenter = 0.62f, ZoneWidth = 0.20f, FillSpeed = 0.8f, Points = 100, TimeLimit = t };

        static NutSpec Walnut(float t) => new()
        { Id = "walnut", ZoneCenter = 0.66f, ZoneWidth = 0.13f, FillSpeed = 0.95f, Points = 150, TimeLimit = t };

        static NutSpec Almond(float t) => new()
        { Id = "almond", ZoneCenter = 0.70f, ZoneWidth = 0.12f, FillSpeed = 1.5f, Points = 200, TimeLimit = t };

        static NutSpec Coconut(float t) => new()
        { Id = "coconut", ZoneCenter = 0.62f, ZoneWidth = 0.14f, FillSpeed = 1.05f, HitsRequired = 2, Points = 300, TimeLimit = t + 1f };

        // Zone drifts up and down: timing against a moving target.
        static NutSpec Pistachio(float t) => new()
        { Id = "pistachio", ZoneCenter = 0.58f, ZoneWidth = 0.12f, FillSpeed = 0.9f,
          SwingAmplitude = 0.18f, SwingSpeed = 2.7f, Points = 250, TimeLimit = t };

        // Tiny zone, slow gauge: patience and precision.
        static NutSpec Cedar(float t) => new()
        { Id = "cedar", ZoneCenter = 0.82f, ZoneWidth = 0.06f, FillSpeed = 0.55f, Points = 300, TimeLimit = t + 0.8f };

        // Karaganda coal: do not bite, let it roll away.
        static NutSpec Coal() => new()
        { Id = "coal", ZoneCenter = 0.5f, ZoneWidth = 0f, FillSpeed = 1f, Points = 150, TimeLimit = 1.8f, IsDecoy = true };

        // ---- bosses ----

        static NutSpec GiantCoconut() => new()
        { Id = "giant_coconut", ZoneCenter = 0.62f, ZoneWidth = 0.14f, FillSpeed = 1.05f,
          HitsRequired = 3, Points = 800, IsBoss = true };

        static NutSpec MouseKingNut(int hits) => new()
        { Id = "mouseking", ZoneCenter = 0.60f, ZoneWidth = 0.12f, FillSpeed = 1.15f,
          HitsRequired = hits, SwingAmplitude = 0.17f, SwingSpeed = 2.4f, Points = 1200, IsBoss = true };

        static NutSpec Krakatuk() => new()
        { Id = "krakatuk", ZoneCenter = 0.60f, ZoneWidth = 0.10f, FillSpeed = 1.2f,
          HitsRequired = 3, SwingAmplitude = 0.22f, SwingSpeed = 2.0f, Points = 2000, IsBoss = true };

        static WaveSpec W(params NutSpec[] nuts) => new() { Nuts = nuts };

        // Two nutcrackers: left queue, right queue.
        static WaveSpec W2(NutSpec[] left, NutSpec[] right) => new() { Nuts = left, Nuts2 = right };

        // ---- endless mode ----

        public const int EndlessNumber = 0, EndlessBossEvery = 5;

        public static LevelSpec Endless() => new()
        {
            Number = EndlessNumber, NameKey = "endless", Endless = true, MiniGames = 1, WinCoins = 0,
            Waves = new EndlessWaves(),
        };

        /// <summary>
        /// Endless wave <paramref name="i"/>: every 5th is a boss, the rest grow longer, faster and
        /// meaner (coal, swinging and tiny zones join in). Deterministic per index.
        /// </summary>
        public static WaveSpec EndlessWave(int i)
        {
            int round = i / EndlessBossEvery;
            if (i % EndlessBossEvery == EndlessBossEvery - 1)
                return (round % 3) switch
                {
                    0 => W(GiantCoconut()),
                    1 => W(MouseKingNut(4 + round / 3)),
                    _ => W(Krakatuk()),
                };
            var rng = new System.Random(7919 * (i + 1));
            float t = System.Math.Max(2.6f, 5f - 0.14f * i);
            var pool = new List<System.Func<NutSpec>> { () => Hazel(t), () => Walnut(t) };
            if (i >= 1) pool.Add(() => Almond(t));
            if (i >= 2) pool.Add(() => Coconut(t));
            if (i >= 3) pool.Add(() => Pistachio(t));
            if (i >= 6) pool.Add(() => Cedar(t));
            if (i >= 8) pool.RemoveAt(0);   // no more easy hazelnuts
            int count = 4 + System.Math.Min(i / 2, 6);
            var nuts = new NutSpec[count];
            int lastCoal = -2;
            for (int n = 0; n < count; n++)
            {
                bool coal = i >= 2 && n > 0 && n - lastCoal > 1 && rng.NextDouble() < 0.18 + 0.01 * System.Math.Min(i, 12);
                if (coal) lastCoal = n;
                nuts[n] = coal ? Coal() : pool[rng.Next(pool.Count)]();
            }
            return W(nuts);
        }

        public static IReadOnlyList<LevelSpec> Levels()
        {
            const float t1 = 5f, t2 = 4.2f, t3 = 4.6f;   // L3 is slower per nut: two jaws at once
            return new[]
            {
                new LevelSpec
                {
                    Number = 1, NameKey = "level1", MiniGames = 2, WinCoins = 10,
                    Waves = new[]
                    {
                        W(Starter(), Starter(), Starter()),                                      // tutorial
                        W(Hazel(t1), Walnut(t1), Hazel(t1), Walnut(t1), Almond(t1)),
                        W(Walnut(t1), Almond(t1), Coconut(t1), Walnut(t1), Almond(t1), Coconut(t1)),
                        W(GiantCoconut()),
                    },
                },
                new LevelSpec
                {
                    Number = 2, NameKey = "level2", MiniGames = 3, WinCoins = 15,
                    Waves = new[]
                    {
                        W(Walnut(t2), Almond(t2), Coal(), Pistachio(t2), Almond(t2), Walnut(t2)),
                        W(Pistachio(t2), Coconut(t2), Coal(), Pistachio(t2), Almond(t2), Coal(), Walnut(t2)),
                        W(Almond(t2), Pistachio(t2), Coal(), Coconut(t2), Pistachio(t2), Coal(), Almond(t2), Pistachio(t2)),
                        W(MouseKingNut(4)),
                    },
                },
                new LevelSpec
                {
                    // The nut runs through the room to the tree: a platformer between the mouse raid and the finale.
                    Number = 3, NameKey = "level_run", Platformer = true, WinCoins = 20,
                    Waves = new[] { W(Walnut(t1)) },   // placeholder: the session only keeps teeth and score
                },
                new LevelSpec
                {
                    Number = 4, NameKey = "level3", Lanes = 2, MiniGames = 3, WinCoins = 25,
                    Waves = new[]
                    {
                        W2(new[] { Walnut(t3), Almond(t3), Walnut(t3) },
                           new[] { Hazel(t3), Coal(), Pistachio(t3) }),
                        W2(new[] { Pistachio(t3), Coal(), Cedar(t3), Almond(t3) },
                           new[] { Almond(t3), Coconut(t3), Coal(), Walnut(t3) }),
                        W2(new[] { Cedar(t3), Coconut(t3), Coal(), Pistachio(t3), Almond(t3) },
                           new[] { Coal(), Pistachio(t3), Cedar(t3), Almond(t3), Coal() }),
                        W2(new[] { Krakatuk() }, new[] { MouseKingNut(3) }),
                    },
                },
            };
        }
    }

    /// <summary>An endless, lazily generated wave list (Count is effectively infinite).</summary>
    public sealed class EndlessWaves : IReadOnlyList<WaveSpec>
    {
        readonly Dictionary<int, WaveSpec> cache = new();

        public int Count => int.MaxValue;

        public WaveSpec this[int index]
        {
            get
            {
                if (!cache.TryGetValue(index, out var w)) cache[index] = w = Balance.EndlessWave(index);
                return w;
            }
        }

        public IEnumerator<WaveSpec> GetEnumerator() { for (int i = 0; ; i++) yield return this[i]; }
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
