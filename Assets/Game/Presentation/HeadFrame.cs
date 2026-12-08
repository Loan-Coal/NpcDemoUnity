using UnityEngine;

namespace NpcDemo.Presentation
{
    /// <summary>Where a character's head is: its centre, chin-to-crown height, and the horizontal direction the face points.</summary>
    public readonly struct HeadFrame
    {
        public readonly Vector3 Centre;
        public readonly float Height;
        public readonly Vector3 Forward;

        public HeadFrame(Vector3 centre, float height, Vector3 forward)
        {
            Centre = centre; Height = height; Forward = forward;
        }
    }
}
