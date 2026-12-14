using System.Collections.Generic;
using System.IO;
using System.Linq;
using NpcDemo.Editor.SceneBuild;
using NpcDemo.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NpcDemo.Tests.EditMode
{
    /// <summary>G7.2d: every seed NPC maps to a body id; the body NPCs are placed inside their layout location.</summary>
    public class NpcBodyMapTests
    {
        // -------------------------------------------------------------------------
        // RED anchor
        // -------------------------------------------------------------------------

        /// <summary>Each body NPC has a locationId that exists in layout.json; OffScreen NPCs have none.</summary>
        [Test]
        public void Body_Npcs_Are_Placed_At_Their_Location()
        {
            var map = NpcBodyMap.Load();
            var layout = WorldLayout.Load(WorldLayout.LayoutPath);
            var locationById = new Dictionary<string, WorldLayout.Location>(layout.locations.Count);
            foreach (var loc in layout.locations)
                locationById[loc.id] = loc;

            foreach (var entry in map.Entries)
            {
                if (!entry.IsPlaced)
                {
                    Assert.That(entry.LocationId, Is.Empty,
                        $"{entry.NpcId}: OffScreen entry must have an empty locationId");
                    continue;
                }

                Assert.That(locationById, Does.ContainKey(entry.LocationId),
                    $"{entry.NpcId}: locationId '{entry.LocationId}' is not in layout.json");

                var loc = locationById[entry.LocationId];
                var halfX = loc.size.x * 0.5f;
                var halfZ = loc.size.z * 0.5f;
                Assert.That(entry.Position.x,
                    Is.InRange(loc.position.x - halfX, loc.position.x + halfX),
                    $"{entry.NpcId}: x={entry.Position.x} is outside {entry.LocationId} x-bounds");
                Assert.That(entry.Position.z,
                    Is.InRange(loc.position.z - halfZ, loc.position.z + halfZ),
                    $"{entry.NpcId}: z={entry.Position.z} is outside {entry.LocationId} z-bounds");
            }

            var placedCount = map.Entries.Count(e => e.IsPlaced);
            Assert.That(placedCount, Is.EqualTo(3), "v2 places Mira, Sera and Lira");
            Assert.That(map.Entries.Where(e => e.IsPlaced).Select(e => e.NpcId),
                Is.EquivalentTo(new[] { "mira_innkeeper", "sera_barmaid", "lira_fence" }));
            AssertPlaced(map, "mira_innkeeper", "body_mira_innkeeper", "loc_tavern", new Vector3(0f, 0f, 2.5f));
            AssertPlaced(map, "sera_barmaid", "body_sera_barmaid", "loc_tavern", new Vector3(-3f, 0f, 1f));
            AssertPlaced(map, "lira_fence", "body_lira_fence", "loc_tavern_backroom", new Vector3(1f, 0f, 12f));
        }

        [Test]
        public void Every_Placed_Npc_Has_A_Promoted_Body()
        {
            var map = NpcBodyMap.Load();
            foreach (var entry in map.Entries.Where(e => e.IsPlaced))
            {
                var path = $"Assets/Art/Characters/{entry.NpcId}/character.fbx";
                Assert.That(File.Exists(path), Is.True,
                    $"{entry.NpcId}: placed but has no promoted body at {path}; it must be OffScreen");
            }
        }

        // -------------------------------------------------------------------------
        // Render: one PNG per body NPC in docs/review/G7.2d/
        // -------------------------------------------------------------------------

        [Test]
        public void Npc_Body_Placement_Renders()
        {
            var map = NpcBodyMap.Load();
            const string outDir = "docs/review/G7.2d";
            Directory.CreateDirectory(outDir);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var lightGo = new GameObject("Light");
            SceneManager.MoveGameObjectToScene(lightGo, scene);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            light.intensity = 1f;
            light.shadows = LightShadows.None;

            var camGo = new GameObject("Camera");
            SceneManager.MoveGameObjectToScene(camGo, scene);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 40f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 200f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.25f, 0.27f, 0.30f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Color.white * 0.42f;

            foreach (var entry in map.Entries.Where(e => e.IsPlaced))
            {
                RenderNpc(scene, cam, light, entry, outDir);
                Assert.That(File.Exists(Path.Combine(outDir, entry.NpcId + ".png")), Is.True,
                    $"{entry.NpcId}: a still is rendered into {outDir}");
            }
        }

        // -------------------------------------------------------------------------
        // Helper
        // -------------------------------------------------------------------------

        static void AssertPlaced(NpcBodyMap map, string npcId, string bodyId, string locationId, Vector3 position)
        {
            var entry = map.Entries.Single(e => e.NpcId == npcId);
            Assert.That(entry.BodyId, Is.EqualTo(bodyId), $"{npcId}: body id");
            Assert.That(entry.LocationId, Is.EqualTo(locationId), $"{npcId}: location");
            Assert.That(entry.Position, Is.EqualTo(position), $"{npcId}: position");
        }

        static void RenderNpc(Scene scene, Camera cam, Light light, NpcBodyMap.Entry entry, string outDir)
        {
            var body = SpawnBody(scene, entry);
            var eyeLevel = entry.Position + Vector3.up * 0.9f;
            cam.transform.position = eyeLevel + new Vector3(0f, 0.5f, -2.5f);
            cam.transform.LookAt(eyeLevel);
            light.transform.rotation = cam.transform.rotation * Quaternion.Euler(50f, -30f, 0f);
            try
            {
                CapturePng(cam, Path.Combine(outDir, entry.NpcId + ".png"));
            }
            finally
            {
                Object.DestroyImmediate(body);
            }
        }

        static GameObject SpawnBody(Scene scene, NpcBodyMap.Entry entry)
        {
            var fbxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                $"Assets/Art/Characters/{entry.NpcId}/character.fbx");
            GameObject body;
            if (fbxPrefab != null)
            {
                body = (GameObject)Object.Instantiate(fbxPrefab);
                SceneManager.MoveGameObjectToScene(body, scene);
            }
            else
            {
                body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                body.transform.localScale = new Vector3(0.5f, 0.9f, 0.5f);
                SceneManager.MoveGameObjectToScene(body, scene);
            }
            body.name = entry.NpcId;
            body.transform.position = entry.Position;
            return body;
        }

        static void CapturePng(Camera cam, string path)
        {
            const int W = 512, H = 768;
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            try
            {
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
            }
            finally
            {
                cam.targetTexture = null;
                RenderTexture.active = null;
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(tex);
            }
        }
    }
}
