using NUnit.Framework;
using NpcDemo.EngineApi;

namespace NpcDemo.Tests.EditMode
{
    /// <summary>
    /// Pins <see cref="SafeEnum"/>'s forward-compat contract: network enum strings parse without
    /// throwing, and unknown/null/empty/differently-cased values fall back to <c>Unknown</c>.
    /// </summary>
    public class SafeEnumTests
    {
        /// <summary>A stand-in network enum: declares <c>Unknown</c> as its first/fallback member.</summary>
        enum ExpressionKind { Unknown, Neutral, Happy, Angry }

        [Test]
        public void Unknown_Value_Falls_Back()
        {
            Assert.That(SafeEnum.Parse<ExpressionKind>("elated"), Is.EqualTo(ExpressionKind.Unknown));
        }

        [Test]
        public void Known_Value_Parses()
        {
            Assert.That(SafeEnum.Parse<ExpressionKind>("Happy"), Is.EqualTo(ExpressionKind.Happy));
        }

        [Test]
        public void Null_Falls_Back()
        {
            Assert.That(SafeEnum.Parse<ExpressionKind>(null), Is.EqualTo(ExpressionKind.Unknown));
        }

        [Test]
        public void Empty_Or_Whitespace_Falls_Back()
        {
            Assert.That(SafeEnum.Parse<ExpressionKind>(""), Is.EqualTo(ExpressionKind.Unknown));
            Assert.That(SafeEnum.Parse<ExpressionKind>("   "), Is.EqualTo(ExpressionKind.Unknown));
        }

        [Test]
        public void Differently_Cased_Value_Parses()
        {
            Assert.That(SafeEnum.Parse<ExpressionKind>("hAppY"), Is.EqualTo(ExpressionKind.Happy));
        }
    }
}
