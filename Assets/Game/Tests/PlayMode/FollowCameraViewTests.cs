using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NpcDemo.EngineApi;
using NpcDemo.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>G7.13: with the mouse untouched, the walking camera shows the face of an NPC the player stands
    /// 2 m in front of, also with a wall close behind the player. Runs in the built Thornfield scene.</summary>
    public class FollowCameraViewTests
    {
        const string ScenePath = "Assets/Scenes/Thornfield.unity";
        const string ReviewDir = "docs/review/G7.13";
        const float StandDistance = 2f;
        const float WallGap = 0.5f;
        const float WallThickness = 0.5f;
        const float WallWidth = 8f;
        const float WallHeight = 4f;
        const float FeetLift = 0.1f;
        const float SlowFrameSec = 0.1f;
        const int SettleFrames = 10;
        const float HeadSide = 0.08f;
        const float RayMargin = 0.02f;

        static readonly string[] WalkNpcs = { "mira_innkeeper", "sera_barmaid", "lira_fence" };

        [TearDown]
        public void TearDown()
        {
            Time.captureDeltaTime = 0f;
            PlayableSceneWiring.TransportOverride = null;
        }

        [UnityTearDown]
        public IEnumerator ReplaceSceneWithEmpty()
        {
            var empty = SceneManager.CreateScene("FollowCameraViewTestsEmpty");
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene == empty || !scene.isLoaded) continue;
                if (scene.name == "InitTestScene" || scene.name.StartsWith("InitTestScene")) continue;
                yield return SceneManager.UnloadSceneAsync(scene);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Npc_Face_Is_Visible_By_Default()
        {
#if UNITY_EDITOR
            foreach (var id in WalkNpcs)
            {
                yield return Load();
                var npc = Body(id);
                yield return Stand(npc, false);
                AssertHeadSeen(npc, id);
                DialogueCameraRig.SaveRender(Camera.main, ReviewDir, id.Split('_')[0]);
            }
#else
            Assert.Ignore("needs the Editor's scene loader");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator Npc_Face_Is_Visible_With_A_Wall_Behind_The_Player()
        {
#if UNITY_EDITOR
            yield return Load();
            var npc = Body("lira_fence");
            yield return Stand(npc, true);
            AssertHeadSeen(npc, "lira_fence with a wall behind the player");
            DialogueCameraRig.SaveRender(Camera.main, ReviewDir, "lira_wall");
#else
            Assert.Ignore("needs the Editor's scene loader");
            yield break;
#endif
        }

#if UNITY_EDITOR
        static IEnumerator Load()
        {
            PlayableSceneWiring.TransportOverride = new RestTransport(
                new EngineConfig { BaseUrl = "http://test-host", ApiKey = "test" }, new EmptySender());
            Time.captureDeltaTime = SlowFrameSec;
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return new WaitForFixedUpdate();
        }

        static GameObject Body(string npcId)
        {
            var marker = Object.FindObjectsByType<NpcMarker>(FindObjectsSortMode.None).FirstOrDefault(m => m.NpcId == npcId);
            Assert.That(marker, Is.Not.Null, npcId + " is placed in Thornfield");
            return marker.transform.root.gameObject;
        }

        static IEnumerator Stand(GameObject npc, bool withWall)
        {
            var player = GameObject.FindWithTag("Player");
            Assert.That(player, Is.Not.Null, "Thornfield has a player tagged Player");
            var forward = Vector3.ProjectOnPlane(npc.transform.forward, Vector3.up).normalized;
            var spot = npc.transform.position + forward * StandDistance + Vector3.up * FeetLift;
            var cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.transform.position = spot;
            player.transform.rotation = Quaternion.LookRotation(-forward);
            cc.enabled = true;
            if (withWall) MakeWall(spot, forward);
            Object.FindFirstObjectByType<FollowCamera>().Target = player.transform;
            for (int i = 0; i < SettleFrames; i++)
            {
                yield return null;
                yield return new WaitForFixedUpdate();
            }
        }

        static void MakeWall(Vector3 playerPos, Vector3 towardNpc)
        {
            var wall = new GameObject("TestWall");
            var box = wall.AddComponent<BoxCollider>();
            box.size = new Vector3(WallWidth, WallHeight, WallThickness);
            wall.transform.position = playerPos - towardNpc * (WallGap + WallThickness * 0.5f) + Vector3.up * (WallHeight * 0.5f);
            wall.transform.rotation = Quaternion.LookRotation(towardNpc);
        }

        static void AssertHeadSeen(GameObject npc, string label)
        {
            var cam = Camera.main;
            Assert.That(cam, Is.Not.Null, "there is a main camera");
            var head = HeadMeasure.Measure(npc);
            var side = cam.transform.right * HeadSide;
            var points = new[] { head.Chin, head.Crown, head.Centre, head.Centre + side, head.Centre - side };
            foreach (var p in points)
            {
                var vp = cam.WorldToViewportPoint(p);
                Assert.That(vp.z, Is.GreaterThan(0f), label + ": the head is in front of the camera");
                Assert.That(vp.x, Is.InRange(0f, 1f), label + ": the whole head is inside the frame horizontally");
                Assert.That(vp.y, Is.InRange(0f, 1f), label + ": the whole head is inside the frame vertically");
            }
            var covering = PlayerCovering(cam.transform.position, points);
            Assert.That(covering.HasValue, Is.False, label + ": the player body covers the head at " + covering);
        }

        static Vector3? PlayerCovering(Vector3 from, Vector3[] points)
        {
            var player = GameObject.FindWithTag("Player");
            var temps = new List<GameObject>();
            var ours = new HashSet<Collider>();
            foreach (var r in player.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled) continue;
                var mesh = BodyMesh(r);
                if (mesh == null) continue;
                var go = new GameObject("PlayerMeshProbe");
                go.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = mesh;
                temps.Add(go);
                ours.Add(mc);
            }
            Physics.SyncTransforms();
            Vector3? covered = null;
            foreach (var p in points)
            {
                var dir = p - from;
                var hits = Physics.RaycastAll(from, dir.normalized, dir.magnitude - RayMargin, Physics.AllLayers,
                    QueryTriggerInteraction.Ignore);
                if (hits.Any(h => ours.Contains(h.collider))) { covered = p; break; }
            }
            foreach (var go in temps) Object.DestroyImmediate(go);
            return covered;
        }

        static Mesh BodyMesh(Renderer r)
        {
            if (r is SkinnedMeshRenderer smr)
            {
                var baked = new Mesh();
                smr.BakeMesh(baked, true);
                return baked;
            }
            var filter = r.GetComponent<MeshFilter>();
            return filter != null ? Object.Instantiate(filter.sharedMesh) : null;
        }

        sealed class EmptySender : IHttpSender
        {
            public Task<(int, string)> SendAsync(string method, string url, string jsonBody,
                IReadOnlyDictionary<string, string> headers, int timeoutSeconds, CancellationToken ct) =>
                Task.FromResult((200, "{}"));
        }
#endif
    }
}
