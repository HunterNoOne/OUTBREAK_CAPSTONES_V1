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

        [Header("Test Mode - Tùy chỉnh số lượng Role (chỉ áp dụng khi enableTestMode = true)")]
        [Tooltip("Bật để tự chỉnh số lượng DCA/Infected tối đa khi test — không ảnh hưởng công thức thật dùng cho phòng đông (RoleAssigner cap động theo tổng số người chơi).")]
        public bool overrideRoleQuota = true;

        [Tooltip("Số lượng DCA tối đa khi test (thường để 1).")]
        [Min(0)] public int testMaxDCA = 1;

        [Tooltip("Số lượng Infected tối đa khi test — giảm số này để tăng số Survivor còn lại (VD: 4 người, muốn 2 Survivor → để Infected = 1).")]
        [Min(0)] public int testMaxInfected = 1;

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
