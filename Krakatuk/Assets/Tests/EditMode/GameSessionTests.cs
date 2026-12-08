using Krakatuk.Core;
using NUnit.Framework;

public class GameSessionTests
{
    // Zone 0.4..0.6 at speed 1: hold 0.5 s = hit, 0.8 s = crush, 0.1 s = under.
    static NutSpec Nut(int hits = 1, bool boss = false, float time = 5f) =>
        new() { Id = "n", ZoneCenter = 0.5f, ZoneWidth = 0.2f, FillSpeed = 1f, HitsRequired = hits,
                Points = 100, TimeLimit = time, IsBoss = boss };

    static NutSpec Coal() =>
        new() { Id = "coal", ZoneCenter = 0.5f, ZoneWidth = 0f, FillSpeed = 1f, Points = 50, TimeLimit = 2f, IsDecoy = true };

    static GameSession Session(params WaveSpec[] waves) => new(waves);
    static WaveSpec Wave(params NutSpec[] nuts) => new() { Nuts = nuts };

    static SessionEvent Press(GameSession s, float seconds)
    {
        var e = s.Tick(seconds, true);
        return e != SessionEvent.None ? e : s.Tick(0f, false);
    }

    [Test]
    public void Crack_AddsScoreAndAdvances()
    {
        var s = Session(Wave(Nut(), Nut()));
        Assert.AreEqual(SessionEvent.Cracked, Press(s, 0.5f));
        Assert.AreEqual(100, s.Score);
        Assert.AreEqual(1, s.NutIndex);
    }

    [Test]
    public void Under_CostsToothButKeepsNut()
    {
        var s = Session(Wave(Nut(), Nut()));
        Assert.AreEqual(SessionEvent.Under, Press(s, 0.1f));
        Assert.AreEqual(0, s.NutIndex);
        Assert.AreEqual(GameSession.StartTeeth - 1, s.Teeth);
    }

    [Test]
    public void Crush_CostsToothResetsStreakAndAdvances()
    {
        var s = Session(Wave(Nut(), Nut(), Nut()));
        Press(s, 0.5f);
        Assert.AreEqual(SessionEvent.Crushed, Press(s, 0.8f));
        Assert.AreEqual(GameSession.StartTeeth - 1, s.Teeth);
        Assert.AreEqual(0, s.Streak);
        Assert.AreEqual(2, s.NutIndex);
    }

    [Test]
    public void Timeout_CostsToothAndAdvances()
    {
        var s = Session(Wave(Nut(time: 1f), Nut()));
        Assert.AreEqual(SessionEvent.TimedOut, s.Tick(1.1f, false));
        Assert.AreEqual(1, s.NutIndex);
        Assert.AreEqual(GameSession.StartTeeth - 1, s.Teeth);
    }

    [Test]
    public void ThreeMissesOfAnyKind_Lose()
    {
        var s = Session(Wave(Nut(time: 1f), Nut(), Nut(), Nut()));
        s.Tick(1.1f, false);                       // timeout
        Press(s, 0.1f);                            // under
        Assert.AreEqual(SessionEvent.Lost, Press(s, 0.8f));   // crush
        Assert.IsTrue(s.Lost);
        Assert.AreEqual(SessionEvent.None, s.Tick(1f, true));
    }

    [Test]
    public void MultiHitNut_NeedsAllHits()
    {
        var s = Session(Wave(Nut(hits: 2), Nut()));
        Assert.AreEqual(SessionEvent.PartialHit, Press(s, 0.5f));
        Assert.AreEqual(SessionEvent.Cracked, Press(s, 0.5f));
    }

    [Test]
    public void BossMiss_ResetsHits_AndCrushDoesNotSkipBoss()
    {
        var s = Session(Wave(Nut(hits: 3, boss: true, time: 0f)));
        Press(s, 0.5f);
        Press(s, 0.1f);
        Assert.AreEqual(0, s.HitsOnNut);
        Assert.AreEqual(SessionEvent.Crushed, Press(s, 0.8f));
        Assert.AreEqual(0, s.NutIndex);
        Assert.IsFalse(s.IsOver);
    }

