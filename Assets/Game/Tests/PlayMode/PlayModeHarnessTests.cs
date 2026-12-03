using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>
    /// Proves the PlayMode leg of the gate really runs frames. If the runner stops advancing
    /// (frozen Editor, broken Play mode), this fails instead of the suite passing empty.
    /// </summary>
    public class PlayModeHarnessTests
    {
        [UnityTest]
        public IEnumerator Frames_Advance_In_Play_Mode()
        {
            int start = Time.frameCount;
            yield return null;
            yield return null;
            Assert.That(Time.frameCount, Is.GreaterThan(start));
        }
    }
}
