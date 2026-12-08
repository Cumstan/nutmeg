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
