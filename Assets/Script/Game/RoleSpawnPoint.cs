using OUTBREAK.Core;
using UnityEngine;

namespace OUTBREAK.Game
{
    /// <summary>
    /// Component placed on any GameObject in any Map Scene to define a role-based spawn point.
    /// Level designers can freely place, rotate, and move these spawn points in Scene View.
    /// </summary>
    [SelectionBase]
    public class RoleSpawnPoint : MonoBehaviour
    {
        [Header("Spawn Configuration")]
        [Tooltip("Role that spawns at this location")]
        public PlayerRole TargetRole = PlayerRole.Survivor;

        [Tooltip("Priority weight if multiple spawn points exist for this role (lower = higher priority)")]
        public int Priority = 0;

        public Vector3 Position => transform.position;
        public Quaternion Rotation => transform.rotation;

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Color gizmoColor = TargetRole switch
            {
                PlayerRole.DCA      => new Color(0.2f, 0.6f, 1f, 0.8f),   // Blue
                PlayerRole.Infected => new Color(1f, 0.2f, 0.2f, 0.8f),   // Red
                _                   => new Color(0.2f, 0.9f, 0.3f, 0.8f)  // Green
            };

            // Draw spawn circle pad on the ground
            Gizmos.color = gizmoColor;
            Gizmos.DrawWireSphere(transform.position, 0.6f);
            Gizmos.DrawSphere(transform.position, 0.15f);

            // Draw forward direction arrow
            Gizmos.color = Color.white;
            Vector3 forward = transform.forward * 1.2f;
            Gizmos.DrawRay(transform.position, forward);
            Vector3 right = transform.right * 0.3f;
            Gizmos.DrawRay(transform.position + forward, -forward * 0.3f + right);
            Gizmos.DrawRay(transform.position + forward, -forward * 0.3f - right);

            // Draw text label in Scene View
            UnityEditor.Handles.color = gizmoColor;
            UnityEditor.Handles.Label(transform.position + Vector3.up * 1f, $"[{TargetRole} SPAWN]");
        }
#endif
    }
}
