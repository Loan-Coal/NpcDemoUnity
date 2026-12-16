using System;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NpcDemo.EngineApi;
using NpcDemo.EngineApi.Generated.Model;
using UnityEngine;

namespace NpcDemo.Presentation
{
    /// <summary>Fetches and exposes the NPC→player relationship from the engine.
    /// Call <see cref="RefreshAsync"/> when the dialogue panel opens and after each reply.</summary>
    public sealed class RelationshipMeter : MonoBehaviour
    {
        public event System.Action? OnTrustGained;

        /// <summary>Timeout used for the relationship endpoint.</summary>
        public const int RelationshipTimeoutSeconds = 10;

        /// <summary>Trust score from the engine; valid only when <see cref="HasData"/> is true.</summary>
        public int Trust { get; private set; }

        /// <summary>Fear score from the engine; valid only when <see cref="HasData"/> is true.</summary>
        public int Fear { get; private set; }

        /// <summary>Affection score from the engine; valid only when <see cref="HasData"/> is true.</summary>
        public int Affection { get; private set; }

        /// <summary>Named standing band from the engine; valid only when <see cref="HasData"/> is true.</summary>
        public Standing Standing { get; private set; }

        /// <summary>True after the first successful <see cref="RefreshAsync"/> call.</summary>
        public bool HasData { get; private set; }

        /// <summary>Fetches the current relationship for <paramref name="npcId"/> and updates all properties.</summary>
        public async Task RefreshAsync(RestTransport transport, string npcId, string playerId,
            CancellationToken ct = default)
        {
            if (transport == null) throw new ArgumentNullException(nameof(transport));
            if (string.IsNullOrEmpty(npcId)) throw new ArgumentException("npcId must not be empty", nameof(npcId));
            if (string.IsNullOrEmpty(playerId)) throw new ArgumentException("playerId must not be empty", nameof(playerId));

            var json = await transport.SendAsync(
                "GET", $"/v1/npc/{npcId}/relationship/{playerId}", null, RelationshipTimeoutSeconds, ct);
            Apply(json);
        }

        void Apply(string dataJson)
        {
            var root = JObject.Parse(dataJson);
            var previousTrust = Trust;
            Trust = root["trust"]?.Value<int>() ?? 0;
            Fear = root["fear"]?.Value<int>() ?? 0;
            Affection = root["affection"]?.Value<int>() ?? 0;
            var standingStr = root["standing"]?.Value<string>() ?? string.Empty;
            Standing = Enum.TryParse<Standing>(standingStr, ignoreCase: true, out var st)
                ? st : Standing.NEUTRAL;
            HasData = true;
            if (Trust > previousTrust) OnTrustGained?.Invoke();
        }
    }
}
