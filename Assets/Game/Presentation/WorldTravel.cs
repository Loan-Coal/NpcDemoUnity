using System;
using System.Collections.Generic;
using NpcDemo.Game;
using UnityEngine;

namespace NpcDemo.Presentation
{
    /// <summary>Moves the player to a destination's spawn, then advances the clock without waiting for the
    /// engine. A failed clock call is logged as a warning.</summary>
    public sealed class WorldTravel : MonoBehaviour
    {
        const float SpawnLift = 0.1f;

        [Serializable]
        public sealed class Destination
        {
            public string Id = string.Empty;
            public bool BackRoom;
            public string ArrivalLine = string.Empty;
            public Transform? Spawn;
        }

        [SerializeField] string _startLocationId = string.Empty;
        [SerializeField] List<Destination> _destinations = new();
        [SerializeField] ArrivalSubtitle? _subtitle;
        [SerializeField] LocationLights? _lights;

        WorldClock? _clock;
        (string id, GameObject player)? _pending;
        int _pendingFrame;

        public string StartLocationId
        {
            get => _startLocationId;
            set => _startLocationId = value;
        }

        public List<Destination> Destinations => _destinations;

        public ArrivalSubtitle? Subtitle
        {
            get => _subtitle;
            set => _subtitle = value;
        }

        public LocationLights? Lights
        {
            get => _lights;
            set => _lights = value;
        }

        void Start()
        {
            if (_lights != null) _lights.Show(_startLocationId);
        }

        /// <summary>Queues a teleport of <paramref name="player"/> to the spawn of <paramref name="destinationId"/>, done in the frame's LateUpdate.</summary>
        public void GoTo(string destinationId, GameObject player)
        {
            _pending = (destinationId, player);
            _pendingFrame = Time.frameCount;
        }

        void LateUpdate()
        {
            if (_pending is not { } p || Time.frameCount <= _pendingFrame) return;
            _pending = null;
            Arrive(p.id, p.player);
        }

        void Arrive(string destinationId, GameObject player)
        {
            if (player == null) return;
            var dest = _destinations.Find(d => d.Id == destinationId);
            if (dest == null || dest.Spawn == null)
            {
                Debug.LogWarning($"WorldTravel: unknown destination '{destinationId}'");
                return;
            }
            if (_lights != null) _lights.Show(destinationId);
            Move(player, dest.Spawn.position + Vector3.up * SpawnLift);
            _ = AdvanceClockAsync(dest);
        }

        static void Move(GameObject player, Vector3 to)
        {
            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.transform.position = to;
            if (cc != null) cc.enabled = true;
        }

        WorldClock EnsureClock()
        {
            if (_clock != null) return _clock;
            var transport = PlayableSceneWiring.CreateTransport(PlayableSceneWiring.LoadConfig());
            _clock = new WorldClock(transport, _startLocationId);
            if (_subtitle != null) _subtitle.Bind(_clock);
            return _clock;
        }

        async System.Threading.Tasks.Task AdvanceClockAsync(Destination dest)
        {
            try
            {
                await EnsureClock().EnterLocationAsync(dest.Id, dest.BackRoom, dest.ArrivalLine);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"WorldTravel: clock advance for {dest.Id} failed: {e.Message}");
            }
        }
    }
}
