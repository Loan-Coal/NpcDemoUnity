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
        Quaternion _firstRotation;
        Quaternion _targetRotation;
        float _firstLookAtHeight;
        bool _turning;
        float _turnElapsed;

        const float TurnDegreesPerSecond = 300f;
        const float MaxTurnStepSeconds = 1f / 30f;
        const float TurnRampSeconds = 0.2f;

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

        /// <summary>Starts a dialogue: the body turns on the spot to face the player and the head looks at the camera.
        /// Returns the turn in degrees about the vertical, so the camera can frame the face as it will be.</summary>
        public float BeginDialogue(Transform player, Transform camera)
        {
            var root = transform.root;
            _firstRotation = root.rotation;
            var toPlayer = Vector3.ProjectOnPlane(player.position - root.position, Vector3.up);
            float yaw = toPlayer.sqrMagnitude > 1e-6f
                ? Vector3.SignedAngle(_npcAnimator.Facing, toPlayer, Vector3.up)
                : 0f;
            _targetRotation = Quaternion.AngleAxis(yaw, Vector3.up) * _firstRotation;
            _turning = true;
            _turnElapsed = 0f;
            _firstLookAtHeight = _npcAnimator.LookAtHeight;
            _npcAnimator.LookAtTarget = camera;
            _npcAnimator.LookAtHeight = 0f;
            return yaw;
        }

        /// <summary>Ends a dialogue: the body turns back to its first direction and the head looks at the player again.</summary>
        public void EndDialogue()
        {
            _targetRotation = _firstRotation;
            _turnElapsed = 0f;
            _npcAnimator.LookAtTarget = _player;
            _npcAnimator.LookAtHeight = _firstLookAtHeight;
        }

        void Update()
        {
            if (_turning)
            {
                float step = Mathf.Min(Time.deltaTime, MaxTurnStepSeconds);
                _turnElapsed += step;
                float ramp = Mathf.Clamp01(_turnElapsed / TurnRampSeconds);
                transform.root.rotation = Quaternion.RotateTowards(transform.root.rotation, _targetRotation,
                    TurnDegreesPerSecond * ramp * step);
            }
            if (_player != null) return;

            var playerGo = GameObject.FindWithTag("Player");
            if (playerGo == null) return;

            _player = playerGo.transform;
            if (!_turning) _npcAnimator.LookAtTarget = _player;
        }

        /// <summary>Current body state; delegates to the NpcAnimator.</summary>
        public NpcBodyState State
        {
            get => _npcAnimator.State;
            set => _npcAnimator.State = value;
        }
    }
}
