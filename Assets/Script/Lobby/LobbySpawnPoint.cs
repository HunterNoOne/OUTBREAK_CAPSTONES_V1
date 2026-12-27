using UnityEngine;

namespace OUTBREAK.Lobby
{
    /// <summary>
    /// Place on empty GameObjects in Trieu_Lobby_V3 (e.g. LobbySpawn_1..4)
    /// so each player spawns at a distinct position and rotation without overlapping.
    /// </summary>
    public class LobbySpawnPoint : MonoBehaviour
    {
        [SerializeField] private int slotIndex = 0;

        public int SlotIndex => slotIndex;

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0f, 0.95f, 0.65f, 0.85f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.9f, 0.4f);
            Gizmos.DrawRay(transform.position + Vector3.up * 0.9f, transform.forward * 1.1f);
        }
    }
}
