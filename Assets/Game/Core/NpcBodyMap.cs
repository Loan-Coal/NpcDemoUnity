using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace NpcDemo.Game
{
    /// <summary>Loaded npc_bodies.json: maps every seed npc_id to a body id and world placement.</summary>
    public sealed class NpcBodyMap
    {
        public const string DataPath = "Assets/Game/Data/npc_bodies.json";
        public const string OffScreen = "OffScreen";

        /// <summary>One NPC entry: body id and optional world placement.</summary>
        public sealed class Entry
        {
            /// <summary>Seed npc_id (e.g. <c>mira_innkeeper</c>).</summary>
            public string NpcId { get; }
            /// <summary>Prefab body id or <c>OffScreen</c>.</summary>
            public string BodyId { get; }
            /// <summary>Layout location id; empty for OffScreen entries.</summary>
            public string LocationId { get; }
            /// <summary>World-space spawn position; zero for OffScreen entries.</summary>
            public Vector3 Position { get; }
            /// <summary>True when this NPC has a physical body in the world.</summary>
            public bool IsPlaced => BodyId != OffScreen;

            internal Entry(string npcId, string bodyId, string locationId, Vector3 position)
            {
                NpcId = npcId;
                BodyId = bodyId;
                LocationId = locationId;
                Position = position;
            }
        }

        readonly IReadOnlyList<Entry> _entries;

        /// <summary>All NPC entries in authoring order.</summary>
        public IReadOnlyList<Entry> Entries => _entries;

        /// <summary>npc_id → body_id or <c>OffScreen</c>; suitable for <see cref="SeedCheck"/>.</summary>
        public IReadOnlyDictionary<string, string> BodyIds { get; }

        NpcBodyMap(List<Entry> entries)
        {
            _entries = entries;
            var dict = new Dictionary<string, string>(entries.Count);
            foreach (var e in entries)
                dict[e.NpcId] = e.BodyId;
            BodyIds = dict;
        }

        /// <summary>Loads and validates npc_bodies.json at <paramref name="path"/>.</summary>
        public static NpcBodyMap Load(string path = DataPath)
        {
            if (!File.Exists(path))
                throw new FileNotFoundException($"NpcBodyMap: file not found at {path}");
            var raw = JsonUtility.FromJson<RawData>(File.ReadAllText(path));
            if (raw?.entries == null || raw.entries.Length == 0)
                throw new InvalidOperationException($"NpcBodyMap: {path} declares no entries");
            var list = new List<Entry>(raw.entries.Length);
            foreach (var e in raw.entries)
            {
                if (string.IsNullOrEmpty(e.npcId))
                    throw new InvalidOperationException($"NpcBodyMap: entry with empty npcId in {path}");
                if (string.IsNullOrEmpty(e.bodyId))
                    throw new InvalidOperationException($"NpcBodyMap: {e.npcId} has empty bodyId in {path}");
                list.Add(new Entry(e.npcId, e.bodyId, e.locationId ?? string.Empty, e.position));
            }
            return new NpcBodyMap(list);
        }

        [Serializable]
        sealed class RawData
        {
            public RawEntry[] entries;
        }

        [Serializable]
        sealed class RawEntry
        {
            public string npcId;
            public string bodyId;
            public string locationId;
            public Vector3 position;
        }
    }
}