    [Test]
    public void ClearingLastWave_WinsWithToothBonus()
    {
        var s = Session(Wave(Nut()), Wave(Nut()));
        Press(s, 0.5f);
        Assert.AreEqual(1, s.WaveIndex);
        Assert.AreEqual(SessionEvent.Won, Press(s, 0.5f));
        Assert.AreEqual(200 + GameSession.StartTeeth * GameSession.BonusPerTooth, s.Score);
    }

    [Test]
    public void StreakRaisesMultiplier()
    {
        var s = Session(Wave(Nut(), Nut(), Nut(), Nut(), Nut()));
        for (int i = 0; i < 3; i++) Press(s, 0.5f);
        Assert.AreEqual(1.5f, s.Multiplier);
        Assert.AreEqual(100 + 100 + 150, s.Score);
    }

    [Test]
    public void BitingCoal_IsMiss()
    {
        var s = Session(Wave(Coal(), Nut()));
        Assert.AreEqual(SessionEvent.BitCoal, Press(s, 0.3f));
        Assert.AreEqual(GameSession.StartTeeth - 1, s.Teeth);
        Assert.AreEqual(1, s.NutIndex);
    }

    [Test]
    public void LettingCoalRollAway_Scores()
    {
        var s = Session(Wave(Coal(), Nut()));
        Assert.AreEqual(SessionEvent.Avoided, s.Tick(2.1f, false));
        Assert.AreEqual(50, s.Score);
        Assert.AreEqual(GameSession.StartTeeth, s.Teeth);
    }

    [Test]
    public void Shield_AbsorbsOneMiss()
    {
        var s = Session(Wave(Nut(), Nut(), Nut()));
        s.ApplyBoost(Boost.Shield);
        Assert.AreEqual(SessionEvent.Shielded, Press(s, 0.8f));
        Assert.AreEqual(GameSession.StartTeeth, s.Teeth);
        Assert.AreEqual(0, s.Shields);
        Assert.AreEqual(SessionEvent.Crushed, Press(s, 0.8f));
    }

    [Test]
    public void Heal_RestoresToothUpToMax()
    {
        var s = Session(Wave(Nut(), Nut(), Nut()));
        s.ApplyBoost(Boost.Heal);
        Assert.AreEqual(GameSession.StartTeeth, s.Teeth);
        Press(s, 0.8f);
        s.ApplyBoost(Boost.Heal);
        Assert.AreEqual(GameSession.StartTeeth, s.Teeth);
    }

    [Test]
    public void Wide_WidensZoneForThreeNuts()
    {
        var s = Session(Wave(Nut(), Nut(), Nut(), Nut(), Nut()));
        float normal = s.Meter.ZoneMax - s.Meter.ZoneMin;
        s.ApplyBoost(Boost.Wide);
        Assert.AreEqual(normal * GameSession.WideMul, s.Meter.ZoneMax - s.Meter.ZoneMin, 1e-4f);
        for (int i = 0; i < GameSession.BoostNuts; i++) Press(s, 0.5f);
        Assert.AreEqual(normal, s.Meter.ZoneMax - s.Meter.ZoneMin, 1e-4f);
    }

    [Test]
    public void Slow_MakesSameHoldUnderfill()
    {
        var s = Session(Wave(Nut(), Nut()));
        s.ApplyBoost(Boost.Slow);
        // 0.5 s at 0.65 speed = 0.325 < zone min 0.4
        Assert.AreEqual(SessionEvent.Under, Press(s, 0.5f));
    }

    [Test]
    public void ExternalDamage_SharesTeeth()
    {
        var s = Session(Wave(Nut()));
        Assert.AreEqual(SessionEvent.BitCoal, s.Damage());
        Assert.AreEqual(SessionEvent.BitCoal, s.Damage());
        Assert.AreEqual(SessionEvent.Lost, s.Damage());
        Assert.IsTrue(s.Lost);
    }

    [Test]
    public void NutsLeftBeforeBoss_CountsRemainingRegularNuts()
    {
        var s = Session(Wave(Nut(), Nut()), Wave(Nut(boss: true, time: 0f)));
        Assert.AreEqual(2, s.NutsLeftBeforeBoss);
        Press(s, 0.5f);
        Assert.AreEqual(1, s.NutsLeftBeforeBoss);
    }

