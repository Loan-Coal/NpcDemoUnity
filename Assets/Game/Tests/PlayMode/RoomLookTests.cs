using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NpcDemo.EngineApi;
using NpcDemo.Presentation;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>G8.4: in the built Thornfield scene only the current location's light is on, the tavern is not
    /// washed out, and a door sign is seen from its own room only.</summary>
    public class RoomLookTests
    {
        const string ScenePath = "Assets/Scenes/Thornfield.unity";
        const string LayoutFile = "Game/Data/layout.json";
        const string ClockFixture = "Game/Tests/EditMode/Fixtures/clock_advance.json";
        const string ReviewDir = "docs/review/G8.4";
        const string ReviewIndex = "planning/REVIEW.md";
        const string StartId = "loc_tavern";
        const string WorldLightName = "WorldLight";
        const string KeyLightName = "KeyLight";
        const string TavernId = "loc_tavern";
        const string BackRoomId = "loc_tavern_backroom";
        static readonly string[] StillIds =
            { "loc_tavern", "loc_tavern_backroom", "loc_market_square", "loc_guard_barracks", "loc_village_hub" };
        static readonly string[] SignDoorIds = { "door_tavern_backroom", "door_backroom_tavern" };
        const float SettleSec = 1f;
        const int ArriveFrames = 4;
        const float EyeHeight = 1.6f;
        const float OwnRoomDistance = 3f;
        const int Width = 640, Height = 360;
        const float MaxBlownFraction = 0.02f;
        const float MinMeanLuma = 60f, MaxMeanLuma = 160f;
        const float BlownLuma = 250f;
        const int PixelDelta = 30;
        const int MinChangedOwnRoom = 50;
        const int MaxChangedBehindWall = 5;
        const int RegionMarginPx = 12;

        [TearDown]
        public void TearDown()
        {
            PlayableSceneWiring.TransportOverride = null;
        }

        [UnityTest]
        public IEnumerator Only_The_Current_Locations_Lights_Are_On()
        {
#if UNITY_EDITOR
            yield return LoadScene();
            var layout = ReadLayout();
            var player = GameObject.FindWithTag("Player");
            Assert.That(player, Is.Not.Null, "Thornfield has a player");

            AssertOnlyLightsOf(layout, StartId, "at the start");
            var travel = UnityEngine.Object.FindFirstObjectByType<WorldTravel>();
            Assert.That(travel, Is.Not.Null, "the scene has a WorldTravel");
            foreach (var loc in layout.locations)
            {
                yield return Travel(travel, player, loc.id);
                AssertOnlyLightsOf(layout, loc.id, "after travelling to " + loc.id);
            }
#else
            Assert.Ignore("needs the Editor scene loader");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator Tavern_Is_Not_Washed_Out()
        {
#if UNITY_EDITOR
            yield return LoadScene();
            var layout = ReadLayout();
            var player = GameObject.FindWithTag("Player");
            var travel = UnityEngine.Object.FindFirstObjectByType<WorldTravel>();
            var cam = FreeWorldCamera();

            foreach (var id in new[] { TavernId, BackRoomId })
            {
                yield return Travel(travel, player, id);
                PlaceAtEyeLevel(cam, layout.Location(id));
                var pixels = Capture(cam);
                var blown = pixels.Count(p => Luma(p) >= BlownLuma) / (float)pixels.Length;
                var mean = pixels.Average(p => Luma(p));

                Assert.That(blown, Is.LessThan(MaxBlownFraction), $"{id}: share of pixels at 250/255 or more");
                Assert.That(mean, Is.InRange(MinMeanLuma, MaxMeanLuma), $"{id}: mean luminance");
            }
#else
            Assert.Ignore("needs the Editor scene loader");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator Door_Signs_Are_Seen_Only_From_Their_Own_Room()
        {
#if UNITY_EDITOR
            yield return LoadScene();
            var layout = ReadLayout();
            var player = GameObject.FindWithTag("Player");
            var travel = UnityEngine.Object.FindFirstObjectByType<WorldTravel>();
            var cam = FreeWorldCamera();

            foreach (var doorId in SignDoorIds)
            {
                var (loc, door) = layout.locations.SelectMany(l => l.doors.Select(d => (l, d)))
                    .Single(x => x.d.id == doorId);
                var doorGo = GameObject.Find(doorId);
                Assert.That(doorGo, Is.Not.Null, $"{doorId} exists");
                var sign = doorGo.GetComponentInChildren<TextMesh>(true);
                Assert.That(sign, Is.Not.Null, $"{doorId} has a sign");

                yield return Travel(travel, player, loc.id);
                var own = sign.transform.position - sign.transform.forward * OwnRoomDistance;
                own.y = EyeHeight;
                var ownChange = ChangedPixels(cam, own, sign);

                yield return Travel(travel, player, door.to);
                var behind = layout.Location(door.to).spawn + Vector3.up * EyeHeight;
                var behindChange = ChangedPixels(cam, behind, sign);

                Assert.That(ownChange, Is.GreaterThanOrEqualTo(MinChangedOwnRoom),
                    $"{doorId}: switching the sign off changes the picture from its own room");
                Assert.That(behindChange, Is.LessThanOrEqualTo(MaxChangedBehindWall),
                    $"{doorId}: switching the sign off changes nothing in the picture from the room behind the wall");
            }
#else
            Assert.Ignore("needs the Editor scene loader");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator Eye_Level_Stills_Are_Saved_For_Every_Location()
        {
#if UNITY_EDITOR
            yield return LoadScene();
            var layout = ReadLayout();
            var player = GameObject.FindWithTag("Player");
            var travel = UnityEngine.Object.FindFirstObjectByType<WorldTravel>();
            var cam = FreeWorldCamera();

            foreach (var id in StillIds)
            {
                yield return Travel(travel, player, id);
                PlaceAtEyeLevel(cam, layout.Location(id));
                Capture(cam, id);
                Assert.That(File.Exists(Path.Combine(ReviewDir, id + ".png")), Is.True, $"{id}.png is saved");
            }
#else
            Assert.Ignore("needs the Editor scene loader");
            yield break;
#endif
        }

        [Test]
        public void Review_Stills_Exist_And_Are_Listed()
        {
            foreach (var id in StillIds)
                Assert.That(File.Exists(Path.Combine(ReviewDir, id + ".png")), Is.True, $"{ReviewDir}/{id}.png");
            Assert.That(File.ReadAllText(ReviewIndex), Does.Contain(ReviewDir + "/"), "planning/REVIEW.md lists G8.4");
        }

        static int ChangedPixels(Camera cam, Vector3 from, TextMesh sign)
        {
            cam.transform.SetPositionAndRotation(from,
                Quaternion.LookRotation(sign.transform.position - from));
            var bounds = sign.GetComponent<Renderer>().bounds;
            var rect = ScreenRect(cam, bounds);
            sign.gameObject.SetActive(true);
            var on = Capture(cam);
            sign.gameObject.SetActive(false);
            var off = Capture(cam);
            sign.gameObject.SetActive(true);
            var changed = 0;
            for (var y = rect.yMin; y < rect.yMax; y++)
            {
                for (var x = rect.xMin; x < rect.xMax; x++)
                {
                    var a = on[y * Width + x];
                    var b = off[y * Width + x];
                    if (Math.Abs(a.r - b.r) + Math.Abs(a.g - b.g) + Math.Abs(a.b - b.b) > PixelDelta) changed++;
                }
            }
            return changed;
        }

        static RectInt ScreenRect(Camera cam, Bounds bounds)
        {
            int minX = Width, minY = Height, maxX = 0, maxY = 0;
            foreach (var sx in new[] { -1f, 1f })
            foreach (var sy in new[] { -1f, 1f })
            foreach (var sz in new[] { -1f, 1f })
            {
                var corner = bounds.center + Vector3.Scale(bounds.extents, new Vector3(sx, sy, sz));
                var vp = cam.WorldToViewportPoint(corner);
                minX = Mathf.Min(minX, Mathf.FloorToInt(vp.x * Width));
                maxX = Mathf.Max(maxX, Mathf.CeilToInt(vp.x * Width));
                minY = Mathf.Min(minY, Mathf.FloorToInt(vp.y * Height));
                maxY = Mathf.Max(maxY, Mathf.CeilToInt(vp.y * Height));
            }
            minX = Mathf.Clamp(minX - RegionMarginPx, 0, Width);
            maxX = Mathf.Clamp(maxX + RegionMarginPx, 0, Width);
            minY = Mathf.Clamp(minY - RegionMarginPx, 0, Height);
            maxY = Mathf.Clamp(maxY + RegionMarginPx, 0, Height);
            return new RectInt(minX, minY, maxX - minX, maxY - minY);
        }

        static Color32[] Capture(Camera cam, string stillName = null)
        {
            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                { antiAliasing = 1 };
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(rt);
            var pixels = tex.GetPixels32();
            if (stillName != null)
            {
                Directory.CreateDirectory(ReviewDir);
                File.WriteAllBytes(Path.Combine(ReviewDir, stillName + ".png"), tex.EncodeToPNG());
            }
            UnityEngine.Object.DestroyImmediate(tex);
            return pixels;
        }

        static float Luma(Color32 p) => 0.2126f * p.r + 0.7152f * p.g + 0.0722f * p.b;

        static Camera FreeWorldCamera()
        {
            var cam = Camera.main;
            Assert.That(cam, Is.Not.Null, "the scene has a main camera");
            var brain = cam.GetComponent<CinemachineBrain>();
            if (brain != null) brain.enabled = false;
            return cam;
        }

        static void PlaceAtEyeLevel(Camera cam, LayoutLocation loc)
        {
            var from = loc.spawn + Vector3.up * EyeHeight;
            var toCentre = new Vector3(loc.position.x - loc.spawn.x, 0f, loc.position.z - loc.spawn.z);
            var forward = toCentre.sqrMagnitude > 1f ? toCentre : Vector3.forward;
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(forward));
        }

        static IEnumerator Travel(WorldTravel travel, GameObject player, string id)
        {
            travel.GoTo(id, player);
            for (var i = 0; i < ArriveFrames; i++) yield return null;
        }

        static void AssertOnlyLightsOf(Layout layout, string currentId, string when)
        {
            var ids = layout.locations.Select(l => l.id).ToHashSet();
            var on = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(l => l.enabled && l.gameObject.activeInHierarchy).ToArray();
            foreach (var light in on)
            {
                var room = light.transform.root.name;
                Assert.That(!ids.Contains(room) || room == currentId, Is.True,
                    $"{when}: light '{light.name}' of {room} is on while in {currentId}");
            }
            Assert.That(on.Count(l => l.type == LightType.Directional), Is.LessThanOrEqualTo(1),
                $"{when}: at most one directional light is on");

            var currentRoot = GameObject.Find(currentId);
            Assert.That(currentRoot, Is.Not.Null, $"{when}: room {currentId} exists");
            var key = currentRoot.GetComponentsInChildren<Light>(true).SingleOrDefault(l => l.name == KeyLightName);
            var worldLight = GameObject.Find(WorldLightName)?.GetComponent<Light>();
            var worldOn = worldLight != null && worldLight.enabled && worldLight.gameObject.activeInHierarchy;
            if (key != null)
            {
                Assert.That(key.enabled && key.gameObject.activeInHierarchy, Is.True,
                    $"{when}: {currentId}'s key light is on");
                Assert.That(worldOn, Is.False, $"{when}: WorldLight is off where the room has a key light");
            }
            else
            {
                Assert.That(worldOn, Is.True, $"{when}: WorldLight is on where the room has no key light");
            }
        }

        IEnumerator LoadScene()
        {
#if UNITY_EDITOR
            var clock = File.ReadAllText(Path.Combine(Application.dataPath, ClockFixture));
            PlayableSceneWiring.TransportOverride = new RestTransport(
                new EngineConfig { BaseUrl = "http://test-host", ApiKey = "test" }, new ClockSender(clock));
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return new WaitForFixedUpdate();
            yield return new WaitForSeconds(SettleSec);
#else
            yield break;
#endif
        }

        static Layout ReadLayout() =>
            JsonUtility.FromJson<Layout>(File.ReadAllText(Path.Combine(Application.dataPath, LayoutFile)));

        [Serializable]
        sealed class Layout
        {
            public List<LayoutLocation> locations = new();

            public LayoutLocation Location(string id) => locations.Single(l => l.id == id);
        }

        [Serializable]
        sealed class LayoutLocation
        {
            public string id;
            public Vector3 position;
            public Vector3 spawn;
            public List<LayoutDoor> doors = new();
        }

        [Serializable]
        sealed class LayoutDoor
        {
            public string id;
            public string to;
        }

        sealed class ClockSender : IHttpSender
        {
            readonly string _clock;

            public ClockSender(string clock) => _clock = clock;

            public Task<(int, string)> SendAsync(string method, string url, string jsonBody,
                IReadOnlyDictionary<string, string> headers, int timeoutSeconds, CancellationToken ct) =>
                Task.FromResult((200, _clock));
        }
    }
}
