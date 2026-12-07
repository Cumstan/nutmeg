using System;

namespace Krakatuk.Core
{
    public enum PressResult { None, Under, Hit, Over }

    /// <summary>Hold to build pressure, release to judge it against the (possibly moving) zone.</summary>
    public sealed class PressureMeter
    {
        readonly NutSpec spec;
        float time;
        bool wasHeld;

        public PressureMeter(NutSpec spec) => this.spec = spec;

        public float Value { get; private set; }
        public bool IsHeld => wasHeld;

        float Center => spec.ZoneCenter + spec.SwingAmplitude * (float)Math.Sin(time * spec.SwingSpeed);
        public float ZoneMin => Clamp01(Center - spec.ZoneWidth / 2f);
        public float ZoneMax => Clamp01(Center + spec.ZoneWidth / 2f);

        public PressResult Tick(float dt, bool held)
        {
            time += dt;

            if (held)
            {
                wasHeld = true;
                Value = Math.Min(1f, Value + spec.FillSpeed * dt);
                if (Value >= 1f) return Finish(PressResult.Over);   // held too long: crushed
                return PressResult.None;
            }

            if (!wasHeld) return PressResult.None;

            if (Value < ZoneMin) return Finish(PressResult.Under);
            return Finish(Value <= ZoneMax ? PressResult.Hit : PressResult.Over);
        }

        PressResult Finish(PressResult result)
        {
            wasHeld = false;
            Value = 0f;
            return result;
        }

        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
