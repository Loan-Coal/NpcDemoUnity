using NpcDemo.Editor.SceneBuild;
using NUnit.Framework;
using UnityEngine;

namespace NpcDemo.Tests.EditMode
{
    /// <summary>The world layout data is complete: every greybox room has a spawn point and a way out.</summary>
    public class LayoutTests
    {
        private static bool InFootprint(Vector3 point, Vector3 centre, Vector3 size)
        {
            const float tolerance = 0.001f;
            return Mathf.Abs(point.x - centre.x) <= size.x / 2f + tolerance &&
                   Mathf.Abs(point.z - centre.z) <= size.z / 2f + tolerance;
        }

        [Test]
        public void Every_Location_Has_A_Spawn_And_Exit()
        {
            var layout = WorldLayout.Load(WorldLayout.LayoutPath);

            Assert.That(layout.locations, Is.Not.Empty, "the layout declares at least one location");
            foreach (var loc in layout.locations)
            {
                Assert.That(loc.id, Is.Not.Null.And.Not.Empty, "every location has an id");
                Assert.That(InFootprint(loc.spawn, loc.position, loc.size), Is.True,
                    $"{loc.id} spawn is inside the room footprint");
                Assert.That(loc.doors, Is.Not.Empty, $"{loc.id} has at least one exit door");
                foreach (var door in loc.doors)
                {
                    Assert.That(door.to, Is.Not.Null.And.Not.Empty, $"{loc.id} door {door.id} names a destination");
                }
            }
        }

        [Test]
        public void Every_Location_Belongs_To_A_Village()
        {
            var layout = WorldLayout.Load(WorldLayout.LayoutPath);

            Assert.That(layout.locations, Is.Not.Empty, "the layout declares at least one location");
            foreach (var loc in layout.locations)
            {
                Assert.That(loc.village, Is.Not.Null.And.Not.Empty, $"{loc.id} declares a village");
            }
        }
    }
}
