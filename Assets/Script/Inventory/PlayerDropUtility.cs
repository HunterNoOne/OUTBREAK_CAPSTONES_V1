using System.Collections.Generic;
using Fusion;
using OUTBREAK.Game;
using UnityEngine;

namespace Outbreak.Inventory
{
    public static class PlayerDropUtility
    {
        private const float DefaultSpawnRadiusMin = 0.6f;
        private const float DefaultSpawnRadiusMax = 1.1f;
        private const float MinFloorOffset = 0.15f;
        private const float WallCheckRayOffset = 0.25f;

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

        private static void DropInventoryItems(NetworkRunner runner, GameObject playerObj, InventoryManager inventory)
        {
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

                float angle = angleStep * index + Random.Range(-12f, 12f);
                Vector3 scatterDir = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                Vector3 spawnPos = CalculateSafeSpawnPosition(centerOrigin, scatterDir, playerTransform);

                Quaternion spawnRot = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

                NetworkObject spawnedObj = runner.Spawn(
                    itemData.dropPrefab,
                    spawnPos,
                    spawnRot,
                    inputAuthority: null);

                if (spawnedObj != null)
                {
                    ConfigureDroppedPhysics(spawnedObj, playerColliders, charController, scatterDir);

                    var pickup = spawnedObj.GetComponent<Interaction.ItemPickupInteractable>();
                    if (pickup != null)
                    {
                        pickup.InitFromInventory(itemId, item.Amount, itemData, item.Durability);
                    }
                }

                inventory.RemoveItem(slotIndex);
            }

            Debug.Log($"[PlayerDropUtility] Đã rớt toàn bộ {activeSlots.Count} loại vật phẩm của '{playerObj.name}' ra sàn thành công.");
        }

        private static Vector3 CalculateSafeSpawnPosition(Vector3 origin, Vector3 dir, Transform playerTransform)
        {
            float targetDistance = Random.Range(DefaultSpawnRadiusMin, DefaultSpawnRadiusMax);
            float actualDistance = targetDistance;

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

            if (Physics.Raycast(spawnPos + Vector3.up * 0.5f, Vector3.down, out RaycastHit floorHit, 3.5f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!floorHit.collider.transform.IsChildOf(playerTransform) && floorHit.collider.gameObject != playerTransform.gameObject)
                {
                    spawnPos.y = Mathf.Max(spawnPos.y, floorHit.point.y + MinFloorOffset);
                }
            }

            return spawnPos;
        }

        private static void ConfigureDroppedPhysics(
            NetworkObject spawnedObj,
            Collider[] playerColliders,
            CharacterController charController,
            Vector3 scatterDir)
        {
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
