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
}
