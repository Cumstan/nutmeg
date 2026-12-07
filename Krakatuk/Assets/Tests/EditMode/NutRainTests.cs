using System.Linq;
using Krakatuk.Core;
using NUnit.Framework;

public class NutRainTests
{
    static NutRain Rain(int level = 1, int seed = 1) => new(level, new System.Random(seed));

    static void Run(NutRain r, float seconds)
    {
        for (float t = 0; t < seconds; t += 0.02f) r.Tick(0.02f);
    }

    [Test]
    public void ItemsAppearAfterLead_AndAllEventuallyFall()
    {
        var r = Rain();
        r.Tick(0.5f);
        Assert.AreEqual(0, r.Items.Count);
        Run(r, 2f);
        Assert.Greater(r.Items.Count, 0);
        Run(r, 15f);
        Assert.IsTrue(r.IsDone);
        Assert.AreEqual(r.NutsTotal, r.NutsMissed);
    }

    [Test]
    public void ThrownItemsStayOnScreenAtApex()
    {
        var r = Rain(3, 7);
        float maxY = float.MinValue;
        for (int i = 0; i < 1000 && !r.IsDone; i++)
        {
            r.Tick(0.02f);
            foreach (var it in r.Items) maxY = System.Math.Max(maxY, it.Y);
        }
        Assert.Less(maxY, 4.5f);
        Assert.Greater(maxY, -1f);
    }

    [Test]
    public void HittingEveryNut_IsPerfect()
    {
        var r = Rain();
        for (int i = 0; i < 1000 && !r.IsDone; i++)
        {
            r.Tick(0.02f);
            foreach (var it in r.Items.ToList())
                if (it.Kind == RainKind.Nut) Assert.AreSame(it, r.Hit(it.X, it.Y));
        }
        Assert.IsTrue(r.Perfect);
        Assert.AreEqual(r.NutsTotal, r.NutsCracked);
    }

    [Test]
    public void MissingTap_ReturnsNull()
    {
        var r = Rain();
        Run(r, 2f);
        Assert.IsNull(r.Hit(100f, 100f));
    }

    [Test]
    public void HigherLevel_HasMoreCoal()
    {
        int Coal(int level)
        {
            var r = Rain(level);
            int n = 0;
            for (int i = 0; i < 1000 && !r.IsDone; i++)
            {
                r.Tick(0.02f);
                foreach (var it in r.Items.ToList())
                    if (it.Kind == RainKind.Coal) { n++; r.Hit(it.X, it.Y); }
            }
            return n;
        }
        Assert.Less(Coal(1), Coal(3));
    }
}
