using System.Collections;
using Krakatuk;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class JuiceTests
{
    [UnityTest]
    public IEnumerator OverlappingHitStops_RestoreTimeScale()
    {
        var juice = new GameObject("Juice").AddComponent<Juice>();
        juice.HitStop(0.12f);
        yield return new WaitForSecondsRealtime(0.03f);
        juice.HitStop(0.12f);
        yield return new WaitForSecondsRealtime(0.1f);
        Assert.Less(Time.timeScale, 1f, "second stop must still be active");
        yield return new WaitForSecondsRealtime(0.1f);
        Assert.AreEqual(1f, Time.timeScale);
        Object.Destroy(juice.gameObject);
    }

    [UnityTest]
    public IEnumerator ResetAll_CancelsActiveHitStop()
    {
        var juice = new GameObject("Juice").AddComponent<Juice>();
        juice.HitStop(1f);
        yield return null;
        juice.ResetAll();
        Assert.AreEqual(1f, Time.timeScale);
        Object.Destroy(juice.gameObject);
    }
}
