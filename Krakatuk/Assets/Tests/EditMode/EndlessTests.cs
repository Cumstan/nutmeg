using Krakatuk.Core;
using NUnit.Framework;

public class EndlessTests
{
    [Test]
    public void EveryFifthWave_IsABoss_TheRestAreNot()
    {
        var waves = new EndlessWaves();
        for (int i = 0; i < 30; i++)
            Assert.AreEqual(i % Balance.EndlessBossEvery == Balance.EndlessBossEvery - 1, waves[i].IsBoss, $"wave {i}");
    }

    [Test]
    public void Waves_AreStable_AndGrowLonger()
    {
        var waves = new EndlessWaves();
        Assert.AreSame(waves[3], waves[3]);
        Assert.AreEqual(Balance.EndlessWave(7).Nuts.Count, waves[7].Nuts.Count);
        Assert.Greater(waves[16].Nuts.Count, waves[0].Nuts.Count);
        Assert.Less(waves[16].Nuts[0].TimeLimit > 0 ? waves[16].Nuts[0].TimeLimit : 99f, 5f + 1.01f);
    }

    [Test]
    public void Session_NeverWins_EndsOnlyWhenTeethRunOut()
    {
        var s = new GameSession(Balance.Endless().Waves);
        Assert.IsTrue(s.Endless);
        int guard = 0;
        while (!s.IsOver && guard++ < 100000) s.Tick(0.1f, false);   // never pressing: nuts time out
        Assert.IsTrue(s.Lost);
        Assert.IsFalse(s.Won);
    }
}
