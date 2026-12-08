using System.Collections.Generic;

namespace Krakatuk.Core
{
    public enum SessionEvent
    {
        None,
        Cracked, PartialHit, Avoided,           // good
        Under, Crushed, TimedOut, BitCoal,      // misses: each costs a tooth
        Shielded,                               // a miss absorbed by a shield
        Won, Lost,
    }

    public enum Boost { Heal, Slow, Wide, Shield }

    public readonly struct LaneEvent
    {
        public readonly int Lane;
        public readonly SessionEvent Event;
        public readonly NutSpec Nut;            // the nut the event happened to

        public LaneEvent(int lane, SessionEvent ev, NutSpec nut) { Lane = lane; Event = ev; Nut = nut; }
    }

    /// <summary>One nutcracker: its queue of nuts in the current wave and its gauge.</summary>
    public sealed class Lane
    {
        internal IReadOnlyList<NutSpec> Queue = System.Array.Empty<NutSpec>();
        public int Index { get; internal set; }
        public int Hits { get; internal set; }
        public float TimeLeft { get; internal set; }
        public PressureMeter Meter { get; internal set; }

        public bool Done => Index >= Queue.Count;
        public NutSpec Current => Done ? null : Queue[Index];
        public int Remaining => Queue.Count - Index;
    }

    /// <summary>
    /// One level run with one or two nutcrackers (lanes). Teeth, score, streak and boosters are
    /// shared by all lanes and with the mini-games. Every miss costs a tooth; 0 teeth = lost.
    /// A wave ends when every lane has finished its queue.
    /// </summary>
    public sealed class GameSession
    {
        public const int StartTeeth = 3;
        public const int BonusPerTooth = 500;
        public const int BoostNuts = 3;          // Slow / Wide last this many nuts
        public const float SlowMul = 0.65f, WideMul = 1.6f;

        readonly IReadOnlyList<WaveSpec> waves;
        readonly Lane[] lanes;
        readonly List<LaneEvent> events = new();

        public GameSession(IReadOnlyList<WaveSpec> waves, int laneCount = 1)
        {
            this.waves = waves;
            lanes = new Lane[laneCount];
            for (int i = 0; i < laneCount; i++) lanes[i] = new Lane();
            Teeth = StartTeeth;
            LoadWave();
        }

        public int Teeth { get; private set; }
        public int Score { get; private set; }
        public int Streak { get; private set; }
        public int WaveIndex { get; private set; }
        public float Elapsed { get; private set; }
        public bool Won { get; private set; }
        public bool Lost { get; private set; }
        public bool IsOver => Won || Lost;

        public int SlowNuts { get; private set; }
        public int WideNuts { get; private set; }
        public int Shields { get; private set; }

        public IReadOnlyList<Lane> Lanes => lanes;
        public WaveSpec CurrentWave => waves[WaveIndex];
        public int WaveCount => waves.Count;
        public bool Endless => waves is EndlessWaves;
        public float Multiplier => Streak >= 6 ? 2f : Streak >= 3 ? 1.5f : 1f;

        // Lane-0 shortcuts (single-nutcracker levels, tests).
        public NutSpec CurrentNut => lanes[0].Current;
        public PressureMeter Meter => lanes[0].Meter;
        public int NutIndex => lanes[0].Index;
        public int HitsOnNut => lanes[0].Hits;
        public float NutTimeLeft => lanes[0].TimeLeft;

        /// <summary>Regular nuts left before the boss wave (used to schedule mini-games).</summary>
        public int NutsLeftBeforeBoss
        {
            get
            {
                int left = 0;
                for (int w = WaveIndex; w < waves.Count && !waves[w].IsBoss; w++)
                {
                    if (w == WaveIndex) foreach (var l in lanes) left += l.Remaining;
                    else left += waves[w].Nuts.Count + (waves[w].Nuts2?.Count ?? 0);
                }
                return left;
            }
        }

        /// <summary>Single-lane convenience: first event of this tick, or None.</summary>
        public SessionEvent Tick(float dt, bool held)
        {
            var evs = Tick(dt, held, false);
            return evs.Count > 0 ? evs[0].Event : SessionEvent.None;
        }

        /// <summary>Advance every lane. Returns this tick's events (list is reused).</summary>
        public IReadOnlyList<LaneEvent> Tick(float dt, bool held0, bool held1)
        {
            events.Clear();
            if (IsOver) return events;
            Elapsed += dt;

            for (int i = 0; i < lanes.Length && !IsOver; i++)
            {
                var lane = lanes[i];
                if (lane.Done) continue;
                var nut = lane.Current;
                var ev = TickLane(lane, dt, i == 0 ? held0 : held1);
                if (ev != SessionEvent.None) events.Add(new LaneEvent(i, ev, nut));
            }

            if (!IsOver && AllLanesDone()) NextWave();
            return events;
        }

        // ---- shared with the mini-games ----

        public void AddScore(int points) => Score += points;

