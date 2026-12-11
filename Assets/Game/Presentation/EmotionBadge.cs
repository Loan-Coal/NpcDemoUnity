using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NpcDemo.EngineApi;
using UnityEngine;

namespace NpcDemo.Presentation
{
    /// <summary>Fetches and shows the NPC's current emotion label. Call <see cref="OpenAsync"/> when
    /// the dialogue panel opens, then <see cref="ApplyDialogueEmotion"/> after each reply.</summary>
    public sealed class EmotionBadge : MonoBehaviour
    {
        /// <summary>Timeout used for the emotion endpoint.</summary>
        public const int EmotionTimeoutSeconds = 10;

        /// <summary>Fallback label for unknown or unrecognized emotions.</summary>
        public const string Neutral = "neutral";

        static readonly HashSet<string> _knownLabels = new(System.StringComparer.OrdinalIgnoreCase)
        {
            "neutral", "agitated", "happy", "sad", "angry", "calm",
            "scared", "surprised", "content", "fearful"
        };

        public static IReadOnlyCollection<string> KnownLabels => _knownLabels;

        /// <summary>Current emotion label; "neutral" before the first successful open.</summary>
        public string Label { get; private set; } = Neutral;

        /// <summary>True after the first successful <see cref="OpenAsync"/> call.</summary>
        public bool HasData { get; private set; }

        /// <summary>Fetches the current emotion for <paramref name="npcId"/> and sets <see cref="Label"/>.</summary>
        public async Task OpenAsync(RestTransport transport, string npcId, CancellationToken ct = default)
        {
            var json = await transport.SendAsync("GET", $"/v1/npc/{npcId}/emotion", null, EmotionTimeoutSeconds, ct);
            var root = JObject.Parse(json);
            Label = Resolve(root["label"]?.Value<string>());
            HasData = true;
        }

        /// <summary>Updates <see cref="Label"/> from a dialogue reply; a null emotion leaves it unchanged.</summary>
        public void ApplyDialogueEmotion(string? emotion)
        {
            if (emotion == null) return;
            Label = Resolve(emotion);
        }

        static string Resolve(string? raw) =>
            !string.IsNullOrWhiteSpace(raw) && _knownLabels.Contains(raw)
                ? raw.ToLowerInvariant()
                : Neutral;
    }
}
