using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NpcDemo.Presentation
{
    /// <summary>Third-person camera behind and above the player; mouse X and Y orbit and tilt it, the wheel zooms. The cursor is locked
    /// while walking and freed, with orbit, tilt and zoom paused, while the dialogue panel is open.</summary>
    [RequireComponent(typeof(CinemachineCamera))]
    [DefaultExecutionOrder(-200)]
    public sealed class FollowCamera : MonoBehaviour
    {
        const float DefaultDistance = 5f;
        const float LookHeight = 1.2f;
        const float DefaultPitch = 19f;
        const float MaxUpDegrees = 30f;
        const float MaxDownDegrees = 60f;
        const float LookAhead = 3f;
        const float MinZoom = 2f;
        const float MaxZoom = 6f;
        const float ZoomPerUnit = 0.005f;
        const float DegreesPerPixel = 0.1f;
        const float CollisionRadius = 0.25f;
        const float MinDistance = 0.3f;
        const float ShoulderOffset = 1.4f;

        [SerializeField] float _followDistance = DefaultDistance;

        CinemachineCamera? _cm;
        float _yaw;
        float _pitch = DefaultPitch;
        bool _yawInitialised;

        public DialoguePanel? Panel;

        public float FollowDistance => _followDistance;
        public float Yaw => _yaw;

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

        static float FreeDistance(Transform target, Vector3 from, Vector3 dir, float dist)
        {
            if (dist < 0.01f) return dist;
            var hits = Physics.SphereCastAll(from, CollisionRadius, dir, dist, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var best = dist;
            foreach (var h in hits)
            {
                if (h.collider.transform.IsChildOf(target) || h.distance <= 0f) continue;
                if (h.collider.GetComponentInParent<CharacterController>() != null) continue;
                best = Mathf.Min(best, h.distance);
            }
            return best >= dist ? dist : Mathf.Max(MinDistance, best);
        }

        float DistanceBeyondPivot(Vector3 pivotFromOrigin, Vector3 backDir)
        {
            var along = Vector3.Dot(pivotFromOrigin, backDir);
            var disc = along * along - pivotFromOrigin.sqrMagnitude + _followDistance * _followDistance;
            return Mathf.Max(0f, -along + Mathf.Sqrt(Mathf.Max(0f, disc)));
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
            if (!paused && mouse != null)
            {
                _yaw += mouse.delta.x.ReadValue() * DegreesPerPixel;
                _pitch = Mathf.Clamp(_pitch - mouse.delta.y.ReadValue() * DegreesPerPixel, -MaxUpDegrees, MaxDownDegrees);
                _followDistance = Mathf.Clamp(_followDistance - mouse.scroll.y.ReadValue() * ZoomPerUnit, MinZoom, MaxZoom);
            }

            var origin = target.position;
            var look = origin + Vector3.up * LookHeight;
            var rot = Quaternion.Euler(_pitch, _yaw, 0f);
            var back = -(rot * Vector3.forward);
            var side = Quaternion.Euler(0f, _yaw, 0f) * Vector3.right;
            var behind = look + back * FreeDistance(target, look, back, DistanceBeyondPivot(look - origin, back));
            var pos = behind + side * FreeDistance(target, behind, side, ShoulderOffset);
            var flat = Vector3.ProjectOnPlane(look + Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward * LookAhead - pos, Vector3.up);
            var yaw = flat.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(flat).eulerAngles.y : _yaw;
            transform.SetPositionAndRotation(pos, Quaternion.Euler(_pitch, yaw, 0f));
        }
    }
}
