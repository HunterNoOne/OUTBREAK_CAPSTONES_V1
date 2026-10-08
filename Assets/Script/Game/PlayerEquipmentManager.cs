using UnityEngine;
using Fusion;
using Outbreak.Inventory;
using Outbreak.Inventory.Effects;

namespace OUTBREAK.Game
{
    /// <summary>
    /// Lớp quản lý trang bị đang mặc trên người (Khẩu trang, Áo giáp, Vũ khí)
    /// </summary>
    public class PlayerEquipmentManager : NetworkBehaviour
    {
        [Header("Mount Points (Khớp xương trên Model)")]
        [Tooltip("Kéo object tay vào đây (vd: RightHand)")]
        public Transform handMountPoint;
        [Tooltip("Kéo object đầu/mặt vào đây (vd: Head)")]
        public Transform faceMountPoint;
        [Tooltip("Kéo object thân vào đây (vd: Spine/Chest)")]
        public Transform bodyMountPoint;

        [Header("References")]
        public ItemDatabase itemDatabase;

        // Lưu ItemId. OnChangedRender sẽ gọi hàm OnEquipmentChanged ở MỌI client mỗi khi biến này đổi
        [Networked, OnChangedRender(nameof(OnEquipmentChanged))]
        public NetworkString<_64> EquippedHandItemId { get; set; }

        [Networked, OnChangedRender(nameof(OnEquipmentChanged))]
        public NetworkString<_64> EquippedFaceItemId { get; set; }

        [Networked, OnChangedRender(nameof(OnEquipmentChanged))]
        public NetworkString<_64> EquippedBodyItemId { get; set; }

        // Biến lưu trữ object 3D đang được spawn ra (Chỉ chạy ở máy cục bộ, không đồng bộ mạng)
        private GameObject _spawnedHandVisual;
        private GameObject _spawnedFaceVisual;
        private GameObject _spawnedBodyVisual;

        public bool EquipItem(ItemData data)
        {
            if (!HasStateAuthority || data == null || data.actionType != ItemActionType.Equippable) return false;

            // Xóa hiệu ứng của đồ cũ nếu có
            UnequipItem(data.equipSlot);

            // Trang bị đồ mới
            switch (data.equipSlot)
            {
                case EquipSlot.Hand: EquippedHandItemId = data.itemId; break;
                case EquipSlot.Face: EquippedFaceItemId = data.itemId; break;
                case EquipSlot.Body: EquippedBodyItemId = data.itemId; break;
            }

            // Kích hoạt các Passive Effects (Ví dụ khẩu trang thêm buff kháng bệnh)
            if (data.effects != null)
            {
                foreach (var effect in data.effects)
                {
                    effect.ApplyEffect(gameObject);
                }
            }

            if (data.equipSlot == EquipSlot.Face)
            {
                var ps = GetComponent<PlayerState>() ?? GetComponentInChildren<PlayerState>();
                if (ps != null) ps.EquipMask();
                Outbreak.UI.StatusBuffHUD.TriggerMaskBuff();
                Outbreak.UI.ItemToastNotificationUI.ShowNotification("Đã trang bị Khẩu Trang Y Tế bảo hộ!");
            }

            Debug.Log($"[PlayerEquipmentManager] Đã trang bị: {data.itemName} vào slot {data.equipSlot}");
            return true;
        }

        public void UnequipItem(EquipSlot slot)
        {
            if (!HasStateAuthority) return;

            string oldItemId = "";
            switch (slot)
            {
                case EquipSlot.Hand: oldItemId = EquippedHandItemId.ToString(); EquippedHandItemId = ""; break;
                case EquipSlot.Face: 
                    oldItemId = EquippedFaceItemId.ToString(); 
                    EquippedFaceItemId = ""; 
                    (GetComponent<PlayerState>() ?? GetComponentInChildren<PlayerState>())?.BreakMask();
                    break;
                case EquipSlot.Body: oldItemId = EquippedBodyItemId.ToString(); EquippedBodyItemId = ""; break;
            }

            if (!string.IsNullOrEmpty(oldItemId) && itemDatabase != null)
            {
                var oldData = itemDatabase.GetById(oldItemId);
                if (oldData != null && oldData.effects != null)
                {
                    foreach (var effect in oldData.effects)
                    {
                        // Hủy bỏ Passive Effects của đồ cũ
                        effect.RemoveEffect(gameObject);
                    }
                }
                Debug.Log($"[PlayerEquipmentManager] Đã tháo trang bị ở slot {slot}");
            }
        }

        // --- VISUAL LOGIC (Chạy trên TẤT CẢ các máy client để vẽ mô hình 3D) ---
        
        public void OnEquipmentChanged()
        {
            UpdateVisual(EquippedHandItemId.ToString(), ref _spawnedHandVisual, handMountPoint);
            UpdateVisual(EquippedFaceItemId.ToString(), ref _spawnedFaceVisual, faceMountPoint);
            UpdateVisual(EquippedBodyItemId.ToString(), ref _spawnedBodyVisual, bodyMountPoint);
        }

        private void UpdateVisual(string itemId, ref GameObject currentVisual, Transform mountPoint)
        {
            // Nếu không có xương để gắn thì bỏ qua
            if (mountPoint == null) return;

            // Xóa model cũ nếu đổi đồ hoặc tháo đồ
            if (currentVisual != null)
            {
                Destroy(currentVisual);
                currentVisual = null;
            }

            // Nếu itemId rỗng -> Đã tháo đồ, không cần làm gì thêm
            if (string.IsNullOrEmpty(itemId)) return;

            // Tạo model mới
            if (itemDatabase != null)
            {
                var data = itemDatabase.GetById(itemId);
                if (data != null && data.equipPrefab != null)
                {
                    // Spawn Prefab (chỉ là model 3D thuần túy, không có code Network)
                    currentVisual = Instantiate(data.equipPrefab, mountPoint);
                    currentVisual.transform.localPosition = Vector3.zero;
                    currentVisual.transform.localRotation = Quaternion.identity;
                }
            }
        }
    }
}