    [Test]
    public void Levels_NutcrackerLevelsEndWithBoss_ThirdIsPlatformer()
    {
        var levels = Balance.Levels();
        Assert.AreEqual(4, levels.Count);
        Assert.IsTrue(levels[2].Platformer, "level 3 is the nut run");
        foreach (var l in levels)
        {
            Assert.Greater(l.WinCoins, 0);
            if (l.Platformer) continue;
            var last = l.Waves[l.Waves.Count - 1];
            Assert.IsTrue(last.Nuts[0].IsBoss, $"level {l.Number}");
            Assert.Greater(l.MiniGames, 0);
            Assert.Greater(l.WinCoins, 0);
            foreach (var w in l.Waves) Assert.AreEqual(l.Lanes == 2, w.Nuts2 != null, $"level {l.Number}");
        }
        Assert.AreEqual(2, levels[3].Lanes, "final level has two nutcrackers");
    }

    // ---- two nutcrackers ----

    static WaveSpec Wave2(NutSpec[] left, NutSpec[] right) => new() { Nuts = left, Nuts2 = right };

    [Test]
    public void TwoLanes_TickIndependently_ShareTeethAndScore()
    {
        var s = new GameSession(new[] { Wave2(new[] { Nut() }, new[] { Nut(), Nut() }) }, 2);
        var evs = s.Tick(0.5f, true, false);
        Assert.AreEqual(0, evs.Count);
        evs = s.Tick(0f, false, false);
        Assert.AreEqual(1, evs.Count);
        Assert.AreEqual(0, evs[0].Lane);
        Assert.AreEqual(SessionEvent.Cracked, evs[0].Event);
        Assert.IsTrue(s.Lanes[0].Done);
        Assert.AreEqual(0, s.Lanes[1].Index);

        s.Tick(0.1f, false, true);
        evs = s.Tick(0f, false, false);
        Assert.AreEqual(SessionEvent.Under, evs[0].Event);
        Assert.AreEqual(1, evs[0].Lane);
        Assert.AreEqual(GameSession.StartTeeth - 1, s.Teeth);
        Assert.AreEqual(100, s.Score);
    }

    [Test]
    public void TwoLanes_WaveAdvancesOnlyWhenBothDone_ThenWin()
    {
        var s = new GameSession(new[]
        {
            Wave2(new[] { Nut() }, new[] { Nut() }),
            Wave2(new[] { Nut() }, new[] { Nut() }),
        }, 2);
        s.Tick(0.5f, true, false); s.Tick(0f, false, false);
        Assert.AreEqual(0, s.WaveIndex);
        s.Tick(0.5f, false, true); s.Tick(0f, false, false);
        Assert.AreEqual(1, s.WaveIndex);

        s.Tick(0.5f, true, true);
        var evs = s.Tick(0f, false, false);
        Assert.AreEqual(2, evs.Count);
        Assert.AreEqual(SessionEvent.Won, evs[1].Event);
        Assert.IsTrue(s.Won);
    }

    [Test]
    public void TwoLanes_TimeoutsOnBothLanes_CanLoseInOneTick()
    {
        var s = new GameSession(new[] { Wave2(new[] { Nut(time: 1f) }, new[] { Nut(time: 1f) }) }, 2);
        s.Damage();
        var evs = s.Tick(1.1f, false, false);
        Assert.AreEqual(SessionEvent.TimedOut, evs[0].Event);
        Assert.AreEqual(SessionEvent.Lost, evs[1].Event);
        Assert.IsTrue(s.Lost);
    }

    [Test]
    public void NutsLeftBeforeBoss_CountsBothLanes()
    {
        var s = new GameSession(new[]
        {
            Wave2(new[] { Nut(), Nut() }, new[] { Nut() }),
            Wave2(new[] { Nut(boss: true) }, new[] { Nut(boss: true) }),
        }, 2);
        Assert.AreEqual(3, s.NutsLeftBeforeBoss);
    }
}
