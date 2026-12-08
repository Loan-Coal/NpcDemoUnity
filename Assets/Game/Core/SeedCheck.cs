using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NpcDemo.EngineApi;

namespace NpcDemo.Game
{
    /// <summary>Validates every seed npc_id against the body map at startup.</summary>
    public sealed class SeedCheck
    {
        const int TimeoutSeconds = 30;

        readonly RestTransport _transport;
        readonly int _pageSize;

        /// <summary>Creates a SeedCheck that uses <paramref name="transport"/> to list characters.</summary>
        public SeedCheck(RestTransport transport, int pageSize = 50)
        {
            _transport = transport;
            _pageSize = pageSize;
        }

        /// <summary>
        /// Fetches the character list from the engine and validates against npcBodies.
        /// Returns null on success; a human-readable error string listing missing and unmapped ids on failure.
        /// </summary>
        public async Task<string?> RunAsync(
            IReadOnlyDictionary<string, string> npcBodies, CancellationToken ct = default)
        {
            var engineIds = await FetchAllNpcIdsAsync(ct);

            var missing = engineIds.Where(id => !npcBodies.ContainsKey(id)).OrderBy(x => x).ToList();
            var unmapped = npcBodies.Keys.Where(id => !engineIds.Contains(id)).OrderBy(x => x).ToList();

            if (missing.Count == 0 && unmapped.Count == 0) return null;

            var sb = new StringBuilder("SeedCheck failed.");
            if (missing.Count > 0)
                sb.Append($" Not in map: {string.Join(", ", missing)}.");
            if (unmapped.Count > 0)
                sb.Append($" Not in engine: {string.Join(", ", unmapped)}.");
            return sb.ToString();
        }

        async Task<HashSet<string>> FetchAllNpcIdsAsync(CancellationToken ct)
        {
            var result = new HashSet<string>();
            var offset = 0;

            while (true)
            {
                var path = $"/v1/graph/nodes/character?limit={_pageSize}&offset={offset}";
                var json = await _transport.SendAsync("GET", path, null, TimeoutSeconds, ct);
                var page = JArray.Parse(json);

                foreach (JObject node in page)
                {
                    var id = (string?)node["id"];
                    var isPlayer = (bool?)node["is_player"] ?? false;
                    if (!isPlayer && id != null)
                        result.Add(id);
                }

                if (page.Count < _pageSize) break;
                offset += _pageSize;
            }

            return result;
        }
    }
}
