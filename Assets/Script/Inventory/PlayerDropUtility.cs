using System.Collections.Generic;
using Fusion;
using OUTBREAK.Core;
using OUTBREAK.Game;
using UnityEngine;

namespace Outbreak.Inventory
{
    /// <summary>
    /// Tiện ích độc lập xử lý việc thả toàn bộ vật phẩm và tháo trang bị
    /// khi người chơi (Survivor/DCA) bị hạ gục hoặc biến đổi thành quái vật (Infected).
    /// Tuân thủ nguyên lý Đơn trách nhiệm (SRP), không can thiệp logic nội bộ của InventoryManager.
    /// </summary>
    public static class PlayerDropUtility
    {
        private const float DefaultSpawnRadiusMin = 0.6f;
        private const float DefaultSpawnRadiusMax = 1.1f;
        private const float MinFloorOffset = 0.15f;
        private const float WallCheckRayOffset = 0.25f;

        /// <summary>
        /// Xả toàn bộ trang bị và vật phẩm trong túi đồ của người chơi ra ngoài bản đồ.
        /// Chỉ thực thi trên StateAuthority (Server/Host) để bảo đảm tính nhất quán của mạng.
        /// </summary>
        /// <param name="playerState">Trạng thái của người chơi đang biến đổi hoặc chết</param>
        public static void DropAllCarriedItems(PlayerState playerState)
        {
            if (playerState == null || playerState.Runner == null || !playerState.Runner.IsRunning)
                return;

            if (!playerState.HasStateAuthority)
            {
                Debug.LogWarning("[PlayerDropUtility] Bỏ qua DropAllCarriedItems vì không phải StateAuthority.");
                return;
            }

            GameObject playerObj = playerState.gameObject;
            InventoryManager inventory = playerState.GetComponent<InventoryManager>() 
                                      ?? playerState.GetComponentInChildren<InventoryManager>();

            if (inventory != null && inventory.itemDatabase != null)
            {
                DropInventoryItems(playerState.Runner, playerObj, inventory);
            }

            UnequipAllPlayerEquipment(playerState);
        }

        /// <summary>
        /// Duyệt qua toàn bộ các ô đồ trong InventoryManager và spawn các món đồ ra sàn thế giới.
        /// </summary>
        private static void DropInventoryItems(NetworkRunner runner, GameObject playerObj, InventoryManager inventory)
        {
            // 1. Thu thập danh sách các slot có vật phẩm để tính toán góc tỏa tròn đều (Scatter Angle)
            var activeSlots = new List<int>(InventoryManager.INVENTORY_SIZE);
            for (int i = 0; i < InventoryManager.INVENTORY_SIZE; i++)
            {
                if (!inventory.Items[i].IsEmpty)
                {
                    activeSlots.Add(i);
                }
            }

            if (activeSlots.Count == 0)
                return;

            Transform playerTransform = playerObj.transform;
            Vector3 centerOrigin = playerTransform.position + Vector3.up * 0.6f;
            Collider[] playerColliders = playerObj.GetComponentsInChildren<Collider>(true);
            CharacterController charController = playerObj.GetComponent<CharacterController>();

            float angleStep = 360f / activeSlots.Count;

            for (int index = 0; index < activeSlots.Count; index++)
            {
                int slotIndex = activeSlots[index];
                InventoryItem item = inventory.Items[slotIndex];

                if (item.IsEmpty)
                    continue;

                string itemId = item.ItemId.ToString();
                ItemData itemData = inventory.itemDatabase.GetById(itemId);

                if (itemData == null || itemData.dropPrefab == null)
                {
                    Debug.LogWarning($"[PlayerDropUtility] Không tìm thấy dropPrefab cho '{itemId}', chỉ dọn sạch slot {slotIndex}.");
                    inventory.RemoveItem(slotIndex);
                    continue;
                }

                // 2. Tính toán vị trí bung tỏa an toàn (tránh kẹt tường và rơi chuẩn xuống mặt sàn)
                float angle = angleStep * index + Random.Range(-12f, 12f);
                Vector3 scatterDir = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                Vector3 spawnPos = CalculateSafeSpawnPosition(centerOrigin, scatterDir, playerTransform);

                Quaternion spawnRot = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

                // 3. Spawn NetworkObject qua Fusion Runner
                NetworkObject spawnedObj = runner.Spawn(
                    itemData.dropPrefab,
                    spawnPos,
                    spawnRot,
                    inputAuthority: null);

                if (spawnedObj != null)
                {
                    ConfigureDroppedPhysics(spawnedObj, playerColliders, charController, scatterDir);

                    // 4. Khởi tạo dữ liệu vật phẩm trên mặt đất (bảo toàn toàn bộ số lượng stack và độ bền)
                    var pickup = spawnedObj.GetComponent<Interaction.ItemPickupInteractable>();
                    if (pickup != null)
                    {
                        pickup.InitFromInventory(itemId, item.Amount, itemData, item.Durability);
                    }
                }

                // 5. Xóa bỏ vật phẩm khỏi slot túi đồ (hàm RemoveItem tự động gọi RPC_NotifyInventoryChanged)
                inventory.RemoveItem(slotIndex);
            }

            Debug.Log($"[PlayerDropUtility] Đã rớt toàn bộ {activeSlots.Count} loại vật phẩm của '{playerObj.name}' ra sàn thành công.");
        }

