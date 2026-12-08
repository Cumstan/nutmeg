using System;

namespace Krakatuk.Core
{
    public enum ShellPhase { Show, Lower, Shuffle, Pick, Reveal, Done }

    /// <summary>
    /// «Где орешек?» — the shell game. A golden nut is shown under one of four cups, the cups
    /// shuffle, the player taps the cup with the nut. Three rounds, each faster. A wrong pick
    /// costs a tooth (shared with the main game). Board-local coordinates.
    /// </summary>
    public sealed class ShellGame : IMiniGame
    {
        public const int Cups = 4, Rounds = 3, PointsPerRound = 150;
        public const float ShowTime = 1.1f, LowerTime = 0.35f, RevealTime = 1.1f, Lead = 0.3f;
        public const float CupHalfWidth = 1.25f, CupHeight = 2.4f;

        readonly Random rng;
        readonly int level;
        readonly float spacing;
        readonly int[] slotOf = new int[Cups];      // cup → slot
        int swapsLeft, swapA, swapB;
        float phaseTime, swapTime;

        public ShellGame(int level, Random rng, float halfWidth = 7f)
        {
            this.level = level;
            this.rng = rng;
            spacing = Math.Min(3.6f, halfWidth * 1.6f / (Cups - 1));   // cups span 80% of the board
            for (int i = 0; i < Cups; i++) slotOf[i] = i;
            Phase = ShellPhase.Show;
            phaseTime = -Lead;
            StartRound();
        }

        public ShellPhase Phase { get; private set; }
        public int Round { get; private set; }               // 0-based
        public int NutCup { get; private set; }
        public int Picked { get; private set; } = -1;
        public bool LastCorrect { get; private set; }
        public int GoodHits { get; private set; }
        public int Misses { get; private set; }
        public float Y => -0.6f;

        public string TitleKey => "shell_title";
        public string HintKey => "shell_hint";
        public bool IsDone => Phase == ShellPhase.Done;
        public bool Perfect => IsDone && Misses == 0;

        int SwapsForRound => 3 + level + 2 * Round;                              // 4..10
        float SwapTimeForRound => Math.Max(0.2f, 0.5f - 0.05f * level - 0.06f * Round);

        void StartRound()
        {
            NutCup = rng.Next(Cups);
            Picked = -1;
            swapsLeft = SwapsForRound;
            swapTime = SwapTimeForRound;
        }

        /// <summary>Cup centre x, including the arc during a swap.</summary>
        public float CupX(int cup)
        {
            float x = SlotX(slotOf[cup]);
            if (Phase != ShellPhase.Shuffle || (cup != swapA && cup != swapB)) return x;
            int other = cup == swapA ? swapB : swapA;
            float t = Ease(Math.Clamp(phaseTime / swapTime, 0f, 1f));
            return x + (SlotX(slotOf[other]) - x) * t;
        }

        /// <summary>Cup base y: the two swapping cups arc apart so they read as passing each other.</summary>
        public float CupY(int cup)
        {
            if (Phase != ShellPhase.Shuffle || (cup != swapA && cup != swapB)) return Y;
            float t = Math.Clamp(phaseTime / swapTime, 0f, 1f);
            float arc = (float)Math.Sin(t * Math.PI) * 0.45f;
            return Y + (cup == swapA ? arc : -arc * 0.6f);
        }

        /// <summary>0 = on the table, 1 = lifted to show what is under it.</summary>
        public float Lift(int cup)
        {
            switch (Phase)
            {
                case ShellPhase.Show:
                    return cup == NutCup ? Math.Clamp((phaseTime + Lead) / 0.25f, 0f, 1f) : 0f;
                case ShellPhase.Lower:
                    return cup == NutCup ? 1f - Math.Clamp(phaseTime / LowerTime, 0f, 1f) : 0f;
                case ShellPhase.Reveal:
                    return cup == NutCup || cup == Picked ? Math.Clamp(phaseTime / 0.2f, 0f, 1f) : 0f;
                default:
                    return 0f;
            }
        }

        public bool NutVisible => Phase is ShellPhase.Show or ShellPhase.Lower or ShellPhase.Reveal;

        static float SlotXFor(int slot, float spacing) => (slot - (Cups - 1) / 2f) * spacing;
        float SlotX(int slot) => SlotXFor(slot, spacing);

        static float Ease(float t) => t * t * (3f - 2f * t);

        public void Tick(float dt)
        {
            if (Phase == ShellPhase.Done) return;
            phaseTime += dt;
            switch (Phase)
            {
                case ShellPhase.Show:
                    if (phaseTime >= ShowTime) Next(ShellPhase.Lower);
                    break;
                case ShellPhase.Lower:
                    if (phaseTime >= LowerTime) { Next(ShellPhase.Shuffle); PickSwap(); }
                    break;
                case ShellPhase.Shuffle:
                    if (phaseTime < swapTime) break;
                    (slotOf[swapA], slotOf[swapB]) = (slotOf[swapB], slotOf[swapA]);
                    if (--swapsLeft > 0) { phaseTime = 0f; PickSwap(); }
                    else Next(ShellPhase.Pick);
                    break;
                case ShellPhase.Reveal:
                    if (phaseTime < RevealTime) break;
                    Round++;
                    if (Round >= Rounds) { Phase = ShellPhase.Done; break; }
                    StartRound();
                    Next(ShellPhase.Show);
                    break;
            }
        }

        void Next(ShellPhase phase)
        {
            Phase = phase;
            phaseTime = 0f;
        }

        void PickSwap()
        {
            swapA = rng.Next(Cups);
            swapB = (swapA + 1 + rng.Next(Cups - 1)) % Cups;
        }

        public bool TryHit(float x, float y, out MiniHit hit)
        {
            hit = default;
            if (Phase != ShellPhase.Pick) return false;
            for (int cup = 0; cup < Cups; cup++)
            {
                float cx = CupX(cup);
                if (Math.Abs(x - cx) > CupHalfWidth * 1.15f || y < Y - 0.3f || y > Y + CupHeight + 0.3f) continue;
                Picked = cup;
                LastCorrect = cup == NutCup;
                if (LastCorrect) GoodHits++; else Misses++;
                hit = LastCorrect
                    ? new MiniHit(MiniKind.Good, cx, Y + CupHeight / 2f, PointsPerRound, "krakatuk")
                    : new MiniHit(MiniKind.Hazard, cx, Y + CupHeight / 2f, 0, "cup");
                Next(ShellPhase.Reveal);
                return true;
            }
            return false;
        }
    }
}
