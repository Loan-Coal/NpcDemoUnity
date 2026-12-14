using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NpcDemo.Editor;
using NpcDemo.Editor.SceneBuild;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NpcDemo.Tests.EditMode
{
    /// <summary>
    /// G8.0: EnvironmentImportCheck validates FBXs under Assets/Art/{Modular,Props,Ground,Vegetation}/ and
    /// GallerySceneBuilder builds Gallery.unity from art_gallery.json.
    /// </summary>
    public class EnvironmentImportCheckTests
    {
        const string GrassTileId = "leafy_grass";

        // ── 1. Import check ───────────────────────────────────────────────────

        /// <summary>RED anchor: a path with no manifest row must fail the check immediately.</summary>
        [Test]
        public void Missing_Manifest_Row_Fails()
        {
            var result = EnvironmentImportCheck.Check(
                "Assets/Art/Props/fake_chair_no_manifest/fake_chair.fbx",
                AssetKind.Prop);

            Assert.That(result.Ok, Is.False, "Asset without a manifest row must fail the check");
            Assert.That(result.Errors, Has.Some.Contains("manifest").IgnoreCase,
                "error must mention the missing manifest row");
        }

        // ── 2. Gallery data ───────────────────────────────────────────────────

        [Test]
        public void Gallery_Data_Has_At_Least_One_Entry()
        {
            var data = GalleryData.Load(GalleryData.GalleryDataPath);
            Assert.That(data.entries, Is.Not.Empty, "art_gallery.json must have at least one entry");
            Assert.That(data.entries[0].id, Is.Not.Null.And.Not.Empty, "first entry must have an id");
        }

        // ── 3. Gallery scene builder ──────────────────────────────────────────

        [Test]
        public void Gallery_Places_Every_Entry()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var data  = GalleryData.Load(GalleryData.GalleryDataPath);
            GallerySceneBuilder.Populate(scene, data);

            var roots = scene.GetRootGameObjects().Select(g => g.name).ToArray();
            foreach (var entry in data.entries)
            {
                bool found = roots.Any(n => n.StartsWith(entry.id,
                    System.StringComparison.OrdinalIgnoreCase));
                Assert.That(found, Is.True,
                    $"gallery scene must contain a root named for entry '{entry.id}'");
            }
            Assert.That(roots, Contains.Item(GallerySceneBuilder.CameraName));
            Assert.That(roots, Contains.Item(GallerySceneBuilder.LightName));
        }

        [Test]
        public void Gallery_Rebuild_Is_Content_Equal()
        {
            var data = GalleryData.Load(GalleryData.GalleryDataPath);

            var sig1 = BuildSignature(data);
            var sig2 = BuildSignature(data);

            Assert.That(sig2, Is.EqualTo(sig1),
                "two builds from the same gallery data produce content-equal scenes (D-013)");
        }

        // ── 4. Render ─────────────────────────────────────────────────────────

        [Test]
        public void Gallery_Renders_To_Review_Png()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Assert.Ignore("No graphics device in this run; render skipped.");
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var data  = GalleryData.Load(GalleryData.GalleryDataPath);
            GallerySceneBuilder.Populate(scene, data);

            Camera cam = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                cam = root.GetComponentInChildren<Camera>();
                if (cam != null) break;
            }
            Assert.That(cam, Is.Not.Null, "gallery scene must contain a camera");

            const int W = 1280, H = 720;
            var rt = new RenderTexture(W, H, 24);
            cam.targetTexture = rt;
            cam.Render();

            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture    = null;

            var repoRoot = Path.GetDirectoryName(Application.dataPath);
            var dir  = Path.Combine(repoRoot, "docs", "review", "G8.0");
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, "gallery.png");
            File.WriteAllBytes(path, tex.EncodeToPNG());

            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(rt);

            FileAssert.Exists(path);
            Assert.That(new FileInfo(path).Length, Is.GreaterThan(1000),
                "render PNG must contain real pixels");
        }

        // ── 5. A6.6b: modular MegaKit house pieces ────────────────────────────

        /// <summary>
        /// A6.6b anchor: every modular entry in the gallery passes G8.0's import check.
        /// At least 10 entries covering walls, door wall, window walls, corners, floor, roof.
        /// </summary>
        [Test]
        public void Modular_Gallery_Entries_Pass_Import_Check()
        {
            var data = GalleryData.Load(GalleryData.GalleryDataPath);
            var modular = data.entries.Where(e =>
                string.Equals(e.kind, "modular", System.StringComparison.OrdinalIgnoreCase)).ToList();

            Assert.That(modular.Count, Is.GreaterThanOrEqualTo(10),
                "gallery must contain at least 10 modular entries (the house pieces from A6.6b)");

            foreach (var entry in modular)
            {
                var result = EnvironmentImportCheck.Check(entry.path, AssetKind.Modular);
                Assert.That(result.Ok, Is.True,
                    $"modular entry '{entry.id}' failed import check: {string.Join("; ", result.Errors)}");
            }
        }

        [Test]
        public void A66b_Renders_Modular_Gallery_To_Review_Png()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Assert.Ignore("No graphics device in this run; render skipped.");
                return;
            }

            var data = GalleryData.Load(GalleryData.GalleryDataPath);
            var modularData = new GalleryData();
            modularData.entries.AddRange(data.entries.Where(e =>
                string.Equals(e.kind, "modular", System.StringComparison.OrdinalIgnoreCase)));
            Assert.That(modularData.entries.Count, Is.GreaterThanOrEqualTo(10));

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GallerySceneBuilder.Populate(scene, modularData);

            var stills = GalleryStillPlanner.Modular(scene, modularData);
            var dir    = Path.Combine(Path.GetDirectoryName(Application.dataPath), "docs", "review", "A6.6b");
            var paths  = GalleryStillRenderer.Render(scene, stills, dir);

            Assert.That(paths.Length, Is.EqualTo(stills.Count));
            foreach (var path in paths)
            {
                FileAssert.Exists(path);
                Assert.That(new FileInfo(path).Length, Is.GreaterThan(1000), "render PNG must contain real pixels");
            }
        }

        // ── 6. A6.8a: ground surfaces (cobblestone, mud, dirt) ───────────────────

        /// <summary>
        /// A6.8a anchor: cobblestone, brown_mud_dry and dirt_floor entries in the gallery pass G8.0's import check.
        /// </summary>
        [Test]
        public void Ground_Gallery_Entries_Pass_Import_Check()
        {
            var data = GalleryData.Load(GalleryData.GalleryDataPath);
            var ground = data.entries.Where(e =>
                string.Equals(e.kind, "ground", System.StringComparison.OrdinalIgnoreCase)).ToList();

            Assert.That(ground.Count, Is.GreaterThanOrEqualTo(3),
                "gallery must contain at least 3 ground entries (cobblestone, mud, dirt from A6.8a)");

            foreach (var entry in ground)
            {
                var result = EnvironmentImportCheck.Check(entry.path, AssetKind.Ground);
                Assert.That(result.Ok, Is.True,
                    $"ground entry '{entry.id}' failed import check: {string.Join("; ", result.Errors)}");
            }
        }

        [Test]
        public void A68a_Renders_Ground_Gallery_To_Review_Png()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Assert.Ignore("No graphics device in this run; render skipped.");
                return;
            }

            var data = GalleryData.Load(GalleryData.GalleryDataPath);
            var groundData = new GalleryData();
            groundData.entries.AddRange(data.entries.Where(e =>
                string.Equals(e.kind, "ground", System.StringComparison.OrdinalIgnoreCase)));
            Assert.That(groundData.entries.Count, Is.GreaterThanOrEqualTo(3));

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GallerySceneBuilder.Populate(scene, groundData);

            var stills = GalleryStillPlanner.Ground(scene, groundData);
            var dir    = Path.Combine(Path.GetDirectoryName(Application.dataPath), "docs", "review", "A6.8a");
            var paths  = GalleryStillRenderer.Render(scene, stills, dir);

            Assert.That(paths.Length, Is.EqualTo(stills.Count));
            foreach (var path in paths)
            {
                FileAssert.Exists(path);
                Assert.That(new FileInfo(path).Length, Is.GreaterThan(1000), "render PNG must contain real pixels");
            }
        }

        // ── 7. A6.8b: grass ground tile, trees and bushes ────────────────────────

        /// <summary>
        /// A6.8b anchor: leafy_grass, quiver trees and shrubs in the gallery pass G8.0's vegetation check.
        /// At least 4 entries covering 1 grass tile (ground kind), 2 trees and 2 bushes (vegetation kind).
        /// </summary>
        [Test]
        public void A68b_Vegetation_Gallery_Entries_Pass_Import_Check()
        {
            var data = GalleryData.Load(GalleryData.GalleryDataPath);
            var veg = data.entries.Where(e =>
                string.Equals(e.kind, "vegetation", System.StringComparison.OrdinalIgnoreCase)).ToList();
            var ground = data.entries.Where(e =>
                string.Equals(e.kind, "ground", System.StringComparison.OrdinalIgnoreCase)).ToList();

            Assert.That(veg.Count, Is.GreaterThanOrEqualTo(4),
                "gallery must contain at least 4 vegetation entries (2 trees + 2 bushes from A6.8b)");
            Assert.That(ground.Any(e => e.id == GrassTileId), Is.True,
                "gallery must contain a leafy_grass ground entry (A6.8b grass tile)");
            Assert.That(ground.Any(e => e.id == "grass_ground"), Is.False,
                "grass_ground was replaced by leafy_grass (A6.8a review: too muddy)");

            foreach (var entry in veg)
            {
                var result = EnvironmentImportCheck.Check(entry.path, AssetKind.Vegetation);
                Assert.That(result.Ok, Is.True,
                    $"vegetation entry '{entry.id}' failed import check: {string.Join("; ", result.Errors)}");
            }

            var grassEntry = ground.First(e => e.id == GrassTileId);
            var grassResult = EnvironmentImportCheck.Check(grassEntry.path, AssetKind.Ground);
            Assert.That(grassResult.Ok, Is.True,
                $"{GrassTileId} failed import check: {string.Join("; ", grassResult.Errors)}");
        }

        /// <summary>The grass tile's normal map must be imported as a normal map, not as a colour texture.</summary>
        [Test]
        public void A68a_Grass_Tile_Normal_Map_Is_Imported_As_NormalMap()
        {
            var normalPath = $"Assets/Art/Ground/{GrassTileId}/{GrassTileId}_nor_gl_2k.jpg";
            var importer = AssetImporter.GetAtPath(normalPath) as TextureImporter;
            Assert.That(importer, Is.Not.Null, $"{normalPath} must exist and be a texture");
            Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.NormalMap));

            var albedoPath = $"Assets/Art/Ground/{GrassTileId}/{GrassTileId}_diff_2k.jpg";
            var albedo = AssetImporter.GetAtPath(albedoPath) as TextureImporter;
            Assert.That(albedo, Is.Not.Null, $"{albedoPath} must exist and be a texture");
            Assert.That(albedo.sRGBTexture, Is.True, "albedo is a colour map");
        }

        [Test]
        public void A68b_Renders_Vegetation_Gallery_To_Review_Png()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Assert.Ignore("No graphics device in this run; render skipped.");
                return;
            }

            var data = GalleryData.Load(GalleryData.GalleryDataPath);
            var vegData = new GalleryData();
            vegData.entries.AddRange(data.entries.Where(e =>
                string.Equals(e.kind, "vegetation", System.StringComparison.OrdinalIgnoreCase)));
            Assert.That(vegData.entries.Count, Is.GreaterThanOrEqualTo(4));

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GallerySceneBuilder.Populate(scene, vegData);

            var stills = GalleryStillPlanner.Vegetation(scene, vegData);
            var dir    = Path.Combine(Path.GetDirectoryName(Application.dataPath), "docs", "review", "A6.8b");
            var paths  = GalleryStillRenderer.Render(scene, stills, dir);

            Assert.That(paths.Length, Is.EqualTo(stills.Count));
            foreach (var path in paths)
            {
                FileAssert.Exists(path);
                Assert.That(new FileInfo(path).Length, Is.GreaterThan(1000), "render PNG must contain real pixels");
            }
        }

        // ── 8. L6.4: LOD0-only triangle count for vegetation ──────────────────────

        [Test]
        public void Vegetation_With_Lods_Counts_Only_Lod0_Meshes()
        {
            var root = MakeLodModel(3000, 2000, 1500);
            try
            {
                Assert.That(EnvironmentImportCheck.CountTriangles(root, AssetKind.Vegetation), Is.EqualTo(3000),
                    "a vegetation model with LODs counts only the *_LOD0 meshes");
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void Other_Kinds_Count_Every_Mesh_Even_When_Named_Lod()
        {
            var root = MakeLodModel(3000, 2000, 1500);
            try
            {
                foreach (var kind in new[] { AssetKind.Modular, AssetKind.Prop, AssetKind.Ground })
                    Assert.That(EnvironmentImportCheck.CountTriangles(root, kind), Is.EqualTo(6500),
                        $"{kind} counts every mesh as before");
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void Vegetation_Without_Lods_Counts_Every_Mesh()
        {
            var root = new GameObject("plain_tree");
            try
            {
                AddMeshChild(root, "trunk", 1200);
                AddMeshChild(root, "crown", 800);
                Assert.That(EnvironmentImportCheck.CountTriangles(root, AssetKind.Vegetation), Is.EqualTo(2000));
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void Vegetation_Limit_Stays_5000()
        {
            Assert.That(EnvironmentImportCheck.TriangleBudgets[AssetKind.Vegetation], Is.EqualTo(5000));
            var root = MakeLodModel(5001, 100);
            try
            {
                Assert.That(EnvironmentImportCheck.CountTriangles(root, AssetKind.Vegetation), Is.EqualTo(5001),
                    "LOD0 alone over the limit is still counted in full");
            }
            finally { Object.DestroyImmediate(root); }
        }

        static GameObject MakeLodModel(params int[] trianglesPerLod)
        {
            var root = new GameObject("tree");
            for (var i = 0; i < trianglesPerLod.Length; i++)
                AddMeshChild(root, $"tree_LOD{i}", trianglesPerLod[i]);
            return root;
        }

        static void AddMeshChild(GameObject parent, string name, int triangles)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent.transform, false);
            var mesh = new Mesh { name = name };
            mesh.vertices = new[] { Vector3.zero, Vector3.right, Vector3.up };
            mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.up };
            var idx = new int[triangles * 3];
            for (var i = 0; i < triangles; i++) { idx[i * 3] = 0; idx[i * 3 + 1] = 1; idx[i * 3 + 2] = 2; }
            mesh.triangles = idx;
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            child.AddComponent<MeshRenderer>();
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        static string BuildSignature(GalleryData data)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GallerySceneBuilder.Populate(scene, data);
            return Signature(scene);
        }

        static string Signature(Scene scene)
        {
            var sb = new StringBuilder();
            foreach (var root in scene.GetRootGameObjects()
                         .OrderBy(g => g.name, System.StringComparer.Ordinal))
                AppendObject(sb, root, 0);
            return sb.ToString();
        }

        static void AppendObject(StringBuilder sb, GameObject go, int depth)
        {
            var t = go.transform;
            sb.Append(new string(' ', depth * 2)).Append(go.name)
              .Append("|c:").Append(ComponentTypes(go))
              .Append("|p:").Append(Fmt(t.localPosition))
              .Append("|r:").Append(Fmt(t.localEulerAngles))
              .Append("|s:").Append(Fmt(t.localScale))
              .Append('\n');
            foreach (Transform child in Enumerable.Range(0, t.childCount)
                         .Select(t.GetChild).OrderBy(c => c.name, System.StringComparer.Ordinal))
                AppendObject(sb, child.gameObject, depth + 1);
        }

        static string ComponentTypes(GameObject go) =>
            string.Join(",", go.GetComponents<Component>()
                .Where(c => c != null)
                .Select(c => c.GetType().FullName)
                .OrderBy(n => n, System.StringComparer.Ordinal));

        static string Fmt(Vector3 v) => string.Format(CultureInfo.InvariantCulture,
            "({0:F4},{1:F4},{2:F4})", v.x, v.y, v.z);
    }
}
