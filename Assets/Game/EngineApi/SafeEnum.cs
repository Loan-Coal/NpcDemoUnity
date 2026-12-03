using System;

namespace NpcDemo.EngineApi
{
    /// <summary>
    /// Parses network enum strings without ever throwing: an unknown, null, empty, whitespace or
    /// differently-cased value falls back to the enum's declared <c>Unknown</c> member
    /// (ENGINE_CONTRACT §3.2/§7, forward-compat — log and fall back, never hard-fail). The target
    /// enum must declare a member named <c>Unknown</c>.
    /// </summary>
    public static class SafeEnum
    {
        /// <summary>The name every safe enum must declare as its fallback member.</summary>
        public const string FallbackName = "Unknown";

        /// <summary>
        /// Returns the <typeparamref name="TEnum"/> member whose name case-insensitively equals
        /// <paramref name="value"/>, or the enum's <c>Unknown</c> member when the value is null,
        /// empty, whitespace or unrecognized. Never throws on bad input.
        /// </summary>
        public static TEnum Parse<TEnum>(string value) where TEnum : struct, Enum
        {
            if (!string.IsNullOrWhiteSpace(value) &&
                Enum.TryParse<TEnum>(value, ignoreCase: true, out var parsed) &&
                Enum.IsDefined(typeof(TEnum), parsed))
            {
                return parsed;
            }

            return Fallback<TEnum>();
        }

        static TEnum Fallback<TEnum>() where TEnum : struct, Enum
        {
            if (Enum.TryParse<TEnum>(FallbackName, out var unknown))
            {
                return unknown;
            }

            throw new InvalidOperationException(
                $"Enum {typeof(TEnum).Name} must declare a '{FallbackName}' member to use SafeEnum.");
        }
    }
}
