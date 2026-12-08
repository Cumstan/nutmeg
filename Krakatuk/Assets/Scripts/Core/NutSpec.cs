using System.Collections.Generic;

namespace Krakatuk.Core
{
    /// <summary>Balance data for one nut. Pressure is normalised to 0..1.</summary>
    public sealed class NutSpec
    {
        public string Id;
        public float ZoneCenter;
        public float ZoneWidth;
        public float FillSpeed;          // pressure per second while held
        public int HitsRequired = 1;
        public float SwingAmplitude;     // zone moves ±amplitude around center
        public float SwingSpeed;         // radians per second
        public int Points;
        public float TimeLimit;          // seconds; 0 = unlimited
        public bool IsBoss;              // misses reset hit streak, crush does not finish the nut
        public bool IsDecoy;             // coal: any bite is a miss, letting it roll away scores

        /// <summary>Copy with booster modifiers applied (wider zone, slower gauge).</summary>
        public NutSpec Scaled(float widthMul, float speedMul)
        {
            var copy = (NutSpec)MemberwiseClone();
            copy.ZoneWidth *= widthMul;
            copy.FillSpeed *= speedMul;
            return copy;
        }
    }

    /// <summary>One wave: a queue of nuts per nutcracker (lane). Levels with one nutcracker use lane 0 only.</summary>
    public sealed class WaveSpec
    {
        public IReadOnlyList<NutSpec> Nuts;      // lane 0
        public IReadOnlyList<NutSpec> Nuts2;     // lane 1 (two-nutcracker levels), else null

        public bool IsBoss => Nuts.Count > 0 && Nuts[0].IsBoss;
    }

    public sealed class LevelSpec
    {
        public int Number;               // 1-based
        public string NameKey;
        public int Lanes = 1;            // nutcrackers on screen
        public int MiniGames;            // mini-games per run
        public int WinCoins;             // coins for clearing the level
        public bool Endless;             // endless mode: generated waves until the teeth run out (Number = 0)
        public bool Platformer;          // «Орех в бегах»: a NutRun stage instead of nutcracker waves
        public IReadOnlyList<WaveSpec> Waves;
    }
}
