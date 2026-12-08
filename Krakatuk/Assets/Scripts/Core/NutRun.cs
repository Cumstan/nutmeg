using System;
using System.Collections.Generic;

namespace Krakatuk.Core
{
    public enum RunEvent { None, Stomp, Hurt, Fell, Kernel, Finished, BossWarn, BossSlam, BossHit, BossDown }

    /// <summary>The giant nutcracker at the end of the run: rest, raise the jaw (warn), slam, hold, lift.</summary>
    public enum BossPhase { Waiting, Idle, Warn, Slam, Hold, Rise, Defeated }

    /// <summary>Axis-aligned box: X/Y = bottom-left corner.</summary>
    public readonly struct Box
    {
        public readonly float X, Y, W, H;
        public Box(float x, float y, float w, float h) { X = x; Y = y; W = w; H = h; }
        public float Right => X + W;
        public float Top => Y + H;
        public bool Overlaps(Box o) => X < o.Right && Right > o.X && Y < o.Top && Top > o.Y;
    }

    /// <summary>A walking wooden nutcracker. Patrols between Min and Max; a stomp from above breaks it.</summary>
    public sealed class Walker
    {
        public const float Width = 1.1f, Height = 1.5f, Speed = 1.6f;
        public float X, Y, Min, Max, Dir = -1f;
        public bool Alive = true;
        public float DeadTime;
        public Box Body => new(X - Width / 2f, Y, Width, Height);
    }

    public sealed class Kernel
    {
        public float X, Y;
        public bool Taken;
    }

    /// <summary>
    /// «Орех в бегах» — a short platformer before the boss: the nut rolls right through the room,
    /// jumps over gaps and stomps walking nutcrackers (one enemy type). Side contact or a fall costs a
    /// tooth (shared with the main game). Pure logic, world units, y up, ground top at y = 0.
    /// </summary>
    public sealed class NutRun
    {
        public const float HeroSize = 0.9f;
        public const float RunSpeed = 6.5f, Accel = 40f, JumpSpeed = 13f, Gravity = 34f, FallGravityScale = 1.6f;
        public const float CoyoteTime = 0.1f, JumpBuffer = 0.12f, HurtTime = 1.2f, StompBounce = 10f, RespawnStun = 0.6f;
        public const int StompPoints = 100, KernelPoints = 25, BossPoints = 500;

        // Boss arena «Ледяная капель»: a row of icicles hangs from the ceiling over a long floor.
        // Each wave some of them shake (a shadow marks the floor under each), then drop. Standing under a falling
        // icicle costs a tooth; the gaps are safe. Waves drop more icicles with less warning. Four waves → the gate opens.
        public const float ArenaW = 16f;
        public const int Icicles = 8, BossWaves = 4;
        static readonly int[] WaveDrops = { 3, 4, 5, 6 };
        static readonly float[] WaveWarn = { 1.4f, 1.25f, 1.1f, 1.0f };
        public const float IdleTime = 0.9f, SlamTime = 0.35f, HoldTime = 0.6f, RiseTime = 0.7f;
        const float SafeHalf = 0.8f;
        readonly bool[] falling = new bool[Icicles];
        readonly Random bossRng;
        Box bossGate;

        readonly List<Box> solids = new();
        readonly List<Walker> walkers = new();
        readonly List<Kernel> kernels = new();
        float coyote, buffer, hurt, stun;
        float checkpointX;

        public NutRun(int level, Random rng)
        {
            Build(level, rng);
            bossRng = new Random(rng.Next());
            X = 1.5f;
            Y = 0f;
            checkpointX = X;
        }

        public float X { get; private set; }            // hero centre x
        public float Y { get; private set; }            // hero bottom y
        public float VX { get; private set; }
        public float VY { get; private set; }
        public bool OnGround { get; private set; }
        public bool Invulnerable => hurt > 0f;
        public float GoalX { get; private set; }
        public float Length => GoalX + 4f;
        public bool IsDone { get; private set; }
        public int Stomps { get; private set; }
        public int Hits { get; private set; }
        public int KernelsTaken { get; private set; }
        public float Rolled { get; private set; }       // distance rolled, for the spin angle
        public IReadOnlyList<Box> Solids => solids;
        public IReadOnlyList<Walker> Walkers => walkers;
        public IReadOnlyList<Kernel> Kernels => kernels;
        public Box Hero => new(X - HeroSize / 2f, Y, HeroSize, HeroSize);

