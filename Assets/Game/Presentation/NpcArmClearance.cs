using System;
using UnityEngine;

namespace NpcDemo.Presentation
{
    /// <summary>
    /// Per-state hand clearance: how far (metres) each hand is held off the pose a library clip gives it, because a
    /// clip made for a slim mannequin presses the hands into a thicker body's clothing. Read from
    /// <c>Resources/NpcArmClearance.json</c>; <c>outward</c> is away from the body's midline (mirrored per hand),
    /// <c>up</c> and <c>forward</c> are along the body. A state not listed has no clearance.
    /// </summary>
    public static class NpcArmClearance
    {
        public const string ResourceName = "NpcArmClearance";

        [Serializable] sealed class Offset { public float outward, up, forward; }
        [Serializable] sealed class Entry { public string state; public Offset left = new Offset(), right = new Offset(); }
        [Serializable] sealed class File { public Entry[] states = Array.Empty<Entry>(); }

        /// <summary>The clearance of the two hands, each as (outward, up, forward) in metres.</summary>
        public readonly struct Hands
        {
            public readonly Vector3 Left, Right;
            public Hands(Vector3 left, Vector3 right) { Left = left; Right = right; }
            public static Hands MoveTowards(Hands from, Hands to, float maxDelta) =>
                new Hands(Vector3.MoveTowards(from.Left, to.Left, maxDelta), Vector3.MoveTowards(from.Right, to.Right, maxDelta));
        }

        static Hands[] _byState;

        /// <summary>The clearance of a state; none when the state has none.</summary>
        public static Hands For(NpcBodyState state)
        {
            _byState ??= Load();
            return _byState[(int)state];
        }

        static Vector3 ToVector(Offset o) => new Vector3(o.outward, o.up, o.forward);

        static Hands[] Load()
        {
            var table = new Hands[Enum.GetValues(typeof(NpcBodyState)).Length];
            var text = Resources.Load<TextAsset>(ResourceName);
            if (text == null)
            {
                Debug.LogError($"[NpcArmClearance] Resources/{ResourceName}.json is missing; hands get no clearance.");
                return table;
            }
            foreach (var e in JsonUtility.FromJson<File>(text.text).states)
            {
                if (!Enum.TryParse<NpcBodyState>(e.state, out var state))
                    Debug.LogError($"[NpcArmClearance] unknown state '{e.state}' in {ResourceName}.json; ignored.");
                else
                    table[(int)state] = new Hands(ToVector(e.left), ToVector(e.right));
            }
            return table;
        }
    }
}
