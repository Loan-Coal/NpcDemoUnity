using UnityEngine;

namespace NpcDemo.Presentation
{
    /// <summary>Binds a character body prefab to an NPC marker: locates the player by tag and
    /// feeds the look-at target to the NpcAnimator each frame.</summary>
    [RequireComponent(typeof(NpcAnimator))]
    public sealed class NpcBody : MonoBehaviour
    {
        NpcAnimator _npcAnimator;
        Transform _player;

        void Awake()
        {
            _npcAnimator = GetComponent<NpcAnimator>();
        }

        void Start()
        {
            var playerGo = GameObject.FindWithTag("Player");
            if (playerGo != null)
            {
                _player = playerGo.transform;
                _npcAnimator.LookAtTarget = _player;
            }
        }

        void Update()
        {
            if (_player != null) return;

            var playerGo = GameObject.FindWithTag("Player");
            if (playerGo == null) return;

            _player = playerGo.transform;
            _npcAnimator.LookAtTarget = _player;
        }

        /// <summary>Current body state; delegates to the NpcAnimator.</summary>
        public NpcBodyState State
        {
            get => _npcAnimator.State;
            set => _npcAnimator.State = value;
        }
    }
}
