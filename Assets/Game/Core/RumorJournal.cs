using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NpcDemo.EngineApi;

namespace NpcDemo.Game
{
    /// <summary>The rumours the player has heard: HEARD_ACCOUNT edges, cards about one event linked together.</summary>
    public sealed class RumorJournal
    {
        public sealed class Card
        {
            public string EventId { get; set; } = string.Empty;
            public string SourceCharacterId { get; set; } = string.Empty;
            public string Account { get; set; } = string.Empty;
            public int DistortionLevel { get; set; }
            public IReadOnlyList<Card> LinkedCards { get; set; } = new List<Card>();
        }

        const int RequestTimeoutSeconds = 10;

        readonly RestTransport _transport;
        readonly string _playerId;
        readonly List<Card> _cards = new List<Card>();

        public IReadOnlyList<Card> Cards => _cards;

        public RumorJournal(RestTransport transport, string playerId)
        {
            _transport = transport;
            _playerId = playerId;
        }

        public async Task RefreshAsync(CancellationToken ct = default)
        {
            var path = "/v1/graph/edges/HEARD_ACCOUNT?src_id=" + Uri.EscapeDataString(_playerId);
            string json;
            try { json = await _transport.SendAsync("GET", path, null, RequestTimeoutSeconds, ct); }
            catch (Exception e) when (e is EngineError || e is OperationCanceledException)
            {
                UnityEngine.Debug.LogWarning($"[RumorJournal] refresh failed: {e.Message}");
                return;
            }

            var fresh = new List<Card>();
            foreach (var token in JArray.Parse(json))
            {
                fresh.Add(new Card
                {
                    EventId = (string?)token["dst_id"] ?? string.Empty,
                    SourceCharacterId = (string?)token["source_character_id"] ?? string.Empty,
                    Account = (string?)token["account"] ?? string.Empty,
                    DistortionLevel = (int?)token["distortion_level"] ?? 0,
                });
            }
            foreach (var card in fresh)
                card.LinkedCards = fresh.Where(o => o != card && o.EventId == card.EventId).ToList();
            _cards.Clear();
            _cards.AddRange(fresh);
        }
    }
}
