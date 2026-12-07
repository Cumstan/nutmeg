using Krakatuk.Core;
using NUnit.Framework;

public class ShellGameTests
{
    static void RunUntil(ShellGame g, ShellPhase phase, int maxTicks = 5000)
    {
        for (int i = 0; i < maxTicks && g.Phase != phase; i++) g.Tick(0.02f);
        Assert.AreEqual(phase, g.Phase);
    }

    static float CupBodyY(ShellGame g) => g.Y + ShellGame.CupHeight / 2f;

    [Test]
    public void TapsIgnoredUntilPick()
    {
        var g = new ShellGame(1, new System.Random(1));
        Assert.IsFalse(g.TryHit(g.CupX(0), CupBodyY(g), out _));
        RunUntil(g, ShellPhase.Shuffle);
        Assert.IsFalse(g.TryHit(g.CupX(0), CupBodyY(g), out _));
    }

    [Test]
    public void PickingTheNutCup_EveryRound_IsPerfect()
    {
        var g = new ShellGame(3, new System.Random(4));
        for (int r = 0; r < ShellGame.Rounds; r++)
        {
            RunUntil(g, ShellPhase.Pick);
            int cup = g.NutCup;
            Assert.IsTrue(g.TryHit(g.CupX(cup), CupBodyY(g), out var hit));
            Assert.AreEqual(MiniKind.Good, hit.Kind);
            Assert.AreEqual(ShellPhase.Reveal, g.Phase);
        }
        RunUntil(g, ShellPhase.Done);
        Assert.IsTrue(g.IsDone);
        Assert.IsTrue(g.Perfect);
        Assert.AreEqual(3, g.GoodHits);
    }

    [Test]
    public void WrongCup_IsHazard()
    {
        var g = new ShellGame(2, new System.Random(9));
        RunUntil(g, ShellPhase.Pick);
        int wrong = (g.NutCup + 1) % ShellGame.Cups;
        Assert.IsTrue(g.TryHit(g.CupX(wrong), CupBodyY(g), out var hit));
        Assert.AreEqual(MiniKind.Hazard, hit.Kind);
        for (int r = 1; r < ShellGame.Rounds; r++)
        {
            RunUntil(g, ShellPhase.Pick);
            g.TryHit(g.CupX(g.NutCup), CupBodyY(g), out _);
        }
        RunUntil(g, ShellPhase.Done);
        Assert.AreEqual(1, g.Misses);
        Assert.IsFalse(g.Perfect);
    }

    [Test]
    public void CupsEndOnDistinctSlots_AfterShuffle()
    {
        var g = new ShellGame(3, new System.Random(13));
        RunUntil(g, ShellPhase.Pick);
        var xs = new System.Collections.Generic.HashSet<float>();
        for (int c = 0; c < ShellGame.Cups; c++) Assert.IsTrue(xs.Add(g.CupX(c)));
    }

    [Test]
    public void Factory_MakesShellGame()
    {
        Assert.IsInstanceOf<ShellGame>(MiniGames.Create(2, 1, new System.Random(1), 7f, 4f));
    }
}
