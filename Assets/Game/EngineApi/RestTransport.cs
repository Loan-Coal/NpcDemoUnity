using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace NpcDemo.EngineApi
{
    /// <summary>
    /// Adds Bearer auth, calls IHttpSender, unwraps the OkEnvelope and returns the data JSON string.
    /// Throws EngineError on any API error or unexpected response shape.
    /// </summary>
    public sealed class RestTransport
    {
        readonly EngineConfig _config;
        readonly IHttpSender _sender;

        public RestTransport(EngineConfig config, IHttpSender sender)
        {
            _config = config;
            _sender = sender;
        }

        /// <summary>
        /// Sends a request with the Bearer header and unwraps the OkEnvelope.
        /// Returns the JSON string of the "data" field on success; throws EngineError on failure.
        /// </summary>
        public async Task<string> SendAsync(
            string method, string path, string? jsonBody, int timeoutSeconds,
            CancellationToken ct = default)
        {
            var url = _config.BaseUrl.TrimEnd('/') + path;
            var headers = BuildHeaders();
            var (status, body) = await _sender.SendAsync(method, url, jsonBody, headers, timeoutSeconds, ct);
            return Unwrap(status, body);
        }

        /// <summary>POST /v1/dialogue with the dialogue timeout from config.</summary>
        public Task<string> SendDialogueAsync(string jsonBody, CancellationToken ct = default)
            => SendAsync("POST", "/v1/dialogue", jsonBody, _config.DialogueTimeoutSeconds, ct);

        /// <summary>GET /health with the health timeout from config.</summary>
        public Task<string> SendHealthAsync(CancellationToken ct = default)
            => SendAsync("GET", "/health", null, _config.HealthTimeoutSeconds, ct);

        /// <summary>GET /v1/dialogue/pending for <paramref name="playerId"/>; returns the data JSON array string.</summary>
        public Task<string> SendPendingAsync(string playerId, CancellationToken ct = default)
            => SendAsync("GET", "/v1/dialogue/pending?player_id=" + Uri.EscapeDataString(playerId),
                null, _config.ClockTimeoutSeconds, ct);

        /// <summary>POST /v1/clock/advance with delta_ticks=1; returns the tick_id from the response.</summary>
        public async Task<int> SendClockAdvanceAsync(CancellationToken ct = default)
        {
            const string body = "{\"delta_ticks\":1}";
            var json = await SendAsync("POST", "/v1/clock/advance", body, _config.ClockTimeoutSeconds, ct);
            var root = JObject.Parse(json);
            return (int)root["clock"]!["tick_id"]!;
        }

        IReadOnlyDictionary<string, string> BuildHeaders() =>
            new Dictionary<string, string>
            {
                ["Authorization"] = $"Bearer {_config.ApiKey}"
            };

        static string Unwrap(int status, string body)
        {
            var root = JObject.Parse(body);

            if (root.ContainsKey("success"))
                return root["data"]!.ToString(Formatting.None);

            if (root.TryGetValue("error", out var errorToken))
            {
                var err = (JObject)errorToken;
                var code = (string?)err["code"] ?? "unknown";
                var message = (string?)err["message"] ?? string.Empty;
                throw new EngineError(status, code, message);
            }

            throw new EngineError(status, "unexpected_response_shape", body);
        }
    }
}
