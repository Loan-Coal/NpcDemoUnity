using UnityEngine;

namespace NpcDemo.Presentation
{
    /// <summary>Keeps the camera at the player's eye, looking the way the player faces.</summary>
    public sealed class PlayerFollowCamera : MonoBehaviour
    {
        const float EyeHeight = 1.65f;
        const float BackMetres = 0.6f;
        const float PitchDegrees = 5f;

        void LateUpdate()
        {
            var player = GameObject.FindWithTag("Player");
            if (player == null) return;
            var yaw = Quaternion.Euler(0f, player.transform.eulerAngles.y, 0f);
            transform.SetPositionAndRotation(
                player.transform.position + Vector3.up * EyeHeight - yaw * Vector3.forward * BackMetres,
                yaw * Quaternion.Euler(PitchDegrees, 0f, 0f));
        }
    }
}
