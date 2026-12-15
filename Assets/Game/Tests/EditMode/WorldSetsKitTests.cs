using System.IO;
using System.Linq;
using NpcDemo.Editor.SceneBuild;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NpcDemo.Tests.EditMode
{
    /// <summary>G8.1: the four sets and the village exterior are dressed with kit pieces and props named in
    /// layout.json, and the builder places every one of them.</summary>
    public class WorldSetsKitTests
    {
        const string ReviewDir = "docs/review/G8.1";
        const string CastleDoorId = "large_castle_door";
        const string WagonId = "prop_wagon";
        const string VillageHubId = "loc_village_hub";
        const string KindModular = "modular";
        const string KindProp = "prop";
        const string KindVegetation = "vegetation";

        static readonly string[] SetIds =
        {
            "loc_tavern", "loc_tavern_backroom", "loc_market_square", "loc_guard_barracks", VillageHubId,
        };

        static string KindOf(GalleryData gallery, string assetId) =>
            gallery.entries.Single(e => e.id == assetId).kind;

        [TestCaseSource(nameof(SetIds))]
        public void Set_Layout_Names_Kit_Pieces_And_Props(string locationId)
        {
            var layout = WorldLayout.Load(WorldLayout.LayoutPath);
            var gallery = GalleryData.Load(GalleryData.GalleryDataPath);

            var loc = layout.locations.Single(l => l.id == locationId);
            var kinds = loc.placements.Select(p => KindOf(gallery, p.assetId)).ToArray();

            Assert.That(kinds, Contains.Item(KindModular), $"{locationId} places at least one kit piece");
            Assert.That(kinds, Contains.Item(KindProp), $"{locationId} places at least one prop");
        }

        [Test]
        public void Village_Exterior_Names_Vegetation()
        {
            var layout = WorldLayout.Load(WorldLayout.LayoutPath);
            var gallery = GalleryData.Load(GalleryData.GalleryDataPath);

            var hub = layout.locations.Single(l => l.id == VillageHubId);

            Assert.That(hub.placements.Select(p => KindOf(gallery, p.assetId)), Contains.Item(KindVegetation),
                "the village exterior places vegetation");
        }

        [Test]
        public void Layout_Names_The_Wagon_And_The_Castle_Door()
        {
            var layout = WorldLayout.Load(WorldLayout.LayoutPath);

            var ids = layout.locations.SelectMany(l => l.placements).Select(p => p.assetId).ToArray();

            Assert.That(ids, Contains.Item(WagonId), "a set places the wagon");
            Assert.That(ids, Contains.Item(CastleDoorId), "a set places the castle door");
        }

        [Test]
        public void Builder_Places_Every_Named_Piece_Once_Per_Placement()
        {
            var layout = WorldLayout.Load(WorldLayout.LayoutPath);
            var gallery = GalleryData.Load(GalleryData.GalleryDataPath);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            WorldSceneBuilder.Populate(scene, layout);

            var roots = SceneManager.GetActiveScene().GetRootGameObjects();
            foreach (var loc in layout.locations.Where(l => l.placements.Count > 0))
            {
                var room = roots.Single(g => g.name == loc.id);
                var placedPaths = room.GetComponentsInChildren<Transform>(true)
                    .Select(t => t.gameObject)
                    .Where(PrefabUtility.IsOutermostPrefabInstanceRoot)
                    .Select(g => AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromOriginalSource(g)))
                    .ToArray();
                foreach (var group in loc.placements.GroupBy(p => p.assetId))
                {
                    var path = gallery.entries.Single(e => e.id == group.Key).path;
                    Assert.That(placedPaths.Count(p => p == path), Is.EqualTo(group.Count()),
                        $"{loc.id} holds {group.Count()} instance(s) of {group.Key}");
                }
            }
        }

        [TestCaseSource(nameof(SetIds))]
        public void Review_Render_Exists_Per_Set(string locationId)
        {
            var render = Path.Combine(ReviewDir, locationId + ".png");

            Assert.That(File.Exists(render), Is.True, $"{render} exists");
        }
    }
}
