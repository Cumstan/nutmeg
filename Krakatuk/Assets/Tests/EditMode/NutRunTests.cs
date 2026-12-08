using Krakatuk.Core;
using NUnit.Framework;

public class NutRunTests
{
    const float Dt = 1f / 60f;

    static void Step(NutRun run, float seconds, float move, bool jump = false)
    {
        for (float t = 0; t < seconds; t += Dt) run.Tick(Dt, move, jump, jump);
    }

    [Test]
    public void Hero_LandsOnGround()
    {
        var run = new NutRun(1, new System.Random(1));
        Step(run, 0.5f, 0f);
        Assert.IsTrue(run.OnGround);
        Assert.AreEqual(0f, run.Y, 0.01f);
    }

    [Test]
    public void Jump_LeavesGround_AndComesBack()
    {
        var run = new NutRun(1, new System.Random(1));
        Step(run, 0.2f, 0f);
        run.Tick(Dt, 0f, true, true);
        Step(run, 0.15f, 0f, jump: true);
        Assert.Greater(run.Y, 1f);
        Step(run, 2f, 0f);
        Assert.IsTrue(run.OnGround);
    }

    [Test]
    public void StompFromAbove_KillsWalker_AndBounces()
    {
        var run = new NutRun(2, new System.Random(3));
        var w = run.Walkers[0];
        // Drop the hero right above the walker.
        typeof(NutRun).GetProperty("X").SetValue(run, w.X);
        typeof(NutRun).GetProperty("Y").SetValue(run, w.Y + Walker.Height + 0.05f);
        typeof(NutRun).GetProperty("VY").SetValue(run, -5f);
        var ev = run.Tick(Dt, 0f, false, false);
        Assert.AreEqual(RunEvent.Stomp, ev);
        Assert.IsFalse(w.Alive);
        Assert.Greater(run.VY, 0f);
    }

    [Test]
    public void SideContact_Hurts_ThenInvulnerable()
    {
        var run = new NutRun(2, new System.Random(3));
        var w = run.Walkers[0];
        typeof(NutRun).GetProperty("X").SetValue(run, w.X - 0.5f);
        typeof(NutRun).GetProperty("Y").SetValue(run, w.Y);
        Assert.AreEqual(RunEvent.Hurt, run.Tick(Dt, 0f, false, false));
        Assert.IsTrue(run.Invulnerable);
        Assert.AreEqual(1, run.Hits);
    }

    [Test]
    public void FallingIntoGap_CostsHit_AndRespawns()
    {
        var run = new NutRun(1, new System.Random(1));
        Step(run, 0.3f, 0f);
        typeof(NutRun).GetProperty("Y").SetValue(run, -5.9f);
        typeof(NutRun).GetProperty("VY").SetValue(run, -10f);
        var ev = RunEvent.None;
        for (int i = 0; i < 10 && ev != RunEvent.Fell; i++) ev = run.Tick(Dt, 0f, false, false);
        Assert.AreEqual(RunEvent.Fell, ev);
        Assert.AreEqual(1, run.Hits);
        Assert.Greater(run.Y, 0f);
    }

    [Test]
    public void ReachingGoal_Finishes()
    {
        var run = new NutRun(1, new System.Random(1));
        typeof(NutRun).GetProperty("X").SetValue(run, run.GoalX - 0.05f);
        Step(run, 0.3f, 1f);
        Assert.IsTrue(run.IsDone);
    }
}

public class NutRunFrameTests
{
    [Test]
    public void LongFrames_DoNotTunnelThroughFloor()
    {
        var run = new NutRun(1, new System.Random(1));
        // 3 frames of 0.3 s standing still: must stay on the start floor.
        for (int i = 0; i < 3; i++) Assert.AreNotEqual(RunEvent.Fell, run.Tick(0.3f, 0f, false, false));
        Assert.IsTrue(run.OnGround);
        Assert.AreEqual(0f, run.Y, 0.01f);
    }
}

public class NutRunBossTests
{
    const float Dt = 1f / 60f;

    static void Put(NutRun run, float x)
    {
        typeof(NutRun).GetProperty("X").SetValue(run, x);
        typeof(NutRun).GetProperty("Y").SetValue(run, 0f);
    }

    /// <summary>Runs until the given event (or a timeout), holding the hero at x each frame.</summary>
    static RunEvent RunUntilBite(NutRun run, System.Func<float> x)
    {
        for (int i = 0; i < 60 * 10; i++)
        {
            Put(run, x());
            var ev = run.Tick(Dt, 0f, false, false);
            if (ev is RunEvent.BossHit or RunEvent.Hurt or RunEvent.BossDown or RunEvent.BossSlam) return ev;
        }
        return RunEvent.None;
    }

    /// <summary>A gap in the current wave (an icicle that is not falling), or −1.</summary>
    static int Gap(NutRun run)
    {
        for (int i = 0; i < NutRun.Icicles; i++) if (!run.IcicleFalling(i)) return i;
        return -1;
    }

    static int Falling(NutRun run)
    {
        for (int i = 0; i < NutRun.Icicles; i++) if (run.IcicleFalling(i)) return i;
        return -1;
    }

    [Test]
    public void DodgingEveryWave_EndsTheStorm_OpensGate()
    {
        var run = new NutRun(3, new System.Random(5));
        Assert.Contains(run.BossGate, (System.Collections.ICollection)run.Solids);
        for (int wave = 0; wave < NutRun.BossWaves; wave++)
        {
            // Before the wave is picked stand at the arena door (the storm wakes), then hide in a gap.
            Assert.AreEqual(RunEvent.BossHit, RunUntilBite(run, () => run.Boss is BossPhase.Warn or BossPhase.Slam ? run.IcicleX(Gap(run)) : run.ArenaX + 3f), $"wave {wave}");
            Assert.AreEqual(wave + 1, run.BossWave);
        }
        RunEvent last = RunEvent.None;
        for (int i = 0; i < 120 && last != RunEvent.BossDown; i++) last = run.Tick(Dt, 0f, false, false);
        Assert.AreEqual(RunEvent.BossDown, last);
        Assert.AreEqual(BossPhase.Defeated, run.Boss);
        Assert.AreEqual(0, run.Hits);
        foreach (var s in run.Solids) Assert.AreNotEqual(run.BossGate.X, s.X, "gate removed");
    }

    [Test]
    public void StandingUnderAFallingIcicle_CostsATooth()
    {
        var run = new NutRun(3, new System.Random(5));
        Assert.AreEqual(RunEvent.Hurt, RunUntilBite(run, () => run.Boss is BossPhase.Warn or BossPhase.Slam ? run.IcicleX(Falling(run)) : run.ArenaX + 3f));
        Assert.AreEqual(1, run.Hits);
    }

    [Test]
    public void EveryWave_LeavesAtLeastTwoGaps()
    {
        for (int seed = 0; seed < 30; seed++)
        {
            var run = new NutRun(3, new System.Random(seed));
            for (int wave = 0; wave < NutRun.BossWaves; wave++)
            {
                RunUntilBite(run, () => (run.Boss is BossPhase.Warn or BossPhase.Slam) && Gap(run) >= 0 ? run.IcicleX(Gap(run)) : run.ArenaX + 3f);
                // RunUntilBite returns at the drop: the wave's set is still marked.
                int gaps = 0;
                for (int i = 0; i < NutRun.Icicles; i++) if (!run.IcicleFalling(i)) gaps++;
                Assert.GreaterOrEqual(gaps, 2, $"seed {seed} wave {wave}");
            }
        }
    }
}
