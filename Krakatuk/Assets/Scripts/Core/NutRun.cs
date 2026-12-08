using System;
using System.Collections.Generic;

namespace Krakatuk.Core
{
    public enum RunEvent { None, Stomp, Hurt, Fell, Kernel, Finished }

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
        public const float CoyoteTime = 0.1f, JumpBuffer = 0.12f, HurtTime = 1.2f, StompBounce = 10f;
        public const int StompPoints = 100, KernelPoints = 25;

        readonly List<Box> solids = new();
        readonly List<Walker> walkers = new();
        readonly List<Kernel> kernels = new();
        float coyote, buffer, hurt;
        float checkpointX;

        public NutRun(int level, Random rng)
        {
            Build(level, rng);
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

        /// <summary>Ground with gaps, floating shelves, walkers on the ground and kernels to collect.</summary>
        void Build(int level, Random rng)
        {
            float x = -6f;
            int segments = 6 + level;
            solids.Add(new Box(x, -4f, 14f, 4f));             // safe start
            x += 14f;
            for (int i = 0; i < segments; i++)
            {
                float gap = 1.6f + (float)rng.NextDouble() * (0.6f + 0.35f * level);
                x += gap;
                float len = 6f + (float)rng.NextDouble() * 5f;
                solids.Add(new Box(x, -4f, len, 4f));
                // A walker patrols most segments (not the very first after the start).
                if (i > 0 || level > 1)
                {
                    walkers.Add(new Walker { X = x + len * 0.6f, Y = 0f, Min = x + 0.6f, Max = x + len - 0.6f });
                }
                // A shelf above every other segment, with kernels on it.
                if (i % 2 == 1)
                {
                    float sx = x + 1f, sy = 1.7f + (float)rng.NextDouble() * 0.6f, sw = Math.Min(3.5f, len - 2f);
                    solids.Add(new Box(sx, sy - 0.4f, sw, 0.4f));
                    for (int k = 0; k < 3; k++) kernels.Add(new Kernel { X = sx + 0.6f + k * (sw - 1.2f) / 2f, Y = sy + 0.6f });
                }
                else
                {
                    kernels.Add(new Kernel { X = x - gap / 2f, Y = 2.2f });   // floats over the gap: reward the jump
                }
                x += len;
            }
            solids.Add(new Box(x + 1.8f, -4f, 14f, 4f));       // finish runway
            GoalX = x + 6f;
        }

        /// <param name="move">−1 left, 0 none, +1 right.</param>
        /// <param name="jumpPressed">Jump pressed this frame.</param>
        /// <param name="jumpHeld">Jump still held (short tap = short hop).</param>
        public RunEvent Tick(float dt, float move, bool jumpPressed, bool jumpHeld)
        {
            if (IsDone) return RunEvent.None;
            var ev = RunEvent.None;
            hurt = Math.Max(0f, hurt - dt);

            // Horizontal: accelerate toward the target speed.
            float target = Math.Clamp(move, -1f, 1f) * RunSpeed;
            float dv = target - VX;
            float step = Accel * dt;
            VX += Math.Clamp(dv, -step, step);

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

            if (Y < -6f)
            {
                Hits++;
                X = checkpointX;
                Y = 0.5f;
                VX = VY = 0f;
                hurt = HurtTime;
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
                if (s.Top <= 0.01f && X >= s.X && X <= s.Right)
                    return Math.Clamp(X, s.X + 1f, s.Right - 1f);
            return checkpointX;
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
