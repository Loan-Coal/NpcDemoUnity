using UnityEngine;

namespace NpcDemo.Presentation
{
    /// <summary>Marks a game object as an NPC that the player can interact with.</summary>
    public sealed class NpcMarker : MonoBehaviour
    {
        [SerializeField] string _npcId = string.Empty;

        public string NpcId
        {
            get => _npcId;
            set => _npcId = value;
        }
    }
}
