using System.Collections;
using System.IO;
using NpcDemo.EngineApi;
using NpcDemo.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>G7.3b live check: badge shows the emotion returned by the release stack (checked in G10.2).</summary>
    public class EmotionBadgeLiveTests
    {
        EmotionBadge? _badge;

        [TearDown]
        public void TearDown()
        {
            if (_badge != null) Object.DestroyImmediate(_badge.gameObject);
        }

        [Explicit, Category("Live")]
        [UnityTest]
        public IEnumerator Badge_Shows_The_Engine_Emotion()
        {
            var config = EngineConfig.Load(Path.Combine(Application.dataPath, ".."));
            var transport = new RestTransport(config, new SystemHttpSender());

            _badge = new GameObject("EmotionBadge").AddComponent<EmotionBadge>();

            var task = _badge.OpenAsync(transport, "mira_innkeeper");
            while (!task.IsCompleted) yield return null;

            Assert.That(_badge.HasData, Is.True, "badge has data after open");
            Assert.That(_badge.Label, Is.Not.Null.And.Not.Empty, "badge label is set");
        }
    }
}
