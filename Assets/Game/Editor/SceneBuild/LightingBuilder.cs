using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using NpcDemo.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace NpcDemo.Editor.SceneBuild
{
    /// <summary>Adds one KeyLight per location (colour temperature and angle from lighting.json) and a probe volume.</summary>
    public static class LightingBuilder
    {
        public const string LightingPath = "Assets/Game/Data/lighting.json";
        public const string KeyLightName = "KeyLight";
        public const string VolumeProfilePath = "Assets/Settings/ThornfieldVolume.asset";
        public const string GlobalVolumeName = "GlobalVolume";
        public const string LocationLightsName = "LocationLights";
        private const float PostExposure = 0.6f;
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
            AddGlobalVolume(scene);
            AddLocationLights(scene, roots);
        }

        private static void AddGlobalVolume(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == GlobalVolumeName) return;
            }
            var go = new GameObject(GlobalVolumeName);
            SceneManager.MoveGameObjectToScene(go, scene);
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = LoadOrCreateProfile();
            var camera = scene.GetRootGameObjects().FirstOrDefault(r => r.name == WorldSceneBuilder.CameraName);
            if (camera != null) camera.GetComponent<Camera>().GetUniversalAdditionalCameraData().renderPostProcessing = true;
        }

        private static VolumeProfile LoadOrCreateProfile()
        {
            var existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (existing != null) return existing;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            var tonemapping = profile.Add<Tonemapping>();
            tonemapping.mode.Override(TonemappingMode.ACES);
            AssetDatabase.AddObjectToAsset(tonemapping, profile);
            var adjustments = profile.Add<ColorAdjustments>();
            adjustments.postExposure.Override(PostExposure);
            AssetDatabase.AddObjectToAsset(adjustments, profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static void AddLocationLights(Scene scene, GameObject[] roots)
        {
            var host = roots.FirstOrDefault(r => r.name == WorldSceneBuilder.WorldTravelName);
            if (host == null) return;
            var lights = host.TryGetComponent<LocationLights>(out var existing) ? existing : host.AddComponent<LocationLights>();
            lights.Entries.Clear();
            foreach (var room in roots)
            {
                var key = room.transform.Find(KeyLightName);
                if (key == null) continue;
                lights.Entries.Add(new LocationLights.Entry { LocationId = room.name, KeyLight = key.GetComponent<Light>() });
            }
            var world = roots.FirstOrDefault(r => r.name == WorldSceneBuilder.LightName);
            lights.WorldLight = world != null ? world.GetComponent<Light>() : null;
            if (host.TryGetComponent<WorldTravel>(out var travel))
            {
                travel.Lights = lights;
                lights.Show(travel.StartLocationId);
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
