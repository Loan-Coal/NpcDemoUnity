using Unity.Cinemachine;
using UnityEngine;

namespace NpcDemo.Presentation
{
    /// <summary>Drives a CinemachineCamera for NPC dialogue framing: medium shot for all bodies,
    /// close-up only for bodies with usable blendshapes.</summary>
    [RequireComponent(typeof(CinemachineCamera))]
    public sealed class DialogueCamera : MonoBehaviour
    {
        const float HeadHeight       = 1.6f;
        const float MediumDist       = 2.5f;
        const float MediumLookDown   = 0.6f;
        const float MediumElevDrop   = 0.1f;
        const float CloseUpDist      = 1.2f;
        const float CloseUpLookDown  = 0.3f;
        const float CloseUpElevRise  = 0.2f;

        /// <summary>True when the current body has usable blendshapes → close-up framing is active.</summary>
        public bool IsCloseUp { get; private set; }

        /// <summary>Positions this camera to frame bodyRoot's head in the upper third of the view.</summary>
        public void ActivateFor(Transform bodyRoot)
        {
            IsCloseUp = HasUsableBlendshapes(bodyRoot);

            var headPos = bodyRoot.position + Vector3.up * HeadHeight;
            var back    = -bodyRoot.forward;

            Vector3 camPos, lookAt;
            if (IsCloseUp)
            {
                lookAt = headPos - Vector3.up * CloseUpLookDown;
                camPos = headPos + Vector3.up * CloseUpElevRise + back * CloseUpDist;
            }
            else
            {
                lookAt = headPos - Vector3.up * MediumLookDown;
                camPos = headPos - Vector3.up * MediumElevDrop + back * MediumDist;
            }

            transform.SetPositionAndRotation(camPos, Quaternion.LookRotation(lookAt - camPos));
        }

        /// <summary>Returns true when any SkinnedMeshRenderer on the body has at least one blendshape.</summary>
        public static bool HasUsableBlendshapes(Transform root)
        {
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (smr.sharedMesh != null && smr.sharedMesh.blendShapeCount > 0)
                    return true;
            }
            return false;
        }
    }
}