        /// <summary>
        /// Tính toán tọa độ spawn an toàn bằng Raycast, đảm bảo vật phẩm không bị xuyên qua tường và nằm trên sàn.
        /// </summary>
        private static Vector3 CalculateSafeSpawnPosition(Vector3 origin, Vector3 dir, Transform playerTransform)
        {
            float targetDistance = Random.Range(DefaultSpawnRadiusMin, DefaultSpawnRadiusMax);
            float actualDistance = targetDistance;

            // Kiểm tra tường / vật cản phía trước mặt
            Vector3 rayStart = origin + dir * WallCheckRayOffset;
            float rayLength = targetDistance - WallCheckRayOffset + 0.3f;

            if (Physics.Raycast(rayStart, dir, out RaycastHit wallHit, rayLength, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!wallHit.collider.transform.IsChildOf(playerTransform) && wallHit.collider.gameObject != playerTransform.gameObject)
                {
                    actualDistance = Mathf.Clamp(WallCheckRayOffset + wallHit.distance - 0.2f, 0.35f, targetDistance);
                }
            }

            Vector3 spawnPos = origin + dir * actualDistance;

            // Kiểm tra mặt sàn để nâng điểm spawn lên tối thiểu 0.15m tránh chìm dưới sàn
            if (Physics.Raycast(spawnPos + Vector3.up * 0.5f, Vector3.down, out RaycastHit floorHit, 3.5f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!floorHit.collider.transform.IsChildOf(playerTransform) && floorHit.collider.gameObject != playerTransform.gameObject)
                {
                    spawnPos.y = Mathf.Max(spawnPos.y, floorHit.point.y + MinFloorOffset);
                }
            }

            return spawnPos;
        }

        /// <summary>
        /// Cấu hình vật lý và lực văng cho vật phẩm vừa rơi ra.
        /// </summary>
        private static void ConfigureDroppedPhysics(
            NetworkObject spawnedObj,
            Collider[] playerColliders,
            CharacterController charController,
            Vector3 scatterDir)
        {
            // Bỏ qua va chạm giữa người chơi và vật phẩm để tránh CharacterController ép văng nhau
            Collider[] itemColliders = spawnedObj.GetComponentsInChildren<Collider>(true);
            if (playerColliders != null)
            {
                foreach (Collider pc in playerColliders)
                {
                    if (pc == null) continue;
                    foreach (Collider ic in itemColliders)
                    {
                        if (ic != null) Physics.IgnoreCollision(pc, ic, true);
                    }
                }
            }

            if (charController != null)
            {
                foreach (Collider ic in itemColliders)
                {
                    if (ic != null) Physics.IgnoreCollision(charController, ic, true);
                }
            }

            // Gán lực văng bung ra ngoài nhẹ nhàng
            Rigidbody rb = spawnedObj.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
                rb.linearDamping = 0.8f;
                rb.angularDamping = 0.8f;

                float horizontalImpulse = Random.Range(1.2f, 2.2f);
                float verticalImpulse = Random.Range(1.4f, 2.4f);

                rb.linearVelocity = (scatterDir * horizontalImpulse) + (Vector3.up * verticalImpulse);
                rb.angularVelocity = new Vector3(
                    Random.Range(-2f, 2f),
                    Random.Range(-2f, 2f),
                    Random.Range(-2f, 2f));
            }
        }

        /// <summary>
        /// Tháo gỡ các trang bị người chơi đang mặc và xóa bỏ hiệu ứng buff bảo hộ.
        /// </summary>
        private static void UnequipAllPlayerEquipment(PlayerState playerState)
        {
            PlayerEquipmentManager equipment = playerState.GetComponent<PlayerEquipmentManager>()
                                            ?? playerState.GetComponentInChildren<PlayerEquipmentManager>();

            if (equipment != null)
            {
                equipment.UnequipItem(EquipSlot.Hand);
                equipment.UnequipItem(EquipSlot.Face);
                equipment.UnequipItem(EquipSlot.Body);
            }

            playerState.BreakMask();
            playerState.ConsumeGloves();
        }
    }
}
