using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NpcDemo.Presentation
{
    /// <summary>Third-person camera behind and above the player; mouse X orbits it (yaw only). The cursor is locked
    /// while walking and freed, with orbit paused, while the dialogue panel is open.</summary>
    [RequireComponent(typeof(CinemachineCamera))]
    [DefaultExecutionOrder(-200)]
    public sealed class FollowCamera : MonoBehaviour
    {
        const float DefaultDistance = 5f;
        const float DefaultHeight = 2f;
        const float LookHeight = 0.8f;
        const float DegreesPerPixel = 0.1f;
        const float CollisionRadius = 0.25f;
        const float MinDistance = 1.2f;
        const float ShoulderOffset = 0.7f;
        const float PullInLift = 2f;
        const float LookAhead = 3f;

        [SerializeField] float _followDistance = DefaultDistance;
        [SerializeField] float _height = DefaultHeight;

        CinemachineCamera? _cm;
        float _yaw;
        bool _yawInitialised;

        public DialoguePanel? Panel;

        public float FollowDistance => _followDistance;

        public Transform? Target
        {
            get => Cm.Follow;
            set { Cm.Follow = value; _yawInitialised = false; }
        }

        CinemachineCamera Cm => _cm != null ? _cm : (_cm = GetComponent<CinemachineCamera>());

        /// <summary>Adds a CinemachineBrain to <paramref name="cameraObject"/> so it renders the active virtual camera.</summary>
        public static void AddBrain(GameObject cameraObject)
        {
            if (cameraObject.GetComponent<CinemachineBrain>() == null)
                cameraObject.AddComponent<CinemachineBrain>();
        }

        static Vector3 PullInFrontOfWalls(Transform target, Vector3 look, Vector3 desired)
        {
            var dir = desired - look;
            var dist = dir.magnitude;
            if (dist < 0.01f) return desired;
            dir /= dist;
            var hits = Physics.SphereCastAll(look, CollisionRadius, dir, dist, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var best = dist;
            foreach (var h in hits)
            {
                if (h.collider.transform.IsChildOf(target) || h.distance <= 0f) continue;
                if (h.collider.GetComponentInParent<CharacterController>() != null) continue;
                best = Mathf.Min(best, h.distance);
            }
            if (best >= dist) return desired;
            var pulled = look + dir * Mathf.Max(MinDistance, best);
            pulled.y += (1f - best / dist) * PullInLift;
            return pulled;
        }

        void LateUpdate()
        {
            var target = Target;
            if (target == null) return;
            if (!_yawInitialised) { _yaw = target.eulerAngles.y; _yawInitialised = true; }

            bool paused = Panel != null && Panel.IsOpen;
            Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = paused;
            var mouse = Mouse.current;
            if (!paused && mouse != null) _yaw += mouse.delta.x.ReadValue() * DegreesPerPixel;

            var look = target.position + Vector3.up * LookHeight;
            var offset = Quaternion.Euler(0f, _yaw, 0f) * new Vector3(0f, 0f, -Mathf.Sqrt(Mathf.Max(0f, _followDistance * _followDistance - _height * _height)));
            var pos = target.position + Vector3.up * _height + offset + Quaternion.Euler(0f, _yaw, 0f) * Vector3.right * ShoulderOffset;
            var free = pos;
            pos = PullInFrontOfWalls(target, look, pos);
            var squeeze = 1f - Mathf.Clamp01((pos - look).magnitude / Mathf.Max(0.01f, (free - look).magnitude));
            var aim = look + Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward * (squeeze * LookAhead);
            transform.SetPositionAndRotation(pos, Quaternion.LookRotation(aim - pos));
        }
    }
}
