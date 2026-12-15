using UnityEngine;

namespace NpcDemo.Presentation
{
    /// <summary>Drives the Animator state machine for an NPC body: idle/walk/talk/think states,
    /// foot IK that keeps the soles out of the floor, and head look-at smoothly toward a world-space target.</summary>
    [RequireComponent(typeof(Animator))]
    public sealed class NpcAnimator : MonoBehaviour
    {
        static readonly int StateHash = Animator.StringToHash("State");
        const float LookAtRampSpeed = 2f;
        /// <summary>While thinking the gaze is lowered by this angle below the player (or below straight ahead when no
        /// one is near), which bows the head. An angle, not a height, so the distance does not change the bow.</summary>
        const float ThinkGazeLowerDegrees = 30f;
        const float AheadMetres = 1.5f, EyeHeight = 1.6f;   // where the gaze rests with no player; eye height of a standing body
        const float ClampWeight = 0.5f;
        const float PlantedHeight = 0.03f, LiftedHeight = 0.08f;   // sole height above ground: fully planted / fully free
        const float GroundProbeUp = 0.5f, GroundProbeDown = 1f;

        float _leftToeAboveSole, _rightToeAboveSole;
        readonly RaycastHit[] _hits = new RaycastHit[8];

        Animator _animator;
        float _lookWeight, _thinking;

        /// <summary>Current body state; set by game logic each frame.</summary>
        public NpcBodyState State { get; set; } = NpcBodyState.Idle;

        /// <summary>World-space look-at target (e.g. player Transform). Null disables look-at.</summary>
        public Transform LookAtTarget { get; set; }

        /// <summary>Height above the target's position that the head looks at: an eye height for a player's feet, 0 for a camera.</summary>
        public float LookAtHeight { get; set; } = EyeHeight;

        /// <summary>The way the body faces, flat.</summary>
        public Vector3 Facing => BodyForward();

        /// <summary>True when foot IK keeps the soles out of the floor (any state of a Humanoid body, Walk included). Set each Update.</summary>
        public bool IsFootIkActive { get; private set; }

        /// <summary>Smoothed look-at weight [0..1] ramped each Update toward the target presence.</summary>
        public float LookAtWeight { get; private set; }

        /// <summary>Smoothed [0..1] "thinking" value: lowers the gaze and keeps the head under look-at control in Think,
        /// with or without a player.</summary>
        public float Thinking => _thinking;

        void Awake()
        {
            _animator = GetComponent<Animator>();
            _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            _animator.applyRootMotion = false;   // the clips are in place; whoever moves the body does it through the transform
        }

        void Start()
        {
            if (!_animator.isHuman) return;
            _leftToeAboveSole = MeasureToeAboveSole(HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes, _animator.leftFeetBottomHeight);
            _rightToeAboveSole = MeasureToeAboveSole(HumanBodyBones.RightFoot, HumanBodyBones.RightToes, _animator.rightFeetBottomHeight);
        }

        void Update()
        {
            _animator.SetInteger(StateHash, (int)State);

            IsFootIkActive = State == NpcBodyState.Walk || _animator.isHuman;

            float target = LookAtTarget != null ? 1f : 0f;
            _lookWeight  = Mathf.MoveTowards(_lookWeight, target, Time.deltaTime * LookAtRampSpeed);
            LookAtWeight = _lookWeight;

            float thinking = State == NpcBodyState.Think ? 1f : 0f;
            _thinking = Mathf.MoveTowards(_thinking, thinking, Time.deltaTime * LookAtRampSpeed);
        }

        void OnAnimatorIK(int layerIndex)
        {
            if (layerIndex != 0) return;

            if (IsFootIkActive && _animator.isHuman)
                ApplyFootIk();

            ApplyLookAt();
        }

        void ApplyFootIk()
        {
            PlantFoot(AvatarIKGoal.LeftFoot, HumanBodyBones.LeftToes,
                _animator.leftFeetBottomHeight, _leftToeAboveSole);
            PlantFoot(AvatarIKGoal.RightFoot, HumanBodyBones.RightToes,
                _animator.rightFeetBottomHeight, _rightToeAboveSole);
        }

