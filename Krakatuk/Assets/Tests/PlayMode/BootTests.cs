using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Smoke test: the main scene boots and runs a few frames without exceptions.</summary>
public class BootTests
{
    [UnityTest]
    public IEnumerator MainScene_BootsAndRuns()
    {
        SceneManager.LoadScene("Main");
        for (int i = 0; i < 30; i++) yield return null;
        Assert.Pass();
    }
}
