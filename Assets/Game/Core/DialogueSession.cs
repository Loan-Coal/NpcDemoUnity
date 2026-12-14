using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NpcDemo.EngineApi;

namespace NpcDemo.Game
{
    /// <summary>Manages one NPC dialogue turn sequence: request/reply, session continuity, word-split
    /// reveal, and fallback when the engine is unavailable or times out.</summary>
    public sealed class DialogueSession
    {
        /// <summary>Maximum player input length in characters.</summary>
        public const int MaxInputChars = 1000;

        const int MaxHistoryExchanges = 4;

        readonly RestTransport _transport;
        readonly FallbackLines _fallback;
        readonly string _playerId;
        readonly List<Exchange> _history = new();

        /// <summary>The NPC this session is talking to.</summary>
        public string NpcId { get; }

        /// <summary>True while awaiting an engine reply.</summary>
        public bool IsWaiting { get; private set; }

        /// <summary>Session id from the last engine reply; sent back with subsequent turns.</summary>
        public string? SessionId { get; private set; }

        /// <summary>Memory node ids recalled in the last reply; empty when none were recalled.</summary>
        public IReadOnlyList<string> MemoriesRecalled { get; private set; } = Array.Empty<string>();

        /// <summary>The emotion label of the last reply; null when the reply carried none.</summary>
        public string? LastEmotion { get; private set; }

        /// <summary>True when the last reply used the canned fallback line instead of the engine.</summary>
        public bool LastReplyWasFallback { get; private set; }

        /// <summary>Words of the last NPC reply in order, for the reveal animation.</summary>
        public string[] LastReplyWords { get; private set; } = Array.Empty<string>();

        /// <summary>The last four player/NPC exchange pairs, oldest first.</summary>
        public IReadOnlyList<Exchange> History => _history;

        /// <summary>Creates a session for <paramref name="npcId"/> using the given transport and fallback data.</summary>
        public DialogueSession(string npcId, RestTransport transport, FallbackLines fallback, string playerId)
        {
            NpcId = npcId ?? throw new ArgumentNullException(nameof(npcId));
            _transport = transport ?? throw new ArgumentNullException(nameof(transport));
            _fallback = fallback ?? throw new ArgumentNullException(nameof(fallback));
            _playerId = playerId ?? throw new ArgumentNullException(nameof(playerId));
        }

        /// <summary>Returns null when input is acceptable; a human-readable error string otherwise.</summary>
        public static string? ValidateInput(string message)
        {
            if (string.IsNullOrEmpty(message)) return "Message must not be empty.";
            if (message.Length > MaxInputChars) return $"Message must be at most {MaxInputChars} characters.";
            return null;
        }

        /// <summary>
        /// Sends <paramref name="playerMessage"/> to the NPC and updates session state.
        /// Sets <see cref="IsWaiting"/> during the round-trip. On timeout or engine unavailability
        /// the canned fallback line fills <see cref="LastReplyWords"/> and
        /// <see cref="LastReplyWasFallback"/> is set to true.
        /// </summary>
        public async Task SendAsync(string playerMessage, CancellationToken ct = default)
        {
            IsWaiting = true;
            LastReplyWasFallback = false;
            MemoriesRecalled = Array.Empty<string>();
            LastEmotion = null;
            try
            {
                var requestJson = BuildRequestJson(playerMessage);
                var resultJson = await _fallback.SendDialogueWithFallbackAsync(
                    _transport, NpcId, requestJson, ct);
                ProcessResult(playerMessage, resultJson);
            }
            finally
            {
                IsWaiting = false;
            }
        }

        string BuildRequestJson(string playerMessage)
        {
            var obj = new JObject
            {
                ["npc_id"] = NpcId,
                ["player_id"] = _playerId,
                ["player_message"] = playerMessage
            };
            if (SessionId != null) obj["session_id"] = SessionId;
            return obj.ToString(Newtonsoft.Json.Formatting.None);
        }

        void ProcessResult(string playerMessage, string resultJson)
        {
            string npcReply;
            if (TryParseResponse(resultJson, out var sid, out var memories, out var text, out var emotion))
            {
                LastEmotion = emotion;
                SessionId = sid;
                MemoriesRecalled = memories;
                npcReply = text;
            }
            else
            {
                npcReply = resultJson;
                LastReplyWasFallback = true;
            }
            LastReplyWords = npcReply.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            _history.Add(new Exchange(playerMessage, npcReply));
            while (_history.Count > MaxHistoryExchanges)
                _history.RemoveAt(0);
        }

        static bool TryParseResponse(
            string json,
            out string? sessionId,
            out IReadOnlyList<string> memoriesRecalled,
            out string npcResponse,
            out string? emotion)
        {
            emotion = null;
            sessionId = null;
            memoriesRecalled = Array.Empty<string>();
            npcResponse = string.Empty;
            try
            {
                var obj = JObject.Parse(json);
                var text = (string?)obj["npc_response"];
                if (text == null) return false;
                npcResponse = text;
                sessionId = (string?)obj["session_id"];
                var emotionToken = obj["emotion"];
                emotion = emotionToken?.Type == JTokenType.String ? (string?)emotionToken : null;
                var arr = obj["memories_recalled"] as JArray;
                if (arr != null)
                    memoriesRecalled = arr.Values<string>()
                        .Where(s => s != null).Select(s => s!).ToList();
                return true;
            }
            catch
            {
                return false;
            }
        }
    }

    /// <summary>One player/NPC exchange turn in <see cref="DialogueSession.History"/>.</summary>
    public sealed class Exchange
    {
        /// <summary>The player's input text.</summary>
        public string PlayerMessage { get; }

        /// <summary>The NPC's reply text.</summary>
        public string NpcReply { get; }

        /// <summary>Creates an exchange pair.</summary>
        public Exchange(string playerMessage, string npcReply)
        {
            PlayerMessage = playerMessage;
            NpcReply = npcReply;
        }
    }
}
