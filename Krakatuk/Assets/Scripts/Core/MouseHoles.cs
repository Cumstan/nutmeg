using System;
using System.Collections.Generic;

namespace Krakatuk.Core
{
    public enum CritterKind { Mouse, Soldier, Gift }

    public sealed class Critter
    {
        public CritterKind Kind;
        public Boost Boost;              // for gifts
        public int Hole;
        public float Age, UpTime;
        public bool Alive = true;

        const float Rise = 0.12f;

        /// <summary>0 = hidden in the hole, 1 = fully out.</summary>
        public float Height => Math.Clamp(Math.Min(Age, UpTime - Age) / Rise, 0f, 1f);
    }

    /// <summary>
    /// Whack-a-mole on the board: the Mouse King's mice peek out of holes. Tap mice for points,
    /// tap gifts for boosters, never tap the tin soldier — he is on our side (−1 tooth).
    /// </summary>
    public sealed class MouseHoles : IMiniGame
    {
        public const int PointsPerMouse = 60;
        const float Lead = 1.0f;

        readonly Random rng;
        readonly float duration, interval, upTime, soldierChance;
        readonly List<Critter> critters = new();
        readonly Queue<float> giftTimes = new();
        float time, nextSpawn;

        public MouseHoles(int level, Random rng, float halfWidth = 7f, float halfHeight = 4f)
        {
            this.rng = rng;
            duration = 11f + level;
            interval = 0.85f - 0.12f * level;          // 0.73 / 0.61 / 0.49
            upTime = 1.25f - 0.15f * level;            // 1.10 / 0.95 / 0.80
            soldierChance = 0.15f + 0.05f * level;

            float dx = Math.Min(5f, halfWidth * 0.62f), y = Math.Min(2.2f, halfHeight * 0.5f);
            Holes = new[]
            {
                (-dx, y), (0f, y), (dx, y),
                (-dx, -y), (0f, -y), (dx, -y),
            };
            giftTimes.Enqueue(Lead + duration * 0.3f);
            giftTimes.Enqueue(Lead + duration * 0.7f);
            nextSpawn = Lead;
        }

        public (float x, float y)[] Holes { get; }
        public IReadOnlyList<Critter> Critters => critters;
        public float HoleRadius => 0.95f;
        public int MiceEscaped { get; private set; }
        public int GoodHits { get; private set; }
        public int SoldiersHit { get; private set; }

        public string TitleKey => "mice_title";
        public string HintKey => "mice_hint";
        public bool IsDone => time >= Lead + duration && critters.Count == 0;
        public bool Perfect => IsDone && MiceEscaped == 0 && SoldiersHit == 0 && GoodHits > 0;

        public void Tick(float dt)
        {
            time += dt;
            for (int i = critters.Count - 1; i >= 0; i--)
            {
                var c = critters[i];
                c.Age += dt;
                if (c.Age < c.UpTime) continue;
                if (c.Kind == CritterKind.Mouse) MiceEscaped++;
                c.Alive = false;
                critters.RemoveAt(i);
            }

            if (time >= Lead + duration) return;
            if (giftTimes.Count > 0 && time >= giftTimes.Peek())
            {
                giftTimes.Dequeue();
                Spawn(CritterKind.Gift);
            }
            if (time >= nextSpawn)
            {
                nextSpawn = time + interval * (0.75f + 0.5f * (float)rng.NextDouble());
                Spawn(rng.NextDouble() < soldierChance ? CritterKind.Soldier : CritterKind.Mouse);
            }
        }

        void Spawn(CritterKind kind)
        {
            int hole = FreeHole();
            if (hole < 0) return;
            critters.Add(new Critter
            {
                Kind = kind,
                Hole = hole,
                Boost = (Boost)rng.Next(4),
                UpTime = kind == CritterKind.Gift ? upTime * 1.3f : upTime,
            });
        }

        int FreeHole()
        {
            var free = new List<int>();
            for (int h = 0; h < Holes.Length; h++)
            {
                bool used = false;
                foreach (var c in critters) used |= c.Hole == h;
                if (!used) free.Add(h);
            }
            return free.Count == 0 ? -1 : free[rng.Next(free.Count)];
        }

        public bool TryHit(float x, float y, out MiniHit hit)
        {
            hit = default;
            foreach (var c in critters)
            {
                if (c.Height < 0.3f) continue;               // still deep in the hole
                var (hx, hy) = Holes[c.Hole];
                float dx = hx - x, dy = hy + 0.4f - y;       // critter body sits a bit above the hole
                if (dx * dx + dy * dy > HoleRadius * HoleRadius) continue;

                c.Alive = false;
                critters.Remove(c);
                switch (c.Kind)
                {
                    case CritterKind.Mouse:
                        GoodHits++;
                        hit = new MiniHit(MiniKind.Good, hx, hy + 0.4f, PointsPerMouse, "mouse");
                        break;
                    case CritterKind.Soldier:
                        SoldiersHit++;
                        hit = new MiniHit(MiniKind.Hazard, hx, hy + 0.4f, 0, "soldier");
                        break;
                    default:
                        hit = new MiniHit(MiniKind.Boost, hx, hy + 0.4f, 0, "gift", c.Boost);
                        break;
                }
                return true;
            }
            return false;
        }
    }
}
