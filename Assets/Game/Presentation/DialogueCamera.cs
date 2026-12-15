using Unity.Cinemachine;
using UnityEngine;

namespace NpcDemo.Presentation
{
    /// <summary>Drives a CinemachineCamera for NPC dialogue framing, filming the face from the front: a close-up for bodies
    /// that carry the dialogue blendshapes, a medium shot for all others. Framing is computed from the lens set here.</summary>
    [RequireComponent(typeof(CinemachineCamera))]
    public sealed class DialogueCamera : MonoBehaviour
    {
        public const string JawOpen         = "jawOpen";
        public const string EyeBlinkLeft    = "eyeBlinkLeft";
        public const string EyeBlinkRight   = "eyeBlinkRight";
        public const string MouthSmileLeft  = "mouthSmileLeft";
        public const string MouthSmileRight = "mouthSmileRight";

        /// <summary>Shapes a dialogue close-up drives: speech, blinking and smiling. One renderer must carry all of them.</summary>
        public static readonly string[] RequiredBlendshapes =
            { JawOpen, EyeBlinkLeft, EyeBlinkRight, MouthSmileLeft, MouthSmileRight };

        const float CloseUpFov          = 30f;
        const float CloseUpHeadFraction = 0.42f;
        const float MediumFov           = 35f;
        const float MediumHeadFraction  = 0.16f;
        /// <summary>Viewport height of the head centre: upper third is above 0.667; chin and crown stay inside the frame.</summary>
        const float HeadViewportY       = 0.80f;
        /// <summary>Close-up (face and bust): head centre lowered so the crown stays inside the larger head.</summary>
        const float CloseUpHeadViewportY = 0.76f;

        /// <summary>True when the current body has usable blendshapes, so close-up framing is active.</summary>
        public bool IsCloseUp { get; private set; }

        /// <summary>Sets the lens and positions this camera in front of bodyRoot's face, its head in the upper third.</summary>
        public void ActivateFor(Transform bodyRoot, float turnDegrees = 0f)
        {
            IsCloseUp = HasUsableBlendshapes(bodyRoot);
            float fov      = IsCloseUp ? CloseUpFov : MediumFov;
            float fraction = IsCloseUp ? CloseUpHeadFraction : MediumHeadFraction;
            float viewportY = IsCloseUp ? CloseUpHeadViewportY : HeadViewportY;

            var cinemachine = GetComponent<CinemachineCamera>();
            var lens = cinemachine.Lens;
            lens.FieldOfView = fov;
            cinemachine.Lens = lens;

            var head = HeadLocator.Locate(bodyRoot);
            float frameHeight = head.Height / fraction;
            float distance    = frameHeight * 0.5f / Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            var turn   = Quaternion.AngleAxis(turnDegrees, Vector3.up);
            var pivot  = bodyRoot.root.position;
            var centre = pivot + turn * (head.Centre - pivot);
            var camPos = centre + turn * head.Forward * distance;
            var aim    = centre - Vector3.up * ((viewportY - 0.5f) * frameHeight);
            transform.SetPositionAndRotation(camPos, Quaternion.LookRotation(aim - camPos));
        }

        /// <summary>True when one SkinnedMeshRenderer on the body carries every shape in <see cref="RequiredBlendshapes"/>.</summary>
        public static bool HasUsableBlendshapes(Transform root)
        {
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (smr.sharedMesh != null && HasAllRequired(smr.sharedMesh)) return true;
            return false;
        }

        static bool HasAllRequired(Mesh mesh)
        {
            foreach (var shape in RequiredBlendshapes)
                if (mesh.GetBlendShapeIndex(shape) < 0) return false;
            return true;
        }
    }
}
