using System.IO;
using NUnit.Framework;

namespace NpcDemo.Tests.EditMode
{
    /// <summary>D-022: .blend sources live in ArtSource/&lt;Kind&gt;/&lt;id&gt;/, never under Assets/.</summary>
    public class NoBlendInAssetsTests
    {
        [Test]
        public void No_Blend_File_Lives_Under_Assets()
        {
            var blends = Directory.GetFiles("Assets", "*.blend", SearchOption.AllDirectories);

            Assert.That(blends, Is.Empty, "blend sources belong in ArtSource/<Kind>/<id>/ (D-022)");
        }
    }
}
