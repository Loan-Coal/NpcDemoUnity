using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using NpcDemo.EngineApi;
using NpcDemo.Game;
using NpcDemo.Presentation;

namespace NpcDemo.Tests.EditMode
{
    /// <summary>
    /// Pins the layer order EngineApi ← Game ← Presentation. The asmdefs already make an upward
    /// reference a compile error; this catches someone "fixing" that error by editing an asmdef.
    /// </summary>
    public class LayerRulesTests
    {
        static string[] ReferencedNames(Type marker) =>
            marker.Assembly.GetReferencedAssemblies().Select(a => a.Name).ToArray();

        [Test]
        public void EngineApi_DoesNotReference_GameOrPresentation()
        {
            var refs = ReferencedNames(typeof(EngineApiAssembly));
            Assert.That(refs, Has.None.EqualTo("NpcDemo.Game"));
            Assert.That(refs, Has.None.EqualTo("NpcDemo.Presentation"));
        }

        [Test]
        public void Game_DoesNotReference_Presentation()
        {
            Assert.That(ReferencedNames(typeof(GameAssembly)), Has.None.EqualTo("NpcDemo.Presentation"));
        }

        [Test]
        public void Runtime_Assemblies_DoNotReference_UnityEditor()
        {
            foreach (var marker in new[] { typeof(EngineApiAssembly), typeof(GameAssembly), typeof(PresentationAssembly) })
            {
                Assert.That(ReferencedNames(marker), Has.None.StartsWith("UnityEditor"), marker.Assembly.GetName().Name);
            }
        }
    }
}
