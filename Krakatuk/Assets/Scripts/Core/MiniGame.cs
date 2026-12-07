namespace Krakatuk.Core
{
    public enum MiniKind { Good, Hazard, Boost }

    /// <summary>What a tap in a mini-game hit. Look is an art id for debris colour.</summary>
    public readonly struct MiniHit
    {
        public readonly MiniKind Kind;
        public readonly Boost Boost;
        public readonly float X, Y;
        public readonly int Points;
        public readonly string Look;

        public MiniHit(MiniKind kind, float x, float y, int points, string look, Boost boost = default)
        {
            Kind = kind; X = x; Y = y; Points = points; Look = look; Boost = boost;
        }
    }

    /// <summary>
    /// A tap-based interlude played on the board. Teeth are shared with the main game:
    /// a Hazard hit costs one. Good hits give points and one coin each.
    /// </summary>
    public interface IMiniGame
    {
        string TitleKey { get; }
        string HintKey { get; }
        void Tick(float dt);
        bool TryHit(float x, float y, out MiniHit hit);
        bool IsDone { get; }
        bool Perfect { get; }
        int GoodHits { get; }
    }

    public static class MiniGames
    {
        public const int PerfectBonus = 200, PerfectCoins = 5;
        public const int Kinds = 3;

        /// <summary>Creates mini-game number <paramref name="kind"/> (0 = nut rain, 1 = mouse holes, 2 = shell game).</summary>
        public static IMiniGame Create(int kind, int level, System.Random rng, float halfWidth, float halfHeight) =>
            (kind % Kinds) switch
            {
                0 => new NutRain(level, rng, halfWidth),
                1 => new MouseHoles(level, rng, halfWidth, halfHeight),
                _ => new ShellGame(level, rng, halfWidth),
            };
    }
}
