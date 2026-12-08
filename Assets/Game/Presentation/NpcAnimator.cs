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
        const float PlantedHeight = 0.03f, LiftedHeight = 0.08f;   // sole height above ground: fully planted / fully free
        const float GroundProbeUp = 0.5f, GroundProbeDown = 1f;
        const float ClearanceSpeed = 0.5f;   // metres per second the hand clearance eases toward a state's value

        float _leftToeAboveSole, _rightToeAboveSole;
        readonly RaycastHit[] _hits = new RaycastHit[8];

        Animator _animator;
        float _lookWeight;
        NpcArmClearance.Hands _clearance;   // how far each hand is held off the clip right now

        /// <summary>Current body state; set by game logic each frame.</summary>
        public NpcBodyState State { get; set; } = NpcBodyState.Idle;

        /// <summary>World-space look-at target (e.g. player Transform). Null disables look-at.</summary>
        public Transform LookAtTarget { get; set; }

        /// <summary>True when foot IK keeps the soles out of the floor (any state of a Humanoid body, Walk included). Set each Update.</summary>
        public bool IsFootIkActive { get; private set; }

        /// <summary>Smoothed look-at weight [0..1] ramped each Update toward the target presence.</summary>
        public float LookAtWeight { get; private set; }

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

            _clearance = NpcArmClearance.Hands.MoveTowards(_clearance, NpcArmClearance.For(State), ClearanceSpeed * Time.deltaTime);
        }

        void OnAnimatorIK(int layerIndex)
        {
            if (layerIndex != 0) return;

            if (IsFootIkActive && _animator.isHuman)
                ApplyFootIk();

            if (_animator.isHuman) NpcArmIk.Apply(_animator, _clearance);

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
            if (_lookWeight > 0.001f && LookAtTarget != null)
            {
                _animator.SetLookAtPosition(LookAtTarget.position + Vector3.up * 1.6f);
                _animator.SetLookAtWeight(_lookWeight, 0f, _lookWeight, _lookWeight * 0.5f, 0.5f);
            }
            else
            {
                _animator.SetLookAtWeight(0f);
            }
        }
    }
}
