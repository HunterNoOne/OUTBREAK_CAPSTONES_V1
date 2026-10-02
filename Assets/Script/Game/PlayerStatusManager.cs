using UnityEngine;
using Fusion;
using System.Collections.Generic;
using Outbreak.Game.Status;

namespace Outbreak.Game
{
    /// <summary>
    /// Lớp quản lý trạng thái, buff/debuff của người chơi
    /// </summary>
    public class PlayerStatusManager : NetworkBehaviour
    {
        // Danh sách các trạng thái đang có trên người
        [Networked, Capacity(16)]
        public NetworkArray<NetworkString<_32>> ActiveStatuses { get; }

        [Header("Status Database")]
        [Tooltip("Kéo thả tất cả các file StatusData bạn đã tạo vào đây để code có thể tra cứu")]
        public List<StatusData> allStatuses = new List<StatusData>();

        private float _coughTimer = 0f;

        public void AddStatus(StatusData status)
        {
            if (!HasStateAuthority || status == null) return;
            
            // Logic thêm status vào NetworkArray
            for (int i = 0; i < ActiveStatuses.Length; i++)
            {
                if (ActiveStatuses[i] == status.statusId) return; // Đã có rồi
            }

            for (int i = 0; i < ActiveStatuses.Length; i++)
            {
                if (ActiveStatuses[i].ToString() == "")
                {
                    ActiveStatuses.Set(i, status.statusId);
                    Debug.Log($"[PlayerStatusManager] Bị dính trạng thái: {status.statusName}");
                    break;
                }
            }
        }

        public bool RemoveStatus(StatusData status)
        {
            if (!HasStateAuthority || status == null) return false;
            
            bool removed = false;
            for (int i = 0; i < ActiveStatuses.Length; i++)
            {
                if (ActiveStatuses[i] == status.statusId)
                {
                    ActiveStatuses.Set(i, "");
                    removed = true;
                    Debug.Log($"[PlayerStatusManager] Đã giải trừ trạng thái: {status.statusName}");
                    break;
                }
            }
            return removed;
        }

        public bool HasStatus(StatusData status)
        {
            if (status == null) return false;
            for (int i = 0; i < ActiveStatuses.Length; i++)
            {
                if (ActiveStatuses[i] == status.statusId) return true;
            }
            return false;
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;

            // Lấy component PlayerState có sẵn của bạn để trừ máu/hồi máu
            var playerState = GetComponent<OUTBREAK.Game.PlayerState>();
            if (playerState == null) return;

            for (int i = 0; i < ActiveStatuses.Length; i++)
            {
                string sId = ActiveStatuses[i].ToString();
                if (string.IsNullOrEmpty(sId)) continue;

                // Tìm data của status này
                var data = allStatuses.Find(x => x.statusId == sId);
                if (data != null)
                {
                    // 1. Logic Tăng/Giảm Máu liên tục (Hoạt động dựa trên valuePerSecond)
                    if (data.valuePerSecond > 0)
                    {
                        if (data.type == StatusType.Debuff)
                        {
                            // Sốt, Chảy máu -> Tăng DamagePercentage (Trừ máu)
                            playerState.DamagePercentage += data.valuePerSecond * Runner.DeltaTime;
                        }
                        else if (data.type == StatusType.Buff)
                        {
                            // Hồi phục -> Giảm DamagePercentage (Hồi máu)
                            playerState.DamagePercentage = Mathf.Max(0, playerState.DamagePercentage - data.valuePerSecond * Runner.DeltaTime);
                        }
                    }

                    // 2. Logic đặc biệt hardcode (Ví dụ Ho)
                    if (data.statusId == "coughing")
                    {
                        _coughTimer -= Runner.DeltaTime;
                        if (_coughTimer <= 0)
                        {
                            // Random phát tiếng ho mỗi 5-10 giây
                            _coughTimer = UnityEngine.Random.Range(5f, 10f);
                            Debug.Log("[PlayerStatusManager] KHỤ KHỤ! (Nhân vật vừa phát ra tiếng ho, gọi AudioSource tại đây)");
                            // TODO: Play âm thanh ho, tạo vòng tròn tiếng động thu hút Zombie
                        }
                    }
                    
                    // TODO: Logic Đếm ngược thời gian hết hạn của Status (duration) sẽ được xử lý thêm ở đây
                }
            }
        }
    }
}
