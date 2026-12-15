using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NpcDemo.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>L7.20: Mira has her hair, no skin shows through Sera's shirt, no gap shows in Mira's dress, and both
    /// exports stay inside the budget. Pixels are counted from flat-colour renders (no lights, no antialiasing).</summary>
    public class ClothingCoverTests
    {
        const string MiraPath = "Assets/Art/Characters/mira_innkeeper/character.fbx";
        const string SeraPath = "Assets/Art/Characters/sera_barmaid/character.fbx";
        const string ShirtMaterial = "toigo_basic_tucked_t-shirt";
        const string DressMaterial = "toigo_dress_with_tiered_skirt";
        const string HairMaterial = "elvs_ashley_may_hair";
        const int Width = 640, Height = 960, Directions = 8, HiddenLayer = 31;
        const float Fov = 30f, FrameMargin = 0.53f, NecklineSlackMetres = 0.05f, MaxDressChange = 0.001f;
        const int TriBudget = 60000, ArkitShapes = 52, Visemes = 15;
        const float SettleSeconds = 0.15f;

        static readonly NpcBodyState[] States =
            { NpcBodyState.Idle, NpcBodyState.Walk, NpcBodyState.Talk, NpcBodyState.Think };
        static readonly string[] SkinMaterials = { "Human.body", "Human.nipple" };

        BodyAnimationRig _rig = null!;
        readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
            _rig?.Dispose();
        }

        [UnityTest]
        public IEnumerator No_Skin_Shows_Through_Seras_Shirt()
        {
            _rig = new BodyAnimationRig();
            _rig.Spawn(SeraPath);
            HideEverythingButBody();
            var failures = new List<string>();
            foreach (var state in States)
            {
                yield return _rig.EnterState(state);
                yield return new WaitForSeconds(SettleSeconds);
                int worst = 0;
                for (int d = 0; d < Directions; d++)
                {
                    int red = CountTorsoSkinPixels(d * 360f / Directions);
                    worst = Mathf.Max(worst, red);
                    if (red > 0) failures.Add($"{state} from {d * 360 / Directions} deg: {red} px");
                }
                Debug.Log($"[L7.20] Sera {state}: worst skin pixels {worst}");
            }
            Assert.That(failures, Is.Empty, "skin shows on the torso between the hips and 5 cm below the neckline:\n"
                + string.Join("\n", failures));
        }

        [UnityTest]
        public IEnumerator No_Gap_Shows_In_Miras_Dress()
        {
            _rig = new BodyAnimationRig();
            _rig.Spawn(MiraPath);
            HideEverythingButBody();
            var slots = CaptureSlots();
            Assert.That(slots.Any(s => s.Name.Contains(DressMaterial)), Is.True, "Mira wears the tiered dress");
            var failures = new List<string>();
            foreach (var state in States)
            {
                yield return _rig.EnterState(state);
                yield return new WaitForSeconds(SettleSeconds);
                for (int d = 0; d < Directions; d++)
                {
                    float yaw = d * 360f / Directions;
                    var shipped = RenderFlat(slots, yaw, false);
                    var doubled = RenderFlat(slots, yaw, true);
                    int dress = shipped.Count(c => c.r > 200 && c.g < 60 && c.b < 60);
                    int changed = 0;
                    for (int i = 0; i < shipped.Length; i++)
                        if (!shipped[i].Equals(doubled[i])) changed++;
                    Assert.That(dress, Is.GreaterThan(0), $"{state} {yaw}: the dress is in view");
                    float share = (float)changed / dress;
                    if (share >= MaxDressChange) failures.Add($"{state} from {yaw} deg: {share * 100f:F2}% of the dress changes");
                }
            }
            Assert.That(failures, Is.Empty, "drawing the dress double-sided changes its pixels:\n" + string.Join("\n", failures));
        }

        [Test]
        public void Mira_Has_Hair()
        {
            var body = Object.Instantiate(DialogueCameraRig.LoadPrefab(MiraPath));
            _made.Add(body);
            var hair = body.GetComponentsInChildren<Renderer>(true)
                .Where(r => r.enabled)
                .SelectMany(r => r.sharedMaterials)
                .FirstOrDefault(m => m != null && m.name.Contains(HairMaterial));
            Assert.That(hair, Is.Not.Null, $"an enabled renderer of Mira uses the {HairMaterial} slot");
            Assert.That(hair!.GetTexture("_BaseMap"), Is.Not.Null, "the hair has a base map");
            Assert.That(hair.HasProperty("_AlphaClip") && hair.GetFloat("_AlphaClip") > 0.5f, Is.True,
                "alpha clipping is on for the hair");
        }

        [TestCase(MiraPath)]
        [TestCase(SeraPath)]
        public void Export_Is_Within_Budget_With_Humanoid_Shapes_And_Visemes(string path)
        {
            var body = Object.Instantiate(DialogueCameraRig.LoadPrefab(path));
            _made.Add(body);
            var smrs = body.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.sharedMesh != null).ToList();
            long triangles = smrs.Sum(r => Enumerable.Range(0, r.sharedMesh.subMeshCount).Sum(i => (long)r.sharedMesh.GetIndexCount(i) / 3));
            Assert.That(triangles, Is.LessThanOrEqualTo(TriBudget), "triangles");
            var animator = body.GetComponentInChildren<Animator>();
            Assert.That(animator.avatar != null && animator.avatar.isValid && animator.avatar.isHuman, Is.True, "humanoid avatar");
            var face = smrs.OrderByDescending(r => r.sharedMesh.blendShapeCount).First().sharedMesh;
            var names = Enumerable.Range(0, face.blendShapeCount).Select(face.GetBlendShapeName).ToList();
            Assert.That(names.Count(n => n.StartsWith("viseme_")), Is.EqualTo(Visemes), "visemes");
            Assert.That(names.Count(n => !n.StartsWith("viseme_")), Is.EqualTo(ArkitShapes), "ARKit shapes");
        }

        struct Slot
        {
            public SkinnedMeshRenderer Smr;
            public int Index;
            public string Name;
            public float Cull;
        }

        void HideEverythingButBody()
        {
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (!r.transform.IsChildOf(_rig.Body.transform)) r.enabled = false;
        }

        List<Slot> CaptureSlots()
        {
            var slots = new List<Slot>();
            foreach (var smr in _rig.Body.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mats = smr.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    slots.Add(new Slot
                    {
                        Smr = smr, Index = i, Name = mats[i] != null ? mats[i].name : "",
                        Cull = mats[i] != null && mats[i].HasProperty("_Cull") ? mats[i].GetFloat("_Cull") : 2f,
                    });
            }
            return slots;
        }

        Material Flat(Color colour, float cull)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            m.SetColor("_BaseColor", colour);
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", cull);
            _made.Add(m);
            return m;
        }

        Color32[] RenderFlat(List<Slot> slots, float yaw, bool dressDoubleSided)
        {
            foreach (var group in slots.GroupBy(s => s.Smr))
            {
                var mats = new Material[group.Count()];
                foreach (var s in group)
                {
                    bool dress = s.Name.Contains(DressMaterial);
                    bool skin = SkinMaterials.Contains(s.Name);
                    mats[s.Index] = Flat(dress ? Color.red : skin ? Color.green : Color.blue,
                        dress && dressDoubleSided ? 0f : s.Cull);
                }
                group.Key.sharedMaterials = mats;
            }
            return Capture(yaw, 0);
        }

        int CountTorsoSkinPixels(float yaw)
        {
            var animator = _rig.Animator;
            var hipsY = animator.GetBoneTransform(HumanBodyBones.Hips).position.y;
            var smrs = _rig.Body.GetComponentsInChildren<SkinnedMeshRenderer>();
            var shirt = smrs.FirstOrDefault(s => s.sharedMaterials.Any(m => m != null && m.name.Contains(ShirtMaterial)));
            Assert.That(shirt, Is.Not.Null, "Sera wears the tucked t-shirt");
            var bodySmr = smrs.First(s => s.sharedMaterials.Any(m => m != null && m.name == "Human.body"));

            var shirtMesh = Bake(shirt!, out var shirtToWorld);
            float top = shirtMesh.vertices.Max(v => shirtToWorld.MultiplyPoint3x4(v).y) - NecklineSlackMetres;
            Object.DestroyImmediate(shirtMesh);

            var baked = Bake(bodySmr, out var toWorld);
            var verts = baked.vertices;
            var weights = bodySmr.sharedMesh.boneWeights;
            var arms = new[] { HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm }
                .Select(b => animator.GetBoneTransform(b)).ToArray();
            var bones = bodySmr.bones;
            var isArm = bones.Select(b => b != null && arms.Any(a => b.IsChildOf(a))).ToArray();
            bool Keep(int v)
            {
                var w = weights[v];
                float best = w.weight0; int bone = w.boneIndex0;
                if (w.weight1 > best) { best = w.weight1; bone = w.boneIndex1; }
                if (w.weight2 > best) { best = w.weight2; bone = w.boneIndex2; }
                if (w.weight3 > best) { bone = w.boneIndex3; }
                float y = toWorld.MultiplyPoint3x4(verts[v]).y;
                return !isArm[bone] && y >= hipsY && y <= top;
            }

            var tris = new List<int>();
            var mats = bodySmr.sharedMaterials;
            for (int sub = 0; sub < baked.subMeshCount; sub++)
            {
                if (!SkinMaterials.Contains(mats[sub].name)) continue;
                var t = baked.GetTriangles(sub);
                for (int i = 0; i < t.Length; i += 3)
                    if (Keep(t[i]) && Keep(t[i + 1]) && Keep(t[i + 2])) tris.AddRange(new[] { t[i], t[i + 1], t[i + 2] });
            }
            var torso = new Mesh { vertices = verts };
            torso.SetTriangles(tris, 0);
            Object.DestroyImmediate(baked);

            var go = new GameObject("TorsoSkin", typeof(MeshFilter), typeof(MeshRenderer));
            _made.Add(go);
            go.transform.SetPositionAndRotation(bodySmr.transform.position, bodySmr.transform.rotation);
            go.GetComponent<MeshFilter>().sharedMesh = torso;
            go.GetComponent<MeshRenderer>().sharedMaterial = Flat(Color.red, 0f);
            _made.Add(torso);

            var cloth = Flat(Color.blue, 2f);
            var saved = new Dictionary<SkinnedMeshRenderer, (Material[] mats, int layer)>();
            foreach (var smr in smrs)
            {
                saved[smr] = (smr.sharedMaterials, smr.gameObject.layer);
                if (smr == bodySmr) smr.gameObject.layer = HiddenLayer;
                else smr.sharedMaterials = Enumerable.Repeat(cloth, smr.sharedMaterials.Length).ToArray();
            }
            var pixels = Capture(yaw, 0);
            foreach (var kv in saved)
            {
                kv.Key.sharedMaterials = kv.Value.mats;
                kv.Key.gameObject.layer = kv.Value.layer;
            }
            Object.DestroyImmediate(go);
            return pixels.Count(c => c.r > 200 && c.g < 60 && c.b < 60);
        }

        static Mesh Bake(SkinnedMeshRenderer smr, out Matrix4x4 toWorld)
        {
            var mesh = new Mesh();
            smr.BakeMesh(mesh, true);
            toWorld = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
            return mesh;
        }

        Color32[] Capture(float yaw, float pitch)
        {
            var bounds = _rig.Body.GetComponentsInChildren<SkinnedMeshRenderer>()
                .Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
            float distance = bounds.size.y * FrameMargin / Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad);
            var go = new GameObject("CoverCam");
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.fieldOfView = Fov;
            cam.aspect = (float)Width / Height;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 20f;
            cam.cullingMask = ~(1 << HiddenLayer);
            cam.allowMSAA = false;
            go.transform.position = bounds.center + Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward * distance;
            go.transform.LookAt(bounds.center);
            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear)
                { antiAliasing = 1 };
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            var pixels = tex.GetPixels32();
            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(go);
            return pixels;
        }
    }
}
