using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NpcDemo.EngineApi;

namespace NpcDemo.Game
{
    /// <summary>The player's quests, kept through POST /v1/action accept_quest and complete_quest.</summary>
    public sealed class QuestLog
    {
        /// <summary>One quest as the engine's definition describes it.</summary>
        public sealed class Entry
        {
            public string QuestId { get; set; } = string.Empty;
            public string Title { get; set; } = string.Empty;
            public string Status { get; set; } = string.Empty;
            public IReadOnlyList<string> ChoiceIds { get; set; } = Array.Empty<string>();
            public string? ChosenChoiceId { get; set; }
            public int? CurrencyReward { get; set; }
        }

        public event Action? OnQuestAccepted;

        const int RequestTimeoutSeconds = 10;
        const string AcceptType = "accept_quest";
        const string CompleteType = "complete_quest";
        const string AcceptedStatus = "accepted";

        readonly RestTransport _transport;
        readonly string _playerId;
        readonly List<Entry> _active = new List<Entry>();
        readonly List<Entry> _completed = new List<Entry>();
        readonly List<string> _nextQuestIds = new List<string>();
        readonly Dictionary<string, string> _pendingActionIds = new Dictionary<string, string>();

        public IReadOnlyList<Entry> Active => _active;
        public IReadOnlyList<Entry> Completed => _completed;
        public IReadOnlyList<string> NextQuestIds => _nextQuestIds;

        public QuestLog(RestTransport transport, string playerId)
        {
            _transport = transport;
            _playerId = playerId;
        }

        public Task<bool> AcceptAsync(string questId, CancellationToken ct = default)
            => SendActionAsync(AcceptType, questId, null, ct);

        public Task<bool> CompleteAsync(string questId, string? choiceId = null, CancellationToken ct = default)
            => SendActionAsync(CompleteType, questId, choiceId, ct);

        public async Task RefreshAsync(CancellationToken ct = default)
        {
            var path = "/v1/player/" + Uri.EscapeDataString(_playerId) + "/quests";
            string json;
            try { json = await _transport.SendAsync("GET", path, null, RequestTimeoutSeconds, ct); }
            catch (Exception e) when (e is EngineError || e is OperationCanceledException) { return; }

            _active.Clear();
            _completed.Clear();
            foreach (var token in JArray.Parse(json))
            {
                var entry = ParseEntry((JObject)token);
                (entry.Status == AcceptedStatus ? _active : _completed).Add(entry);
            }
        }

        async Task<bool> SendActionAsync(string type, string questId, string? choiceId, CancellationToken ct)
        {
            var intent = type + "|" + questId + "|" + choiceId;
            if (!_pendingActionIds.TryGetValue(intent, out var actionId))
            {
                actionId = Guid.NewGuid().ToString();
                _pendingActionIds[intent] = actionId;
            }

            var action = new JObject { ["type"] = type, ["quest_id"] = questId };
            if (choiceId != null) action["choice_id"] = choiceId;
            var body = new JObject { ["action_id"] = actionId, ["player_id"] = _playerId, ["action"] = action };

            string json;
            try { json = await _transport.SendAsync("POST", "/v1/action", body.ToString(Formatting.None), RequestTimeoutSeconds, ct); }
            catch (Exception e) when (e is EngineError || e is OperationCanceledException) { return false; }

            _pendingActionIds.Remove(intent);
            Apply(JObject.Parse(json));
            if (type == AcceptType) OnQuestAccepted?.Invoke();
            return true;
        }

        void Apply(JObject data)
        {
            if (!(data["quest"] is JObject quest)) return;
            var entry = ParseEntry(quest);
            _active.RemoveAll(q => q.QuestId == entry.QuestId);
            _completed.RemoveAll(q => q.QuestId == entry.QuestId);
            (entry.Status == AcceptedStatus ? _active : _completed).Add(entry);

            _nextQuestIds.Clear();
            if (data["next_quest_ids"] is JArray next)
                _nextQuestIds.AddRange(next.Select(t => (string)t!));
        }

        static Entry ParseEntry(JObject quest) => new Entry
        {
            QuestId = (string?)quest["quest_id"] ?? string.Empty,
            Title = (string?)quest["title"] ?? string.Empty,
            Status = (string?)quest["status"] ?? string.Empty,
            ChoiceIds = ((quest["choice_ids"] as JArray) ?? new JArray()).Select(t => (string)t!).ToList(),
            ChosenChoiceId = (string?)quest["chosen_choice_id"],
            CurrencyReward = (int?)quest["currency_reward"],
        };
    }
}
