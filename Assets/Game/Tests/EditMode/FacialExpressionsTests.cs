using System;
using NpcDemo.Game;
using NUnit.Framework;

namespace NpcDemo.Tests.EditMode
{
    /// <summary>G7.3a: the authored smile is data, parsed strictly (a bad file or weight fails loudly).</summary>
    public class FacialExpressionsTests
    {
        const string Valid = "{\"expressions\":[{\"name\":\"grin\",\"shapes\":[{\"shape\":\"mouthSmileLeft\",\"weight\":0.5}]}]}";

        [Test]
        public void Authored_Smile_Has_Mouth_Cheek_And_Eye_Shapes_Within_Range()
        {
            var smile = FacialExpressions.Load(FacialExpressions.DataPath).Get(FacialExpressions.Smile);
            foreach (var side in new[] { "Left", "Right" })
                foreach (var prefix in new[] { "mouthSmile", "cheekSquint", "eyeSquint" })
                {
                    var s = smile.shapes.Find(x => x.shape == prefix + side);
                    Assert.That(s, Is.Not.Null, prefix + side);
                    Assert.That(s.weight, Is.InRange(0.05f, 1f), prefix + side);
                }
        }

        [Test]
        public void Parse_Reads_Named_Expression()
        {
            var e = FacialExpressions.Parse(Valid, "test").Get("grin");
            Assert.That(e.shapes.Count, Is.EqualTo(1));
            Assert.That(e.shapes[0].weight, Is.EqualTo(0.5f));
        }

        [Test]
        public void Malformed_Json_Fails_With_Source_In_Message()
        {
            var ex = Assert.Throws<InvalidOperationException>(() => FacialExpressions.Parse("{not json", "bad.json"));
            StringAssert.Contains("bad.json", ex.Message);
        }

        [Test]
        public void Empty_File_Fails()
        {
            Assert.Throws<InvalidOperationException>(() => FacialExpressions.Parse("{\"expressions\":[]}", "empty.json"));
        }

        [TestCase("1.5")]
        [TestCase("-0.1")]
        public void Out_Of_Range_Weight_Fails_Naming_The_Shape(string w)
        {
            var json = Valid.Replace("0.5", w);
            var ex = Assert.Throws<InvalidOperationException>(() => FacialExpressions.Parse(json, "w.json"));
            StringAssert.Contains("mouthSmileLeft", ex.Message);
        }

        [Test]
        public void Missing_Shape_Name_Fails()
        {
            var json = Valid.Replace("mouthSmileLeft", "");
            Assert.Throws<InvalidOperationException>(() => FacialExpressions.Parse(json, "n.json"));
        }

        [Test]
        public void Unknown_Expression_Fails_Listing_Known_Ones()
        {
            var ex = Assert.Throws<InvalidOperationException>(() => FacialExpressions.Parse(Valid, "t").Get("nope"));
            StringAssert.Contains("grin", ex.Message);
        }

        [Test]
        public void Missing_File_Fails()
        {
            Assert.Throws<System.IO.FileNotFoundException>(() => FacialExpressions.Load("Assets/Game/Data/none.json"));
        }
    }
}