        public float ArenaX { get; private set; }
        public BossPhase Boss { get; private set; } = BossPhase.Waiting;
        public float BossTime { get; private set; }     // seconds in the current phase
        /// <summary>Waves survived so far.</summary>
        public int BossWave { get; private set; }
        public bool InArena => X > ArenaX;
        /// <summary>Warning time of the current wave (shake before the drop).</summary>
        public float WarnTime => WaveWarn[Math.Min(BossWave, BossWaves - 1)];
        /// <summary>Icicle i is part of the current wave (shaking, falling, or just smashed).</summary>
        public bool IcicleFalling(int i) => falling[i];
        public float IcicleX(int i) => ArenaX + (i + 0.5f) * ArenaW / Icicles;
        public Box BossGate => bossGate;

        /// <summary>
        /// Hand-shaped sections in a teaching order, then shuffled: flat run, coin arc over a gap,
        /// a walker, a shelf, stairs, a double patrol. Level number adds sections and widens gaps.
        /// </summary>
        void Build(int level, Random rng)
        {
            float x = -6f;
            solids.Add(new Box(x, -4f, 16f, 4f));              // safe start
            x += 16f;
            var order = new List<int> { 0, 1, 2, 3, 4, 5 };
            int count = 8 + level;
            for (int i = 0; i < count; i++)
            {
                int kind = i < order.Count ? order[i] : 1 + rng.Next(order.Count - 1);
                float gap = 1.7f + (float)rng.NextDouble() * (0.5f + 0.25f * level) + (i < 3 ? 0f : 0.3f);
                x += gap;
                x = Section(kind, x, gap, rng);
            }
            // Boss arena, then the runway to the tree behind the gate.
            // A calm stretch of floor leads in (no pit, no walkers): a breather before the giant.
            solids.Add(new Box(x, -4f, 5f, 4f));
            ArenaX = x + 5f;
            solids.Add(new Box(ArenaX, -4f, ArenaW + 14f, 4f));
            bossGate = new Box(ArenaX + ArenaW, 0f, 0.8f, 12f);
            solids.Add(bossGate);
            GoalX = ArenaX + ArenaW + 7f;
        }

        /// <returns>x at the end of the section.</returns>
        float Section(int kind, float x, float gap, Random rng)
        {
            switch (kind)
            {
                case 0:   // flat run with a coin line: get the feel of jumping
                {
                    float len = 8f;
                    solids.Add(new Box(x, -4f, len, 4f));
                    for (int k = 0; k < 4; k++) kernels.Add(new Kernel { X = x + 2f + k * 1.2f, Y = 0.7f });
                    return x + len;
                }
                case 1:   // coin arc over the gap before this ground
                {
                    float len = 6f + (float)rng.NextDouble() * 2f;
                    solids.Add(new Box(x, -4f, len, 4f));
                    for (int k = 0; k < 5; k++)
                    {
                        float t = k / 4f;
                        kernels.Add(new Kernel { X = x - gap - 0.6f + t * (gap + 1.2f), Y = 1.2f + 1.3f * (1f - (2f * t - 1f) * (2f * t - 1f)) });
                    }
                    walkers.Add(new Walker { X = x + len * 0.65f, Y = 0f, Min = x + 1.5f, Max = x + len - 0.6f });
                    return x + len;
                }
                case 2:   // one walker on a long floor
                {
                    float len = 9f + (float)rng.NextDouble() * 2f;
                    solids.Add(new Box(x, -4f, len, 4f));
                    walkers.Add(new Walker { X = x + len * 0.6f, Y = 0f, Min = x + 0.8f, Max = x + len - 0.8f });
                    kernels.Add(new Kernel { X = x + len * 0.6f, Y = 2.6f });   // reward for the stomp bounce
                    return x + len;
                }
                case 3:   // shelf above the floor, coins on top, a walker underneath
                {
                    float len = 10f;
                    solids.Add(new Box(x, -4f, len, 4f));
                    float sx = x + 2.5f, sy = 1.9f + (float)rng.NextDouble() * 0.4f, sw = 4f;
                    solids.Add(new Box(sx, sy - 0.4f, sw, 0.4f));
                    for (int k = 0; k < 3; k++) kernels.Add(new Kernel { X = sx + 0.8f + k * 1.2f, Y = sy + 0.6f });
                    walkers.Add(new Walker { X = x + len * 0.5f, Y = 0f, Min = x + 0.8f, Max = x + len - 0.8f });
                    return x + len;
                }
                case 4:   // stairs up, a gap, and down to the floor
                {
                    solids.Add(new Box(x, -4f, 2.4f, 4.9f));
                    solids.Add(new Box(x + 2.4f, -4f, 2.4f, 5.8f));
                    kernels.Add(new Kernel { X = x + 3.6f, Y = 2.5f });
                    float x2 = x + 4.8f + 2.2f;
                    for (int k = 0; k < 3; k++) kernels.Add(new Kernel { X = x + 5.3f + k * 0.8f, Y = 3.2f - k * 0.2f });
                    solids.Add(new Box(x2, -4f, 7f, 4f));
                    walkers.Add(new Walker { X = x2 + 5f, Y = 0f, Min = x2 + 2f, Max = x2 + 6.4f });
                    return x2 + 7f;
                }
                default:  // double patrol: two walkers on one floor, different paces
                {
                    float len = 12f;
                    solids.Add(new Box(x, -4f, len, 4f));
                    walkers.Add(new Walker { X = x + 3.5f, Y = 0f, Min = x + 1f, Max = x + 5.5f });
                    walkers.Add(new Walker { X = x + 9f, Y = 0f, Min = x + 6.5f, Max = x + len - 0.8f, Dir = 1f });
                    kernels.Add(new Kernel { X = x + 6f, Y = 1.4f });
                    return x + len;
                }
            }
        }

