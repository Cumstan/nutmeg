using Krakatuk.Core;
using NUnit.Framework;

public class GameSessionTests
{
    // Zone 0.4..0.6 at speed 1: hold 0.5 s = hit, 0.8 s = crush, 0.1 s = under.
    static NutSpec Nut(int hits = 1, bool boss = false, float time = 5f) =>
        new() { ZoneCenter = 0.5f, ZoneWidth = 0.2f, FillSpeed = 1f, HitsRequired = hits,
                Points = 100, TimeLimit = time, IsBoss = boss };

    static GameSession Session(params WaveSpec[] waves) => new(waves);
    static WaveSpec Wave(params NutSpec[] nuts) => new() { TitleKey = "w", Nuts = nuts };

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
    public void Under_KeepsSameNut()
    {
        var s = Session(Wave(Nut(), Nut()));
        Assert.AreEqual(SessionEvent.Under, Press(s, 0.1f));
        Assert.AreEqual(0, s.NutIndex);
        Assert.AreEqual(GameSession.StartTeeth, s.Teeth);
    }

    [Test]
    public void Crush_CostsToothAndResetsStreak()
    {
        var s = Session(Wave(Nut(), Nut(), Nut()));
        Press(s, 0.5f);
        Assert.AreEqual(SessionEvent.Crushed, Press(s, 0.8f));
        Assert.AreEqual(GameSession.StartTeeth - 1, s.Teeth);
        Assert.AreEqual(0, s.Streak);
    }

    [Test]
    public void LosingAllTeeth_Loses()
    {
        var s = Session(Wave(Nut(), Nut(), Nut(), Nut()));
        Press(s, 0.8f);
        Press(s, 0.8f);
        Assert.AreEqual(SessionEvent.Lost, Press(s, 0.8f));
        Assert.IsTrue(s.Lost);
        Assert.AreEqual(SessionEvent.None, s.Tick(1f, true));
    }

    [Test]
    public void Timeout_AdvancesWithoutToothLoss()
    {
        var s = Session(Wave(Nut(time: 1f), Nut()));
        Assert.AreEqual(SessionEvent.TimedOut, s.Tick(1.1f, false));
        Assert.AreEqual(1, s.NutIndex);
        Assert.AreEqual(GameSession.StartTeeth, s.Teeth);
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
    public void DefaultBalance_HasFourWavesEndingWithBoss()
    {
        var waves = Balance.Waves();
        Assert.AreEqual(4, waves.Count);
        Assert.IsTrue(waves[3].Nuts[0].IsBoss);
    }
}
