using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace NpcDemo.Editor.SceneBuild
{
    /// <summary>
    /// U3: turns each asset folder's materials.json into URP Lit material assets (one per slot the FBX exports)
    /// and remaps the FBX's material slots to them through the ModelImporter, so everything that loads the FBX
    /// directly gets textured materials. Deterministic: GUIDs are kept and a second run changes nothing.
    /// </summary>
    public static class AssetMaterialBuilder
    {
        public const string ArtRoot = "Assets/Art";
        public const string MaterialsFolder = "Materials";
        const string MaterialExt = ".mat";
        const string MaskSuffix = "_mask";

        /// <summary>Builds the materials of every asset folder under <see cref="ArtRoot"/>.</summary>
        [MenuItem("NpcDemo/Build/Asset Materials")]
        public static void Build() =>
            Build(AllManifests());

        /// <summary>Paths of every materials.json under <see cref="ArtRoot"/>, in a fixed order.</summary>
        static List<string> AllManifests() =>
            Directory.GetFiles(ArtRoot, MaterialsManifest.FileName, SearchOption.AllDirectories)
                .Select(p => p.Replace('\\', '/')).OrderBy(p => p, StringComparer.Ordinal).ToList();

        /// <summary>Builds the materials of the asset folders that hold these materials.json files.</summary>
        public static void Build(IReadOnlyCollection<string> manifests)
        {
            foreach (var path in manifests)
                BuildAsset(MaterialsManifest.Load(path));
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[AssetMaterialBuilder] built materials for {manifests.Count} asset(s).");
        }

        /// <summary>Unity CLI: <c>-executeMethod NpcDemo.Editor.SceneBuild.AssetMaterialBuilder.BuildCli</c>.</summary>
        public static void BuildCli() => Build();

        /// <summary>Asset path of the material for <paramref name="slot"/> in <paramref name="dir"/>.</summary>
        public static string MaterialPath(string dir, string slot) =>
            $"{dir}/{MaterialsFolder}/{SafeName(slot)}{MaterialExt}";

        public static string SafeName(string slot) =>
            string.Concat(slot.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));

        static void BuildAsset(MaterialsManifest manifest)
        {
            var fbx = FindModel(manifest.Directory);
            var importer = (ModelImporter)AssetImporter.GetAtPath(fbx);
            var names = ModelMaterialNames(fbx, importer);
            var unknown = names.Where(n => manifest.Find(n) == null).ToList();
            if (unknown.Count > 0)
                throw new InvalidDataException(
                    $"{fbx}: material(s) [{string.Join(", ", unknown)}] have no slot in {MaterialsManifest.FileName}");
            Directory.CreateDirectory($"{manifest.Directory}/{MaterialsFolder}");
            var built = names.ToDictionary(n => n, n => BuildMaterial(manifest, manifest.Find(n)));
            Remap(importer, built);
        }

        static string FindModel(string dir)
        {
            var models = Directory.GetFiles(dir, "*.fbx", SearchOption.TopDirectoryOnly);
            if (models.Length != 1)
                throw new InvalidDataException($"{dir}: expected exactly one .fbx, found {models.Length}");
            return models[0].Replace('\\', '/');
        }

        static List<string> ModelMaterialNames(string fbx, ModelImporter importer)
        {
            var embedded = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Material>().Select(m => m.name);
            var remapped = importer.GetExternalObjectMap()
                .Where(kv => kv.Key.type == typeof(Material)).Select(kv => kv.Key.name);
            return embedded.Concat(remapped).Distinct().OrderBy(n => n, StringComparer.Ordinal).ToList();
        }

        static Material BuildMaterial(MaterialsManifest manifest, SlotSpec slot)
        {
            var inputs = ResolveInputs(manifest, slot);
            var path = MaterialPath(manifest.Directory, slot.Name);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(LitMaterialWriter.FindShader());
                AssetDatabase.CreateAsset(mat, path);
            }
            LitMaterialWriter.Apply(mat, inputs);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static LitMaterialInputs ResolveInputs(MaterialsManifest manifest, SlotSpec slot)
        {
            var surface = ChooseSurface(manifest, slot);
            var inputs = new LitMaterialInputs
            {
                BaseColor = slot.Has(SlotSpec.Base) ? Color.white : slot.BaseColor,
                Metallic = slot.MetallicScalar,
                Smoothness = 1f - slot.RoughnessScalar,
                Surface = surface,
                BaseMap = ImportMap(manifest, slot, SlotSpec.Base, MapKind.Color, surface == SurfaceKind.Cutout),
                NormalMap = ImportMap(manifest, slot, SlotSpec.Normal, MapKind.Normal, false),
            };
            inputs.MaskMap = BuildMask(manifest, slot);
            inputs.MaskHasOcclusion = slot.Has(SlotSpec.Arm);
            return inputs;
        }

        static Texture2D ImportMap(MaterialsManifest m, SlotSpec slot, string kind, MapKind mapKind, bool alpha)
        {
            var rel = slot.Map(kind);
            return rel == null ? null : MaterialTextureImport.Configure(MapPath(m, slot, rel), mapKind, alpha);
        }

        static string MapPath(MaterialsManifest m, SlotSpec slot, string rel)
        {
            var path = $"{m.Directory}/{rel}";
            if (!File.Exists(path))
                throw new FileNotFoundException($"{m.Directory}: slot '{slot.Name}' lists missing file '{rel}'");
            return path;
        }

        static SurfaceKind ChooseSurface(MaterialsManifest manifest, SlotSpec slot)
        {
            if (slot.Transmission > 0f) return SurfaceKind.Glass;
            if (!slot.Has(SlotSpec.Alpha) || !slot.Has(SlotSpec.Base)) return SurfaceKind.Opaque;
            var pixels = TexturePixels.Read(MapPath(manifest, slot, slot.Map(SlotSpec.Base)), out _, out _);
            return TexturePixels.HasTransparentTexels(pixels, LitMaterialWriter.CutoutThreshold)
                ? SurfaceKind.Cutout : SurfaceKind.Opaque;
        }

        static Texture2D BuildMask(MaterialsManifest manifest, SlotSpec slot)
        {
            bool arm = slot.Has(SlotSpec.Arm);
            if (!arm && !slot.Has(SlotSpec.Roughness)) return null;
            var source = MapPath(manifest, slot, slot.Map(arm ? SlotSpec.Arm : SlotSpec.Roughness));
            var pixels = TexturePixels.Read(source, out int w, out int h);
            var packed = arm
                ? MaskMapPacker.FromArm(pixels)
                : MaskMapPacker.FromRoughness(pixels, (byte)Mathf.RoundToInt(slot.MetallicScalar * 255f));
            var path = $"{manifest.Directory}/{MaterialsFolder}/{SafeName(slot.Name)}{MaskSuffix}.png";
            TexturePixels.WritePngIfChanged(path, packed, w, h);
            return MaterialTextureImport.Configure(path, MapKind.Mask);
        }

        static void Remap(ModelImporter importer, Dictionary<string, Material> built)
        {
            var current = importer.GetExternalObjectMap();
            bool changed = false;
            foreach (var kv in built)
            {
                var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key);
                if (current.TryGetValue(id, out var existing) && existing == kv.Value) continue;
                importer.AddRemap(id, kv.Value);
                changed = true;
            }
            if (changed) importer.SaveAndReimport();
        }
    }
}
