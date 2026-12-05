using System.Collections;
using System.Collections.Generic;
using System.IO;
using NpcDemo.Presentation.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>
    /// G9.1a Done-when: a PlayMode test reaches every element of the UI gallery by keyboard,
    /// and the gallery renders to a review PNG. Extends InputTestFixture so Tab presses go
    /// through the real Input System (same pattern as InteractorTests).
    /// </summary>
    public class UiGalleryTests : InputTestFixture
    {
        Keyboard _keyboard;
        readonly List<GameObject> _cleanup = new();

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
        }

        public override void TearDown()
        {
            foreach (var go in _cleanup)
                if (go != null) Object.DestroyImmediate(go);
            _cleanup.Clear();
            base.TearDown();
        }

        UiGallery MakeGallery()
        {
            var go = new GameObject("UiGallery");
            var gallery = go.AddComponent<UiGallery>();
            _cleanup.Add(go);
            return gallery;
        }

        void PressKey(Key key) => InputSystem.QueueStateEvent(_keyboard, new KeyboardState(key));
        void ReleaseAll() => InputSystem.QueueStateEvent(_keyboard, new KeyboardState());

        // ── 1. Keyboard reaches every element ────────────────────────────────

        [UnityTest]
        public IEnumerator Tab_Reaches_Every_Gallery_Element()
        {
            var gallery = MakeGallery();
            yield return null;
            yield return null;

            int count = gallery.Items.Count;
            Assert.That(count, Is.GreaterThanOrEqualTo(5),
                "the gallery should showcase every element of the style kit");

            var visited = new HashSet<VisualElement>();
            if (gallery.Focused != null) visited.Add(gallery.Focused);

            for (int i = 0; i < count; i++)
            {
                PressKey(Key.Tab);
                yield return null;
                ReleaseAll();
                yield return null;
                if (gallery.Focused != null) visited.Add(gallery.Focused);
            }

            Assert.That(visited.Count, Is.EqualTo(count),
                "every gallery element must be reachable by pressing Tab");
            CollectionAssert.AreEquivalent(gallery.Items, visited);
        }

        // ── 2. Renders to the review folder ──────────────────────────────────

        [UnityTest]
        public IEnumerator Renders_Gallery_To_Review_Png()
        {
            var gallery = MakeGallery();
            yield return null;
            yield return null;
            for (int i = 0; i < 6; i++) yield return null; // let the runtime panel repaint

            string root = Path.GetDirectoryName(Application.dataPath);
            string path = Path.Combine(root, "docs", "review", "G9.1a", "gallery.png");

            if (!gallery.CanCapture)
            {
                Assert.Ignore("No graphics device in this batch run; UI render skipped.");
                yield break;
            }

            Assert.IsTrue(gallery.SaveCaptureToPng(path, out var err), err);
            FileAssert.Exists(path);
            Assert.That(new FileInfo(path).Length, Is.GreaterThan(1000),
                "the render PNG should hold real pixels, not an empty buffer");
        }
    }
}
