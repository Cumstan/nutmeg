using System.Linq;
using Krakatuk.Core;
using NUnit.Framework;

public class MouseHolesTests
{
    static void Run(IMiniGame g, float seconds)
    {
        for (float t = 0; t < seconds; t += 0.02f) g.Tick(0.02f);
    }

    [Test]
    public void CrittersAppearAfterLead_AndGameEnds()
    {
        var g = new MouseHoles(1, new System.Random(3));
        g.Tick(0.5f);
        Assert.AreEqual(0, g.Critters.Count);
        Run(g, 1f);
        Assert.Greater(g.Critters.Count, 0);
        Run(g, 20f);
        Assert.IsTrue(g.IsDone);
        Assert.Greater(g.MiceEscaped, 0);
        Assert.IsFalse(g.Perfect);
    }

    [Test]
    public void NeverTwoCrittersInOneHole()
    {
        var g = new MouseHoles(3, new System.Random(5));
        for (int i = 0; i < 800; i++)
        {
            g.Tick(0.02f);
            var used = new System.Collections.Generic.HashSet<int>();
            foreach (var c in g.Critters) Assert.IsTrue(used.Add(c.Hole));
        }
    }

    [Test]
    public void HittingEveryMouseAndSkippingSoldiers_IsPerfect()
    {
        var g = new MouseHoles(2, new System.Random(11));
        bool sawSoldier = false;
        while (!g.IsDone)
        {
            g.Tick(0.02f);
            foreach (var c in g.Critters.ToArray())
            {
                if (c.Kind == CritterKind.Soldier) { sawSoldier = true; continue; }
                if (c.Height < 1f) continue;
                var (x, y) = g.Holes[c.Hole];
                Assert.IsTrue(g.TryHit(x, y + 0.4f, out var hit));
                Assert.AreEqual(c.Kind == CritterKind.Mouse ? MiniKind.Good : MiniKind.Boost, hit.Kind);
            }
        }
        Assert.IsTrue(sawSoldier);
        Assert.Greater(g.GoodHits, 5);
        Assert.IsTrue(g.Perfect);
    }

    [Test]
    public void TappingSoldier_IsHazard()
    {
        var g = new MouseHoles(3, new System.Random(2));
        for (int i = 0; i < 2000; i++)
        {
            g.Tick(0.02f);
            foreach (var c in g.Critters)
            {
                if (c.Kind != CritterKind.Soldier || c.Height < 1f) continue;
                var (x, y) = g.Holes[c.Hole];
                Assert.IsTrue(g.TryHit(x, y + 0.4f, out var hit));
                Assert.AreEqual(MiniKind.Hazard, hit.Kind);
                return;
            }
        }
        Assert.Fail("no soldier appeared");
    }

    [Test]
    public void TapOnEmptySpot_Misses()
    {
        var g = new MouseHoles(1, new System.Random(1));
        Run(g, 2f);
        Assert.IsFalse(g.TryHit(100f, 100f, out _));
    }

    [Test]
    public void Factory_AlternatesKinds()
    {
        var rng = new System.Random(1);
        Assert.IsInstanceOf<NutRain>(MiniGames.Create(0, 1, rng, 7f, 4f));
        Assert.IsInstanceOf<MouseHoles>(MiniGames.Create(1, 1, rng, 7f, 4f));
    }
}
