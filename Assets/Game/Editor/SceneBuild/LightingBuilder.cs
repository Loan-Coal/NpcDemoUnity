using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NpcDemo.Editor.SceneBuild
{
    /// <summary>Adds one KeyLight per location (colour temperature and angle from lighting.json) and a probe volume.</summary>
    public static class LightingBuilder
    {
        public const string LightingPath = "Assets/Game/Data/lighting.json";
        public const string KeyLightName = "KeyLight";
        private const string ProbeVolumeName = "ProbeVolume";
        private const float KeyLightHeightFraction = 0.9f;
        private const float DefaultRoomHeight = 3.5f;

        [Serializable]
        private class KeyLightData
        {
            public string type = "Directional";
            public float kelvin;
            public float pitch;
            public float yaw;
            public float intensity = 1f;
            public float range;
            public float spotAngle;
        }

        [Serializable]
        private class LocationData
        {
            public string id = string.Empty;
            public KeyLightData keyLight = new KeyLightData();
            public bool probeVolume;
        }

        [Serializable]
        private class LightingFile
        {
            public LocationData[] locations = Array.Empty<LocationData>();
        }

        public static void Apply(Scene scene)
        {
            var file = JsonConvert.DeserializeObject<LightingFile>(File.ReadAllText(LightingPath))
                       ?? throw new InvalidOperationException("LightingBuilder: empty " + LightingPath);
            var roots = scene.GetRootGameObjects();
            foreach (var loc in file.locations)
            {
                var room = roots.FirstOrDefault(r => r.name == loc.id);
                if (room == null) continue;
                ApplyKeyLight(room, loc.keyLight);
                if (loc.probeVolume) EnsureProbeVolume(room);
            }
        }

        private static void ApplyKeyLight(GameObject room, KeyLightData data)
        {
            var child = room.transform.Find(KeyLightName);
            var go = child != null ? child.gameObject : new GameObject(KeyLightName);
            go.transform.SetParent(room.transform, false);
            var light = go.TryGetComponent<Light>(out var existing) ? existing : go.AddComponent<Light>();
            var type = Enum.TryParse<LightType>(data.type, out var t) ? t : LightType.Directional;
            light.type = type;
            light.useColorTemperature = true;
            light.colorTemperature = data.kelvin;
            light.intensity = data.intensity;
            if (type != LightType.Directional)
            {
                light.range = data.range;
                if (type == LightType.Spot) light.spotAngle = data.spotAngle;
                go.transform.localPosition = new Vector3(0f, RoomHeight(room) * KeyLightHeightFraction, 0f);
            }
            go.transform.rotation = Quaternion.Euler(data.pitch, data.yaw, 0f);
        }

        private static float RoomHeight(GameObject room)
        {
            var floor = room.transform.Find(WorldSceneBuilder.FloorName);
            return floor != null ? floor.lossyScale.y + DefaultRoomHeight : DefaultRoomHeight;
        }

        private static void EnsureProbeVolume(GameObject room)
        {
            if (room.transform.Find(ProbeVolumeName) != null) return;
            var go = new GameObject(ProbeVolumeName);
            go.transform.SetParent(room.transform, false);
            var type = UnityEditor.TypeCache.GetTypesDerivedFrom<Component>()
                .FirstOrDefault(t => t.FullName == "UnityEngine.Rendering.ProbeVolume");
            if (type != null) go.AddComponent(type);
        }
    }
}
