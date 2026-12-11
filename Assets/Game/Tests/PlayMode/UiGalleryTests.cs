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

        // 3. The stylesheet resolves to today's palette

        static void AssertColour(Color actual, int r, int g, int b, string what)
        {
            Assert.That(actual.r, Is.EqualTo(r / 255f).Within(0.004f), what + " r");
            Assert.That(actual.g, Is.EqualTo(g / 255f).Within(0.004f), what + " g");
            Assert.That(actual.b, Is.EqualTo(b / 255f).Within(0.004f), what + " b");
            Assert.That(actual.a, Is.EqualTo(1f).Within(0.004f), what + " a");
        }

        [UnityTest]
        public IEnumerator Gallery_Resolves_Background_Text_Accent_And_Frame_Colours()
        {
            var gallery = MakeGallery();
            for (int i = 0; i < 8; i++) yield return null;

            var root = gallery.GetComponent<UIDocument>().rootVisualElement;
            var subtitle = root.Q<Label>("subtitle");
            var body = root.Q<Label>("body");
            var panel = root.Q("panel");
            var badge = root.Q<Label>("badge");
            Assert.IsNotNull(subtitle);
            Assert.IsNotNull(body);
            Assert.IsNotNull(panel);
            Assert.IsNotNull(badge);

            AssertColour(root.Q(className: UiKit.Root).resolvedStyle.backgroundColor, 0x1b, 0x17, 0x10, "background");
            AssertColour(body.resolvedStyle.color, 0xe8, 0xdc, 0xc5, "text");
            AssertColour(subtitle.resolvedStyle.color, 0xd9, 0xb3, 0x6c, "accent (subtitle)");
            AssertColour(badge.resolvedStyle.backgroundColor, 0xd9, 0xb3, 0x6c, "accent (badge)");
            AssertColour(panel.resolvedStyle.borderTopColor, 0x7a, 0x5c, 0x34, "frame");
            AssertColour(panel.resolvedStyle.backgroundColor, 0x2a, 0x22, 0x19, "panel fill");
        }
    }
}
