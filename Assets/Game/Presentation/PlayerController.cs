using UnityEngine;
using UnityEngine.InputSystem;

namespace NpcDemo.Presentation
{
    /// <summary>Third-person character controller driven by the Input System.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerController : MonoBehaviour
    {
        const float Gravity = -9.81f;

        [SerializeField] float _walkSpeed = 3f;
        [SerializeField] float _runSpeed  = 7f;

        CharacterController _cc;
        InteractionDialogue? _dialogue;
        float _verticalVelocity;

        static Quaternion CameraYaw()
        {
            var follow = Object.FindFirstObjectByType<FollowCamera>();
            if (follow != null) return Quaternion.Euler(0f, follow.Yaw, 0f);
            var cam = Camera.main;
            if (cam == null) return Quaternion.identity;
            var fwd = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up);
            return fwd.sqrMagnitude < 1e-4f ? Quaternion.identity : Quaternion.LookRotation(fwd);
        }

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _dialogue = GetComponent<InteractionDialogue>();
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            float h = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
            float v = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
            bool  run = kb.leftShiftKey.isPressed;

            var flat = new Vector3(h, 0f, v);
            if (flat.sqrMagnitude > 1f) flat.Normalize();
            if (_dialogue != null && _dialogue.Panel != null && _dialogue.Panel.IsOpen) flat = Vector3.zero;
            flat = CameraYaw() * flat;

            float speed = run ? _runSpeed : _walkSpeed;
            var move  = flat * (speed * Time.deltaTime);

            if (_cc.isGrounded) _verticalVelocity = -0.5f;
            _verticalVelocity += Gravity * Time.deltaTime;
            move.y = _verticalVelocity * Time.deltaTime;

            _cc.Move(move);

            if (flat.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(flat);
        }
    }
}
