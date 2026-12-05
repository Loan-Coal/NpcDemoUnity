using System.IO;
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
    }
}
