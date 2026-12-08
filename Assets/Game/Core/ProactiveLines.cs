using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using NpcDemo.EngineApi;
using NpcDemo.EngineApi.Generated.Model;

namespace NpcDemo.Game
{
    /// <summary>Fetches pending NPC intents after each clock tick, fires <see cref="OnPanelOpen"/> for NPCs
    /// in the current location, and buffers other entries until the player arrives.</summary>
    public sealed class ProactiveLines
    {
        /// <summary>Local-buffer entries older than this many ticks are discarded.</summary>
        public const int MaxQueueAgeTicks = 20;

        readonly RestTransport _transport;
        readonly string _playerId;
        readonly Func<string, string?> _getNpcLocationId;
        readonly List<BufferedIntent> _buffer = new();

        /// <summary>Fires with (npcId, openingLine) when a pending NPC intent is ready to present.</summary>
        public event Action<string, string>? OnPanelOpen;

        /// <summary>Creates a ProactiveLines instance.</summary>
        public ProactiveLines(RestTransport transport, string playerId, Func<string, string?> getNpcLocationId)
        {
            _transport = transport ?? throw new ArgumentNullException(nameof(transport));
            _playerId = playerId ?? throw new ArgumentNullException(nameof(playerId));
            _getNpcLocationId = getNpcLocationId ?? throw new ArgumentNullException(nameof(getNpcLocationId));
        }

        /// <summary>
        /// Fetches the engine pending queue and processes it. Drops buffer entries older than
        /// <see cref="MaxQueueAgeTicks"/>. Fires <see cref="OnPanelOpen"/> for the highest-scoring
        /// pending NPC in <paramref name="currentLocationId"/>; keeps others in the buffer.
        /// </summary>
        public async Task OnClockAdvancedAsync(int currentTickId, string currentLocationId, CancellationToken ct = default)
        {
            var json = await _transport.SendPendingAsync(_playerId, ct);
            var fresh = Deserialize(json);

            foreach (var entry in fresh)
                _buffer.Add(new BufferedIntent(entry, currentTickId));

            _buffer.RemoveAll(bi => currentTickId - bi.ReceivedTick > MaxQueueAgeTicks);

            var match = _buffer
                .Where(bi => _getNpcLocationId(bi.Entry.NpcId) == currentLocationId)
                .OrderByDescending(bi => bi.Entry.Score)
                .FirstOrDefault();

            if (match != null)
            {
                _buffer.Remove(match);
                OnPanelOpen?.Invoke(match.Entry.NpcId, match.Entry.Reason);
            }
        }

        static List<ConversationIntentResponse> Deserialize(string json)
            => JsonConvert.DeserializeObject<List<ConversationIntentResponse>>(json)
               ?? new List<ConversationIntentResponse>();

        sealed class BufferedIntent
        {
            public ConversationIntentResponse Entry { get; }
            public int ReceivedTick { get; }

            public BufferedIntent(ConversationIntentResponse entry, int receivedTick)
            {
                Entry = entry;
                ReceivedTick = receivedTick;
            }
        }
    }
}
