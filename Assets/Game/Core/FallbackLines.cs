using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using NpcDemo.EngineApi;
using UnityEngine;

namespace NpcDemo.Game
{
    /// <summary>Per-NPC canned lines returned when the engine is unreachable, times out, or returns a 503 llm_*
    /// error. Loaded from <see cref="DataPath"/>. No automatic retry; the player may send the message again
    /// (docs/GAME_DESIGN.md §4, task G1.2b).</summary>
    [Serializable]
    public sealed class FallbackLines
    {
        /// <summary>Project-relative path of the authored fallback-line data.</summary>
        public const string DataPath = "Assets/Game/Data/fallback_lines.json";

        /// <summary>The per-NPC entries, in authoring order.</summary>
        public List<Entry> lines = new();

        /// <summary>One NPC's canned fallback line.</summary>
        [Serializable]
        public sealed class Entry
        {
            public string npc_id;
            public string line;
        }

        /// <summary>Reads and parses the fallback-line JSON at <paramref name="path"/> (project-relative).</summary>
        public static FallbackLines Load(string path)
        {
            if (!File.Exists(path))
                throw new FileNotFoundException($"FallbackLines: data file not found at {path}");
            return Parse(File.ReadAllText(path), path);
        }

        /// <summary>Parses <paramref name="json"/>; <paramref name="source"/> names it in error messages.</summary>
        public static FallbackLines Parse(string json, string source)
        {
            FallbackLines data;
            try { data = JsonUtility.FromJson<FallbackLines>(json); }
            catch (ArgumentException e)
            {
                throw new InvalidOperationException($"FallbackLines: {source} is not valid JSON: {e.Message}", e);
            }
            if (data?.lines == null || data.lines.Count == 0)
                throw new InvalidOperationException($"FallbackLines: {source} declares no lines");
            return data;
        }

        /// <summary>Returns the canned line for <paramref name="npcId"/>; throws when none is authored.</summary>
        public string GetLine(string npcId)
        {
            var entry = lines.Find(e => e.npc_id == npcId);
            if (entry == null)
                throw new KeyNotFoundException($"FallbackLines: no fallback for npc '{npcId}'");
            return entry.line;
        }

        /// <summary>
        /// Sends a dialogue request via <paramref name="transport"/>. Returns the engine response on success.
        /// On network failure (timeout, engine-down) or a 503 response with an <c>llm_*</c> error code,
        /// returns the NPC's canned line instead. Any other engine error propagates.
        /// </summary>
        public async Task<string> SendDialogueWithFallbackAsync(
            RestTransport transport, string npcId, string requestJson, CancellationToken ct = default)
        {
            try
            {
                return await transport.SendDialogueAsync(requestJson, ct);
            }
            catch (EngineError ex) when (ex.Status == 503 && ex.Code.StartsWith("llm_", StringComparison.Ordinal))
            {
                return GetLine(npcId);
            }
            catch (EngineError)
            {
                throw;
            }
            catch (Exception)
            {
                return GetLine(npcId);
            }
        }
    }
}