        /// <param name="move">−1 left, 0 none, +1 right.</param>
        /// <param name="jumpPressed">Jump pressed this frame.</param>
        /// <param name="jumpHeld">Jump still held (short tap = short hop).</param>
        public RunEvent Tick(float dt, float move, bool jumpPressed, bool jumpHeld)
        {
            // Fixed substeps: a long frame (tab hiccup, slow phone) must not tunnel the nut through a floor.
            const float MaxStep = 1f / 120f;
            var result = RunEvent.None;
            int steps = Math.Max(1, (int)Math.Ceiling(Math.Min(dt, 0.25f) / MaxStep));
            float step = Math.Min(dt, 0.25f) / steps;
            for (int i = 0; i < steps && !IsDone; i++)
            {
                var ev = Step(step, move, jumpPressed && i == 0, jumpHeld);
                if (Priority(ev) > Priority(result)) result = ev;
            }
            return result;
        }

        /// <summary>Playtest helper: put the nut at x on the floor.</summary>
        public void Warp(float x)
        {
            X = x;
            Y = 0.5f;
            VX = VY = 0f;
            checkpointX = x;
        }

        static int Priority(RunEvent ev) => ev switch
        {
            RunEvent.Finished => 9, RunEvent.BossDown => 8, RunEvent.BossHit => 7, RunEvent.Fell => 6, RunEvent.Hurt => 5,
            RunEvent.BossSlam => 4, RunEvent.BossWarn => 3, RunEvent.Stomp => 2, RunEvent.Kernel => 1, _ => 0,
        };

        /// <summary>Pick this wave's icicles: a random set, always leaving gaps to stand in.</summary>
        void PickWave()
        {
            Array.Clear(falling, 0, Icicles);
            int n = WaveDrops[Math.Min(BossWave, BossWaves - 1)];
            for (int placed = 0; placed < n;)
            {
                int i = bossRng.Next(Icicles);
                if (falling[i]) continue;
                falling[i] = true;
                placed++;
            }
        }

        /// <summary>The icicle storm's cycle. Returns its event for this step, if any.</summary>
        RunEvent TickBoss(float dt)
        {
            if (Boss == BossPhase.Defeated) return RunEvent.None;
            if (Boss == BossPhase.Waiting)
            {
                if (X < ArenaX + 2f) return RunEvent.None;
                Boss = BossPhase.Idle;
                BossTime = 0f;
            }
            BossTime += dt;
            switch (Boss)
            {
                case BossPhase.Idle when BossTime >= IdleTime:
                    PickWave();
                    Next(BossPhase.Warn);
                    return RunEvent.BossWarn;
                case BossPhase.Warn when BossTime >= WarnTime:
                    Next(BossPhase.Slam);
                    break;
                case BossPhase.Slam when BossTime >= SlamTime:
                    Next(BossPhase.Hold);
                    return Drop();
                case BossPhase.Hold when BossTime >= HoldTime:
                    if (BossWave >= BossWaves)
                    {
                        Next(BossPhase.Defeated);
                        solids.Remove(bossGate);
                        return RunEvent.BossDown;
                    }
                    Next(BossPhase.Rise);
                    break;
                case BossPhase.Rise when BossTime >= RiseTime:
                    Array.Clear(falling, 0, Icicles);   // new icicles have grown back
                    Next(BossPhase.Idle);
                    break;
            }
            return RunEvent.None;
        }

        void Next(BossPhase phase) { Boss = phase; BossTime = 0f; }

        /// <summary>The icicles hit the floor: a tooth lost if the nut stood under one, otherwise a wave survived.</summary>
        RunEvent Drop()
        {
            BossWave++;
            if (X < ArenaX || X > ArenaX + ArenaW) return RunEvent.BossSlam;
            int under = -1;
            for (int i = 0; i < Icicles; i++)
                if (falling[i] && Math.Abs(X - IcicleX(i)) <= SafeHalf) under = i;
            if (under < 0) return RunEvent.BossHit;
            if (Invulnerable) return RunEvent.BossSlam;
            Hits++;
            hurt = HurtTime;
            VY = 7f;
            VX = X > IcicleX(under) ? 6f : -6f;
            return RunEvent.Hurt;
        }