        /// <summary>Damage from outside the main loop (a mini-game hazard).</summary>
        public SessionEvent Damage()
        {
            if (IsOver) return SessionEvent.None;
            return LoseTooth() ? SessionEvent.Lost : SessionEvent.BitCoal;
        }

        public void ApplyBoost(Boost boost)
        {
            switch (boost)
            {
                case Boost.Heal: Teeth = System.Math.Min(StartTeeth, Teeth + 1); break;
                case Boost.Slow: SlowNuts += BoostNuts; break;
                case Boost.Wide: WideNuts += BoostNuts; break;
                case Boost.Shield: Shields++; break;
            }
            if (boost is Boost.Slow or Boost.Wide)
                foreach (var l in lanes) RebuildMeter(l, force: false);
        }

        // ---- internals ----

        SessionEvent TickLane(Lane lane, float dt, bool held)
        {
            var nut = lane.Current;
            var press = lane.Meter.Tick(dt, held);
            if (nut.IsDecoy && press != PressResult.None)
                return Miss(lane, SessionEvent.BitCoal, advance: true);

            switch (press)
            {
                case PressResult.Hit: return OnHit(lane);
                case PressResult.Over: return Miss(lane, SessionEvent.Crushed, advance: !nut.IsBoss);
                case PressResult.Under: return Miss(lane, SessionEvent.Under, advance: false);
            }

            if (nut.TimeLimit <= 0f) return SessionEvent.None;
            lane.TimeLeft -= dt;
            if (lane.TimeLeft > 0f) return SessionEvent.None;

            if (nut.IsDecoy)
            {
                Streak++;
                AddPoints(nut.Points);
                return Finish(lane, SessionEvent.Avoided);
            }
            return Miss(lane, SessionEvent.TimedOut, advance: true);
        }

        SessionEvent OnHit(Lane lane)
        {
            lane.Hits++;
            if (lane.Hits < lane.Current.HitsRequired) return SessionEvent.PartialHit;
            Streak++;
            AddPoints(lane.Current.Points);
            return Finish(lane, SessionEvent.Cracked);
        }

        void AddPoints(int basePoints) => Score += (int)(basePoints * Multiplier);

        SessionEvent Miss(Lane lane, SessionEvent kind, bool advance)
        {
            Streak = 0;
            if (lane.Current.IsBoss) lane.Hits = 0;

            bool shielded = Shields > 0;
            if (shielded) Shields--;
            else if (LoseTooth()) return SessionEvent.Lost;

            var result = shielded ? SessionEvent.Shielded : kind;
            return advance ? Finish(lane, result) : result;
        }

        /// <summary>Clock for stages that do not tick the waves (the platformer).</summary>
        public void AddTime(float dt) { if (!IsOver) Elapsed += dt; }

        /// <summary>Win from outside the waves (the platformer level reaching its flag).</summary>
        public void ForceWin()
        {
            if (IsOver) return;
            Won = true;
            Score += Teeth * BonusPerTooth;
        }

        /// <returns>true when this was the last tooth.</returns>
        bool LoseTooth()
        {
            Teeth--;
            Streak = 0;
            if (Teeth > 0) return false;
            Lost = true;
            return true;
        }

        /// <summary>The lane's current nut is finished: move to its next nut.</summary>
        SessionEvent Finish(Lane lane, SessionEvent result)
        {
            if (SlowNuts > 0) SlowNuts--;
            if (WideNuts > 0) WideNuts--;
            lane.Index++;
            if (!lane.Done) StartNut(lane);
            else if (WaveIndex == waves.Count - 1 && AllLanesDone())
            {
                Won = true;
                Score += Teeth * BonusPerTooth;
                return SessionEvent.Won;
            }
            return result;
        }

        bool AllLanesDone()
        {
            foreach (var l in lanes) if (!l.Done) return false;
            return true;
        }

        void NextWave()
        {
            if (WaveIndex >= waves.Count - 1) return;   // Won is set in Finish
            WaveIndex++;
            LoadWave();
        }

        void LoadWave()
        {
            var wave = waves[WaveIndex];
            for (int i = 0; i < lanes.Length; i++)
            {
                var lane = lanes[i];
                lane.Queue = i == 0 ? wave.Nuts : wave.Nuts2 ?? System.Array.Empty<NutSpec>();
                lane.Index = 0;
                if (!lane.Done) StartNut(lane);
            }
        }

        void StartNut(Lane lane)
        {
            lane.Hits = 0;
            lane.TimeLeft = lane.Current.TimeLimit;
            RebuildMeter(lane, force: true);
        }

        void RebuildMeter(Lane lane, bool force)
        {
            if (lane.Done) return;
            if (!force && lane.Meter != null && lane.Meter.IsHeld) return;   // never swap the gauge mid-press
            float width = WideNuts > 0 ? WideMul : 1f;
            float speed = SlowNuts > 0 ? SlowMul : 1f;
            lane.Meter = new PressureMeter(lane.Current.Scaled(width, speed));
        }
    }
}
