using UnityEngine;

namespace NpcDemo.Presentation
{
    /// <summary>Drives the Animator state machine for an NPC body: idle/walk/talk/think states,
    /// foot IK on locomotion, and head look-at smoothly toward a world-space target.</summary>
    [RequireComponent(typeof(Animator))]
    public sealed class NpcAnimator : MonoBehaviour
    {
        static readonly int StateHash = Animator.StringToHash("State");
        const float LookAtRampSpeed = 2f;

        Animator _animator;
        float _lookWeight;

        /// <summary>Current body state; set by game logic each frame.</summary>
        public NpcBodyState State { get; set; } = NpcBodyState.Idle;

        /// <summary>World-space look-at target (e.g. player Transform). Null disables look-at.</summary>
        public Transform LookAtTarget { get; set; }

        /// <summary>True when foot IK should be applied (Walk state). Set each Update.</summary>
        public bool IsFootIkActive { get; private set; }

        /// <summary>Smoothed look-at weight [0..1] ramped each Update toward the target presence.</summary>
        public float LookAtWeight { get; private set; }

        void Awake()
        {
            _animator = GetComponent<Animator>();
            _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        void Update()
        {
            _animator.SetInteger(StateHash, (int)State);

            IsFootIkActive = State == NpcBodyState.Walk;

            float target = LookAtTarget != null ? 1f : 0f;
            _lookWeight  = Mathf.MoveTowards(_lookWeight, target, Time.deltaTime * LookAtRampSpeed);
            LookAtWeight = _lookWeight;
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
            foreach (var goal in new[] { AvatarIKGoal.LeftFoot, AvatarIKGoal.RightFoot })
            {
                _animator.SetIKPositionWeight(goal, 1f);
                _animator.SetIKRotationWeight(goal, 1f);

                var footPos = _animator.GetIKPosition(goal);
                if (Physics.Raycast(footPos + Vector3.up * 0.5f, Vector3.down, out var hit, 1f))
                {
                    _animator.SetIKPosition(goal, hit.point);
                    _animator.SetIKRotation(goal, Quaternion.LookRotation(transform.forward, hit.normal));
                }
            }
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