        RunEvent Step(float dt, float move, bool jumpPressed, bool jumpHeld)
        {
            if (IsDone) return RunEvent.None;
            var ev = RunEvent.None;
            hurt = Math.Max(0f, hurt - dt);
            // Just respawned: stand still a moment so a held key does not run straight back into the pit.
            if (stun > 0f) { stun -= dt; move = 0f; jumpPressed = false; }

            // Horizontal: accelerate toward the target speed.
            float target = Math.Clamp(move, -1f, 1f) * RunSpeed;
            float dv = target - VX;
            float accel = Accel * dt;
            VX += Math.Clamp(dv, -accel, accel);

            // Jump with coyote time and input buffer.
            coyote = OnGround ? CoyoteTime : coyote - dt;
            buffer = jumpPressed ? JumpBuffer : buffer - dt;
            if (buffer > 0f && coyote > 0f)
            {
                VY = JumpSpeed;
                buffer = coyote = 0f;
                OnGround = false;
            }
            float g = Gravity * (VY < 0f || !jumpHeld ? FallGravityScale : 1f);
            VY -= g * dt;
            VY = Math.Max(VY, -25f);

            MoveX(VX * dt);
            MoveY(VY * dt);
            Rolled += VX * dt;
            if (OnGround) checkpointX = SafeX();

            // Walkers.
            foreach (var w in walkers)
            {
                if (!w.Alive) { w.DeadTime += dt; continue; }
                w.X += w.Dir * Walker.Speed * dt;
                if (w.X < w.Min) { w.X = w.Min; w.Dir = 1f; }
                if (w.X > w.Max) { w.X = w.Max; w.Dir = -1f; }
                if (!Hero.Overlaps(w.Body)) continue;
                bool fromAbove = VY < 0f && Y >= w.Y + Walker.Height * 0.55f;
                if (fromAbove)
                {
                    w.Alive = false;
                    VY = StompBounce;
                    Stomps++;
                    ev = RunEvent.Stomp;
                }
                else if (!Invulnerable)
                {
                    hurt = HurtTime;
                    Hits++;
                    VX = (X < w.X ? -1f : 1f) * 8f;
                    VY = 7f;
                    ev = RunEvent.Hurt;
                }
            }

            foreach (var k in kernels)
            {
                if (k.Taken) continue;
                float dx = k.X - X, dy = k.Y - (Y + HeroSize / 2f);
                if (dx * dx + dy * dy < 0.8f * 0.8f) { k.Taken = true; KernelsTaken++; if (ev == RunEvent.None) ev = RunEvent.Kernel; }
            }

            var bossEv = TickBoss(dt);
            if (Priority(bossEv) > Priority(ev)) ev = bossEv;

            if (Y < -6f)
            {
                Hits++;
                X = checkpointX;
                Y = RespawnY();
                VX = VY = 0f;
                hurt = HurtTime;
                stun = RespawnStun;
                return RunEvent.Fell;
            }
            if (X >= GoalX)
            {
                IsDone = true;
                return RunEvent.Finished;
            }
            X = Math.Max(X, -5.5f);
            return ev;
        }

        /// <summary>A respawn point on solid ground near the hero, away from the edge.</summary>
        float SafeX()
        {
            foreach (var s in solids)
                if (s.H >= 3.9f && X >= s.X && X <= s.Right && Math.Abs(s.Top - Y) < 0.05f)
                    return Math.Min(s.X < 0f ? 1.5f : s.X + 1.2f, s.Right - 1f);   // start of this floor: room for a run-up
            return checkpointX;
        }

        float RespawnY()
        {
            foreach (var s in solids)
                if (s.H >= 3.9f && checkpointX >= s.X && checkpointX <= s.Right) return s.Top + 0.5f;
            return 0.5f;
        }

        void MoveX(float dx)
        {
            X += dx;
            var h = Hero;
            foreach (var s in solids)
            {
                if (!h.Overlaps(s)) continue;
                X = dx > 0 ? s.X - HeroSize / 2f - 0.001f : s.Right + HeroSize / 2f + 0.001f;
                VX = 0f;
                h = Hero;
            }
        }

        void MoveY(float dy)
        {
            Y += dy;
            OnGround = false;
            var h = Hero;
            foreach (var s in solids)
            {
                if (!h.Overlaps(s)) continue;
                if (dy <= 0f) { Y = s.Top; OnGround = true; }
                else Y = s.Y - HeroSize - 0.001f;
                VY = 0f;
                h = Hero;
            }
        }
    }
}
