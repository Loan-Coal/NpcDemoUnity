using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace NpcDemo.Editor.SceneBuild
{
    /// <summary>
    /// The world layout read from <c>Assets/Game/Data/layout.json</c>: the greybox locations and the door
    /// triggers between them. A plain serializable DTO for <see cref="JsonUtility"/>, so its public fields and
    /// mutability are the intentional boundary shape; the scene is built from it by
    /// <see cref="WorldSceneBuilder"/> and never hand-edited (D-003).
    /// </summary>
    [Serializable]
    public sealed class WorldLayout
    {
        /// <summary>Project-relative path of the layout data the builder reads.</summary>
        public const string LayoutPath = "Assets/Game/Data/layout.json";

        /// <summary>The greybox rooms, in authoring order.</summary>
        public List<Location> locations = new();

        /// <summary>One greybox room: an axis-aligned box centred at <see cref="position"/>.</summary>
        [Serializable]
        public sealed class Location
        {
            /// <summary>Stable id matching a seed location (e.g. <c>loc_tavern</c>).</summary>
            public string id;

            /// <summary>Id of the village this location belongs to (e.g. <c>thornfield</c>); more villages are
            /// data, not code (ART-DEC-001, G2.4).</summary>
            public string village;

            /// <summary>Human-readable name for subtitles and the journal.</summary>
            public string displayName;

            /// <summary>True for the tavern back room, which never advances the clock (G2.3).</summary>
            public bool backRoom;

            /// <summary>Subtitle shown to the player on arrival (G2.3); empty for the back room and
            /// locations without an authored line.</summary>
            public string arrivalLine;

            /// <summary>World-space centre of the room footprint.</summary>
            public Vector3 position;

            /// <summary>Room extents: width (x), height (y), depth (z).</summary>
            public Vector3 size;

            /// <summary>Where the player stands on entering the room; inside the footprint.</summary>
            public Vector3 spawn;

            /// <summary>The door trigger volumes leading out of the room.</summary>
            public List<Door> doors = new();

            /// <summary>Gallery assets placed in the room, positions relative to the room centre.</summary>
            public List<Placement> placements = new();
        }

        /// <summary>One art asset from <c>art_gallery.json</c> placed in a room.</summary>
        [Serializable]
        public sealed class Placement
        {
            /// <summary>Id of the gallery entry to instantiate.</summary>
            public string assetId;

            /// <summary>Position relative to the room centre.</summary>
            public Vector3 position;

            /// <summary>Rotation about the vertical axis, in degrees.</summary>
            public float rotationY;
        }

        /// <summary>A trigger volume linking two locations; the player crosses it to travel.</summary>
        [Serializable]
        public sealed class Door
        {
            /// <summary>Stable id of the door (e.g. <c>door_tavern_market</c>).</summary>
            public string id;

            /// <summary>Id of the location this door leads to.</summary>
            public string to;

            /// <summary>World-space centre of the trigger volume.</summary>
            public Vector3 position;

            /// <summary>Trigger volume extents.</summary>
            public Vector3 size;
        }

        /// <summary>
        /// Reads and parses the layout JSON at <paramref name="path"/> (project-relative). Throws when the file
        /// is missing or declares no locations, so a broken layout fails loudly at build time.
        /// </summary>
        public static WorldLayout Load(string path)
        {
            if (!File.Exists(path))
            {
                throw new FileNotFoundException($"WorldLayout: layout file not found at {path}");
            }

            var layout = JsonUtility.FromJson<WorldLayout>(File.ReadAllText(path));
            if (layout?.locations == null || layout.locations.Count == 0)
            {
                throw new InvalidOperationException($"WorldLayout: {path} declares no locations");
            }

            return layout;
        }
    }
}
