using UnityEngine;
using Fusion;
using Outbreak.Inventory;
using Outbreak.Interaction;

namespace OUTBREAK.Lobby
{
    /// <summary>
    /// Spawner đặt các vật phẩm mẫu (Khẩu trang, Găng tay, Thuốc an thần, Medkit, Vaccine, Adrenaline)
    /// ra sàn sảnh chung trong scene Dat_LobbyScene để test trực tiếp.
    /// </summary>
    public class DatLobbyItemSpawner : NetworkBehaviour
    {
        [Header("Database")]
        [SerializeField] private ItemDatabase itemDatabase;

        [Header("Spawn Layout")]
        [SerializeField] private Vector3 startPosition = new Vector3(-2.5f, 0.4f, 3.5f);
        [SerializeField] private float itemSpacing = 1.0f;

        private bool _hasSpawned = false;

        public override void Spawned()
        {
            if (!HasStateAuthority || _hasSpawned) return;
            _hasSpawned = true;

            SpawnTestItems();
        }

        private void SpawnTestItems()
        {
            if (Runner == null || !Runner.IsServer) return;

            string[] itemIds = new string[]
            {
                "Mask",
                "item_gloves",
                "item_sedative",
                "item_medkit",
                "item_vaccine",
                "item_adrenaline"
            };

            for (int i = 0; i < itemIds.Length; i++)
            {
                string id = itemIds[i];
                ItemData data = itemDatabase != null ? itemDatabase.GetById(id) : null;
                if (data == null || data.dropPrefab == null)
                {
                    Debug.LogWarning($"[DatLobbyItemSpawner] Không tìm thấy dữ liệu hoặc prefab cho item '{id}'");
                    continue;
                }

                Vector3 spawnPos = startPosition + new Vector3(i * itemSpacing, 0f, 0f);
                Quaternion spawnRot = Quaternion.Euler(0f, 45f * i, 0f);

                NetworkObject spawnedObj = Runner.Spawn(data.dropPrefab, spawnPos, spawnRot, inputAuthority: null);
                if (spawnedObj != null)
                {
                    var pickup = spawnedObj.GetComponent<ItemPickupInteractable>();
                    if (pickup != null)
                    {
                        pickup.InitFromInventory(data.itemId, 1, data);
                    }

                    var rb = spawnedObj.GetComponent<Rigidbody>();
                    if (rb != null)
                    {
                        rb.isKinematic = false;
                    }
                    Debug.Log($"[DatLobbyItemSpawner] Đã spawn test item '{data.itemName}' tại {spawnPos}");
                }
            }
        }
    }
}
