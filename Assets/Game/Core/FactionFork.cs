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
    /// <summary>The Aldric-or-Lira fork and Aldric's trade, over POST /v1/action. Prices are the engine's quotes.</summary>
    public sealed class FactionFork
    {
        public const string QuestId = "aldric_deliver_quest";
        public const string TraderId = "aldric_merchant";

        public sealed class Offer
        {
            public string ItemId { get; set; } = string.Empty;
            public string Name { get; set; } = string.Empty;
            public int Price { get; set; }
        }

        public event Action? OnChoiceConfirmed;

        const int RequestTimeoutSeconds = 10;
        const string AldricChoice = "aldric";
        const string LiraChoice = "lira";

        readonly RestTransport _transport;
        readonly string _playerId;
        readonly List<string> _nextQuestIds = new List<string>();
        readonly List<Offer> _forSale = new List<Offer>();
        readonly List<Offer> _wouldBuy = new List<Offer>();
        string? _pendingChoiceActionId;
        string? _pendingChoiceId;
        bool _choosing;
        bool _traded;

        public string? ChosenChoiceId { get; private set; }
        public bool IsFinal => ChosenChoiceId != null;
        public IReadOnlyList<string> NextQuestIds => _nextQuestIds;
        public IReadOnlyList<Offer> ForSale => _forSale;
        public IReadOnlyList<Offer> WouldBuy => _wouldBuy;
        public int? PlayerBalance { get; private set; }
        public int? NpcBalance { get; private set; }
        public string? LastErrorCode { get; private set; }

        public FactionFork(RestTransport transport, string playerId)
        {
            _transport = transport;
            _playerId = playerId;
        }

        public async Task<bool> ChooseAsync(string choiceId, CancellationToken ct = default)
        {
            if (IsFinal || _choosing || (choiceId != AldricChoice && choiceId != LiraChoice)) return false;
            _choosing = true;
            try
            {
                if (_pendingChoiceId != choiceId || _pendingChoiceActionId == null)
                {
                    _pendingChoiceId = choiceId;
                    _pendingChoiceActionId = Guid.NewGuid().ToString();
                }

                var action = new JObject { ["type"] = "complete_quest", ["quest_id"] = QuestId, ["choice_id"] = choiceId };
                OnChoiceConfirmed?.Invoke();
                var json = await PostAsync(_pendingChoiceActionId, action, ct);
                if (json == null) return false;

                var data = JObject.Parse(json);
                ChosenChoiceId = (string?)data["quest"]?["chosen_choice_id"] ?? choiceId;
                _nextQuestIds.Clear();
                if (data["next_quest_ids"] is JArray next)
                    _nextQuestIds.AddRange(next.Select(t => (string)t!));
                _pendingChoiceActionId = null;
                _pendingChoiceId = null;
                return true;
            }
            finally { _choosing = false; }
        }

        public async Task<bool> RefreshTradeAsync(CancellationToken ct = default)
        {
            var path = "/v1/npc/" + TraderId + "/trade/" + Uri.EscapeDataString(_playerId);
            string json;
            try { json = await _transport.SendAsync("GET", path, null, RequestTimeoutSeconds, ct); }
            catch (Exception e) when (e is EngineError || e is OperationCanceledException)
            {
                LastErrorCode = (e as EngineError)?.Code;
                return false;
            }

            var data = JObject.Parse(json);
            Fill(_forSale, data["for_sale"]);
            Fill(_wouldBuy, data["would_buy"]);
            _traded = true;
            LastErrorCode = null;
            return true;
        }

        public Task<bool> BuyAsync(string itemId, CancellationToken ct = default) => TradeAsync("buy", _forSale, itemId, ct);

        public Task<bool> SellAsync(string itemId, CancellationToken ct = default) => TradeAsync("sell", _wouldBuy, itemId, ct);

        async Task<bool> TradeAsync(string type, List<Offer> quotes, string itemId, CancellationToken ct)
        {
            var offer = _traded ? quotes.FirstOrDefault(o => o.ItemId == itemId) : null;
            if (offer == null) return false;

            var action = new JObject { ["type"] = type, ["npc_id"] = TraderId, ["item_id"] = itemId, ["price"] = offer.Price };
            var json = await PostAsync(Guid.NewGuid().ToString(), action, ct);
            if (json == null) return false;

            var balances = JObject.Parse(json)["balances"];
            PlayerBalance = (int?)balances?["player"];
            NpcBalance = (int?)balances?["npc"];
            return true;
        }

        async Task<string?> PostAsync(string actionId, JObject action, CancellationToken ct)
        {
            var body = new JObject { ["action_id"] = actionId, ["player_id"] = _playerId, ["action"] = action };
            try
            {
                var json = await _transport.SendAsync("POST", "/v1/action", body.ToString(Formatting.None), RequestTimeoutSeconds, ct);
                LastErrorCode = null;
                return json;
            }
            catch (Exception e) when (e is EngineError || e is OperationCanceledException)
            {
                LastErrorCode = (e as EngineError)?.Code;
                return null;
            }
        }

        static void Fill(List<Offer> target, JToken? items)
        {
            target.Clear();
            if (!(items is JArray array)) return;
            foreach (var t in array)
                target.Add(new Offer
                {
                    ItemId = (string?)t["item_id"] ?? string.Empty,
                    Name = (string?)t["name"] ?? string.Empty,
                    Price = (int?)t["price"] ?? 0,
                });
        }
    }
}
