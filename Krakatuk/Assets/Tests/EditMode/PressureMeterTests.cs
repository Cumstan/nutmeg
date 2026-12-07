using Krakatuk.Core;
using NUnit.Framework;

public class PressureMeterTests
{
    static NutSpec Spec(float center = 0.5f, float width = 0.2f, float speed = 1f,
                        float amp = 0f, float swing = 0f) =>
        new() { ZoneCenter = center, ZoneWidth = width, FillSpeed = speed,
                SwingAmplitude = amp, SwingSpeed = swing };

    static PressResult HoldFor(PressureMeter m, float seconds)
    {
        var r = m.Tick(seconds, true);
        return r != PressResult.None ? r : m.Tick(0f, false);
    }

    [Test] public void NoInput_ReturnsNone() =>
        Assert.AreEqual(PressResult.None, new PressureMeter(Spec()).Tick(1f, false));

    [Test] public void ReleaseBelowZone_IsUnder() =>
        Assert.AreEqual(PressResult.Under, HoldFor(new PressureMeter(Spec()), 0.2f));

    [Test] public void ReleaseInsideZone_IsHit() =>
        Assert.AreEqual(PressResult.Hit, HoldFor(new PressureMeter(Spec()), 0.5f));

    [Test] public void ReleaseAboveZone_IsOver() =>
        Assert.AreEqual(PressResult.Over, HoldFor(new PressureMeter(Spec()), 0.8f));

    [Test]
    public void HoldingToFull_CrushesWithoutRelease()
    {
        var m = new PressureMeter(Spec());
        Assert.AreEqual(PressResult.Over, m.Tick(1.5f, true));
        Assert.AreEqual(0f, m.Value);
    }

    [Test]
    public void ValueResetsAfterRelease()
    {
        var m = new PressureMeter(Spec());
        HoldFor(m, 0.5f);
        Assert.AreEqual(0f, m.Value);
        Assert.IsFalse(m.IsHeld);
    }

    [Test]
    public void SwingingZone_MovesOverTime()
    {
        var m = new PressureMeter(Spec(amp: 0.2f, swing: 1f));
        float before = m.ZoneMin;
        m.Tick(1f, false);
        Assert.AreNotEqual(before, m.ZoneMin);
    }

    [Test]
    public void ZoneIsClampedToUnitRange()
    {
        var m = new PressureMeter(Spec(center: 0.95f, width: 0.3f));
        Assert.AreEqual(1f, m.ZoneMax);
    }
}