        /// <summary>Keeps one foot out of the ground while the animation has it down, and lets it go as the animation
        /// lifts it, so a swinging foot stays lifted. The sole is judged at the heel (ankle height minus the avatar's
        /// foot height) and at the toes, so a foot pitched onto its toes does not sink either. It only ever lifts: a
        /// foot the clip holds slightly above the floor is not dragged down, which would stretch the leg.</summary>
        void PlantFoot(AvatarIKGoal goal, HumanBodyBones toes, float soleBelowAnkle, float toeAboveSole)
        {
            var animated = _animator.GetIKPosition(goal);
            if (!TryFindGround(animated, out var hit))
            {
                _animator.SetIKPositionWeight(goal, 0f);
                _animator.SetIKRotationWeight(goal, 0f);
                return;
            }

            float lowestSole = animated.y - soleBelowAnkle;
            var toe = _animator.GetBoneTransform(toes);
            if (toe != null) lowestSole = Mathf.Min(lowestSole, toe.position.y - toeAboveSole);

            float soleHeight = lowestSole - hit.point.y;
            float plant = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(PlantedHeight, LiftedHeight, soleHeight));
            var target = animated + Vector3.up * Mathf.Max(0f, -soleHeight);
            var tilt = Quaternion.FromToRotation(Vector3.up, hit.normal);

            _animator.SetIKPositionWeight(goal, plant);
            _animator.SetIKPosition(goal, target);
            _animator.SetIKRotationWeight(goal, plant);
            _animator.SetIKRotation(goal, tilt * _animator.GetIKRotation(goal));
        }

        /// <summary>How far a toe bone sits above the sole of a flat foot, read from the pose the body starts in.</summary>
        float MeasureToeAboveSole(HumanBodyBones ankle, HumanBodyBones toes, float soleBelowAnkle)
        {
            var a = _animator.GetBoneTransform(ankle);
            var t = _animator.GetBoneTransform(toes);
            if (a == null || t == null) return 0f;
            return Mathf.Max(0f, t.position.y - (a.position.y - soleBelowAnkle));
        }

        /// <summary>The nearest surface below a foot that is not part of this body.</summary>
        bool TryFindGround(Vector3 foot, out RaycastHit ground)
        {
            int count = Physics.RaycastNonAlloc(foot + Vector3.up * GroundProbeUp, Vector3.down, _hits,
                GroundProbeUp + GroundProbeDown, ~0, QueryTriggerInteraction.Ignore);
            ground = default;
            float nearest = float.MaxValue;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                if (_hits[i].transform.IsChildOf(transform.root)) continue;
                if (_hits[i].distance >= nearest) continue;
                nearest = _hits[i].distance;
                ground = _hits[i];
                found = true;
            }
            return found;
        }

        void ApplyLookAt()
        {
            float weight = Mathf.Max(_lookWeight, _thinking);
            if (weight > 0.001f)
            {
                _animator.SetLookAtPosition(GazePoint());
                _animator.SetLookAtWeight(weight, 0f, weight, weight * 0.5f, ClampWeight);
            }
            else
            {
                _animator.SetLookAtWeight(0f);
            }
        }

        /// <summary>Where the head looks: at the player, or straight ahead with no one near, in both cases swung down by
        /// <see cref="ThinkGazeLowerDegrees"/> times the thinking value.</summary>
        Vector3 GazePoint()
        {
            var eye = transform.position + Vector3.up * EyeHeight;
            var aim = LookAtTarget != null
                ? LookAtTarget.position + Vector3.up * LookAtHeight
                : eye + BodyForward() * AheadMetres;
            var toAim = aim - eye;
            var lowered = Quaternion.AngleAxis(ThinkGazeLowerDegrees * _thinking, Vector3.Cross(Vector3.up, toAim)) * toAim;
            return eye + lowered;
        }

        /// <summary>The way the body faces, flat: the hips axis crossed with up, which holds
        /// whatever way the model's root axes point. Falls back to the root.</summary>
        Vector3 BodyForward()
        {
            var left = _animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            var right = _animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            if (left != null && right != null)
            {
                var across = right.position - left.position;
                across.y = 0f;
                var forward = Vector3.Cross(across, Vector3.up);
                if (forward.sqrMagnitude > 1e-6f) return forward.normalized;
            }
            return Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        }
    }
}
