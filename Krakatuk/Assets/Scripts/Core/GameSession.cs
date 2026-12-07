using System.Collections.Generic;

namespace Krakatuk.Core
{
    public enum SessionEvent { None, Under, PartialHit, Cracked, Crushed, TimedOut, Won, Lost }

    /// <summary>One run: waves of nuts, teeth as lives, score with a streak multiplier.</summary>
    public sealed class GameSession
    {
        public const int StartTeeth = 3;
        public const int BonusPerTooth = 500;

        readonly IReadOnlyList<WaveSpec> waves;

        public GameSession(IReadOnlyList<WaveSpec> waves)
        {
            this.waves = waves;
            Teeth = StartTeeth;
            StartNut();
        }

        public int Teeth { get; private set; }
        public int Score { get; private set; }
        public int Streak { get; private set; }
        public int WaveIndex { get; private set; }
        public int NutIndex { get; private set; }
        public int HitsOnNut { get; private set; }
        public float NutTimeLeft { get; private set; }
        public float Elapsed { get; private set; }
        public bool Won { get; private set; }
        public bool Lost { get; private set; }
        public bool IsOver => Won || Lost;

        public PressureMeter Meter { get; private set; }
        public WaveSpec CurrentWave => waves[WaveIndex];
        public NutSpec CurrentNut => CurrentWave.Nuts[NutIndex];
        public int WaveCount => waves.Count;
        public float Multiplier => Streak >= 6 ? 2f : Streak >= 3 ? 1.5f : 1f;

        public SessionEvent Tick(float dt, bool held)
        {
            if (IsOver) return SessionEvent.None;
            Elapsed += dt;

            switch (Meter.Tick(dt, held))
            {
                case PressResult.Hit: return OnHit();
                case PressResult.Over: return OnCrush();
                case PressResult.Under:
                    if (CurrentNut.IsBoss) HitsOnNut = 0;
                    return SessionEvent.Under;
            }

            if (CurrentNut.TimeLimit <= 0f) return SessionEvent.None;
            NutTimeLeft -= dt;
            if (NutTimeLeft > 0f) return SessionEvent.None;
            Streak = 0;
            return Advance(SessionEvent.TimedOut);
        }

        SessionEvent OnHit()
        {
            HitsOnNut++;
            if (HitsOnNut < CurrentNut.HitsRequired) return SessionEvent.PartialHit;
            Streak++;
            Score += (int)(CurrentNut.Points * Multiplier);
            return Advance(SessionEvent.Cracked);
        }

        SessionEvent OnCrush()
        {
            Teeth--;
            Streak = 0;
            if (Teeth <= 0)
            {
                Lost = true;
                return SessionEvent.Lost;
            }
            if (CurrentNut.IsBoss)
            {
                HitsOnNut = 0;
                return SessionEvent.Crushed;
            }
            return Advance(SessionEvent.Crushed);
        }

        SessionEvent Advance(SessionEvent result)
        {
            NutIndex++;
            if (NutIndex >= CurrentWave.Nuts.Count)
            {
                NutIndex = 0;
                WaveIndex++;
                if (WaveIndex >= waves.Count)
                {
                    WaveIndex = waves.Count - 1;
                    NutIndex = CurrentWave.Nuts.Count - 1;
                    Won = true;
                    Score += Teeth * BonusPerTooth;
                    return SessionEvent.Won;
                }
            }
            StartNut();
            return result;
        }

        void StartNut()
        {
            HitsOnNut = 0;
            NutTimeLeft = CurrentNut.TimeLimit;
            Meter = new PressureMeter(CurrentNut);
        }
    }
}
