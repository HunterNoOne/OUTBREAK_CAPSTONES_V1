using UnityEngine;
using OUTBREAK.Core;

namespace OUTBREAK.Lobby
{
    /// <summary>
    /// Gắn script này vào một GameObject trong scene Lobby để test Role.
    /// Nếu script này tồn tại, RoleAssigner sẽ ưu tiên gán role cho Host theo thiết lập ở đây.
    /// </summary>
    public class RoleTestOverride : MonoBehaviour
    {
        public static RoleTestOverride Instance { get; private set; }

        [Header("Testing Mode")]
        public bool enableTestMode = true;
        
        [Tooltip("Role sẽ được ép gán cho Host (người tạo phòng)")]
        public PlayerRole forceHostRole = PlayerRole.Infected;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
    }
}
