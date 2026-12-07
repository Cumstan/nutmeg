using System.Collections.Generic;

namespace Krakatuk.Core
{
    /// <summary>All tunable numbers in one place. See PLAN.md → «Баланс».</summary>
    public static class Balance
    {
        const float NutTime = 6f;

        public static NutSpec Hazel() => new()
        {
            Id = "hazel", ZoneCenter = 0.60f, ZoneWidth = 0.30f, FillSpeed = 0.6f,
            Points = 100, TimeLimit = NutTime,
        };

        public static NutSpec Walnut() => new()
        {
            Id = "walnut", ZoneCenter = 0.635f, ZoneWidth = 0.17f, FillSpeed = 0.8f,
            Points = 150, TimeLimit = NutTime,
        };

        public static NutSpec Almond() => new()
        {
            Id = "almond", ZoneCenter = 0.675f, ZoneWidth = 0.15f, FillSpeed = 1.3f,
            Points = 200, TimeLimit = NutTime,
        };

        public static NutSpec Coconut() => new()
        {
            Id = "coconut", ZoneCenter = 0.60f, ZoneWidth = 0.20f, FillSpeed = 0.9f,
            HitsRequired = 2, Points = 300, TimeLimit = NutTime,
        };

        public static NutSpec Krakatuk() => new()
        {
            Id = "krakatuk", ZoneCenter = 0.60f, ZoneWidth = 0.12f, FillSpeed = 1.0f,
            HitsRequired = 3, SwingAmplitude = 0.2f, SwingSpeed = 1.5f,
            Points = 1000, TimeLimit = 0f, IsBoss = true,
        };

        public static IReadOnlyList<WaveSpec> Waves() => new[]
        {
            new WaveSpec { TitleKey = "wave1", Nuts = new[] { Hazel(), Hazel(), Hazel() } },
            new WaveSpec { TitleKey = "wave2", Nuts = new[] { Hazel(), Walnut(), Hazel(), Walnut(), Walnut() } },
            new WaveSpec { TitleKey = "wave3", Nuts = new[] { Walnut(), Almond(), Coconut(), Almond(), Walnut(), Coconut() } },
            new WaveSpec { TitleKey = "wave_boss", Nuts = new[] { Krakatuk() } },
        };
    }
}
