using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace NpcDemo.Editor.SceneBuild
{
    /// <summary>One material slot of an asset's materials.json: texture paths (asset-relative) and scalars.</summary>
    public sealed class SlotSpec
    {
        public const string Base = "base";
        public const string Normal = "normal";
        public const string Roughness = "roughness";
        public const string Arm = "arm";
        public const string Alpha = "alpha";

        public string Name { get; }
        public IReadOnlyDictionary<string, string> Maps { get; }
        public Color BaseColor { get; }
        public float RoughnessScalar { get; }
        public float MetallicScalar { get; }
        public float Transmission { get; }
        public float AlphaScalar { get; }

        public SlotSpec(string name, IReadOnlyDictionary<string, string> maps, Color baseColor,
                        float roughness, float metallic, float transmission, float alpha)
        {
            Name = name;
            Maps = maps;
            BaseColor = baseColor;
            RoughnessScalar = roughness;
            MetallicScalar = metallic;
            Transmission = transmission;
            AlphaScalar = alpha;
        }

        public bool Has(string kind) => Maps.ContainsKey(kind);
        public string Map(string kind) => Maps.TryGetValue(kind, out var p) ? p : null;
    }

    /// <summary>The parsed materials.json of one asset folder (written by AssetLab's promote step).</summary>
    public sealed class MaterialsManifest
    {
        public const string FileName = "materials.json";
        const int SupportedVersion = 1;

        public string Directory { get; }
        public IReadOnlyList<SlotSpec> Slots { get; }

        MaterialsManifest(string directory, IReadOnlyList<SlotSpec> slots)
        {
            Directory = directory;
            Slots = slots;
        }

        public SlotSpec Find(string slotName) => Slots.FirstOrDefault(s => s.Name == slotName);

        /// <summary>Loads <paramref name="jsonPath"/>; throws on a missing file, version or malformed slot.</summary>
        public static MaterialsManifest Load(string jsonPath)
        {
            if (!File.Exists(jsonPath))
                throw new FileNotFoundException($"MaterialsManifest: '{jsonPath}' not found");
            var root = JObject.Parse(File.ReadAllText(jsonPath));
            if (root.Value<int?>("version") != SupportedVersion)
                throw new InvalidDataException($"MaterialsManifest: '{jsonPath}' has an unsupported version");
            if (!(root["slots"] is JObject slots) || !slots.HasValues)
                throw new InvalidDataException($"MaterialsManifest: '{jsonPath}' declares no slots");
            var parsed = slots.Properties().Select(p => ParseSlot(p.Name, p.Value, jsonPath)).ToList();
            return new MaterialsManifest(Path.GetDirectoryName(jsonPath).Replace(Path.DirectorySeparatorChar, '/'), parsed);
        }

        static SlotSpec ParseSlot(string name, JToken token, string jsonPath)
        {
            var maps = (token["maps"] as JObject)?.Properties()
                           .ToDictionary(p => p.Name, p => p.Value.Value<string>())
                       ?? new Dictionary<string, string>();
            var s = token["scalars"] as JObject
                    ?? throw new InvalidDataException($"MaterialsManifest: '{jsonPath}' slot '{name}' has no scalars");
            var c = s["base_color"] as JArray;
            var color = c != null && c.Count >= 4
                ? new Color(c[0].Value<float>(), c[1].Value<float>(), c[2].Value<float>(), c[3].Value<float>())
                : Color.white;
            return new SlotSpec(name, maps, color, s.Value<float?>("roughness") ?? 0.5f,
                s.Value<float?>("metallic") ?? 0f, s.Value<float?>("transmission") ?? 0f,
                s.Value<float?>("alpha") ?? 1f);
        }
    }
}
