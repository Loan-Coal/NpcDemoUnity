using UnityEngine;

namespace NpcDemo.Presentation
{
    /// <summary>Sits on a door trigger: when the player enters, asks <see cref="WorldTravel"/> to go to
    /// <see cref="DestinationId"/>.</summary>
    public sealed class TravelDoor : MonoBehaviour
    {
        const string PlayerTag = "Player";

        [SerializeField] string _destinationId = string.Empty;

        /// <summary>Id of the location this door leads to.</summary>
        public string DestinationId
        {
            get => _destinationId;
            set => _destinationId = value;
        }

        void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag(PlayerTag)) return;
            var travel = FindFirstObjectByType<WorldTravel>();
            if (travel != null) travel.GoTo(_destinationId, other.gameObject);
        }
    }
}
