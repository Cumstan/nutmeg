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
    }

    public sealed class WaveSpec
    {
        public string TitleKey;
        public IReadOnlyList<NutSpec> Nuts;
    }
}
