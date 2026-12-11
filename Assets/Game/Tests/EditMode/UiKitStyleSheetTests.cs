using System.IO;
using System.Text.RegularExpressions;
using NpcDemo.Presentation.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace NpcDemo.Tests.EditMode
{
    /// <summary>
    /// Pins the G9.1a style-kit deliverables: the kit USS imports as a StyleSheet and declares
    /// every kit class, and the runtime theme imports Unity's default theme.
    /// </summary>
    public class UiKitStyleSheetTests
    {
        const string KitAsset   = "Assets/Game/Presentation/UI/Resources/UiKit.uss";
        const string ThemeAsset = "Assets/Game/Presentation/UI/Resources/NpcRuntimeTheme.tss";

        static string Abs(string assetPath) =>
            Path.Combine(Path.GetDirectoryName(Application.dataPath), assetPath);

        [Test]
        public void UiKit_Uss_Imports_As_StyleSheet()
        {
            var sheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(KitAsset);
            Assert.IsNotNull(sheet, $"{KitAsset} must import as a StyleSheet");
        }

        [Test]
        public void UiKit_Uss_Declares_Every_Kit_Class()
        {
            var text = File.ReadAllText(Abs(KitAsset));
            foreach (var cls in new[]
                     {
                         UiKit.Root, UiKit.Panel, UiKit.Subtitle, UiKit.Body, UiKit.Button,
                         UiKit.ButtonAlt, UiKit.Badge, UiKit.Card, UiKit.CardImage,
                         UiKit.CardName, UiKit.Focused
                     })
                StringAssert.Contains("." + cls, text);
        }

        [Test]
        public void RuntimeTheme_Tss_Imports_Default_Theme()
        {
            Assert.IsTrue(File.Exists(Abs(ThemeAsset)), $"{ThemeAsset} must exist");
            StringAssert.Contains("unity-theme://default", File.ReadAllText(Abs(ThemeAsset)));
        }

        const string KitCs      = "Assets/Game/Presentation/UI/UiKit.cs";
        const string GalleryCs  = "Assets/Game/Presentation/UI/GalleryContent.cs";

        static string StripComments(string css) => Regex.Replace(css, @"/\*.*?\*/", "", RegexOptions.Singleline);

        static (string root, string rest) SplitRoot(string css)
        {
            var m = Regex.Match(StripComments(css), @":root\s*\{([^}]*)\}");
            Assert.IsTrue(m.Success, "UiKit.uss must have a :root block");
            return (m.Groups[1].Value, StripComments(css).Remove(m.Index, m.Length));
        }

        [Test]
        public void Colours_And_Sizes_Are_Only_In_The_Root_Block()
        {
            var (root, rest) = SplitRoot(File.ReadAllText(Abs(KitAsset)));

            StringAssert.Contains("--npc-", root);
            Assert.That(Regex.Matches(root, @"--npc-[\w-]+\s*:").Count, Is.GreaterThanOrEqualTo(8),
                ":root must name the palette and size values as --npc-* variables");

            Assert.IsFalse(Regex.IsMatch(rest, @"rgba?\(|hsla?\(|#[0-9a-fA-F]{3,8}\b"),
                "no colour literal may appear outside :root");
            Assert.IsFalse(Regex.IsMatch(rest, @"\d\s*(px|%)"),
                "no size literal may appear outside :root");
            Assert.IsTrue(Regex.IsMatch(rest, @"var\(\s*--npc-"), "rules must use var(--npc-...)");

            foreach (Match m in Regex.Matches(root, @"--npc-[\w-]+"))
                Assert.IsTrue(Regex.IsMatch(rest, @"var\(\s*" + m.Value + @"\s*[,)]"),
                    $"{m.Value} is declared but no rule uses it");
        }

        [Test]
        public void UiKit_Cs_Holds_No_Colour_Or_Size_Constants()
        {
            var text = File.ReadAllText(Abs(KitCs));
            Assert.IsFalse(Regex.IsMatch(text, @"\bColor\b|\bconst\s+int\b"),
                "UiKit.cs keeps class names and resource paths only");
            StringAssert.Contains("npc-gallery", text);
            StringAssert.Contains("\"UiKit\"", text);
        }

        [Test]
        public void GalleryContent_Has_No_Inline_Styles()
        {
            Assert.IsFalse(File.ReadAllText(Abs(GalleryCs)).Contains(".style."),
                "GalleryContent must leave colours and sizes to the stylesheet");
        }
    }
}
