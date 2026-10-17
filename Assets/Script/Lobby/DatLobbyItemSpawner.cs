using System.Collections;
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
    public class DatLobbyItemSpawner : MonoBehaviour
    {
        [Header("Database")]
        [SerializeField] private ItemDatabase itemDatabase;

        [Header("Spawn Layout")]
        [SerializeField] private Vector3 startPosition = new Vector3(-2.5f, 0.4f, 3.5f);
#pragma warning disable CS0414
        [SerializeField] private float itemSpacing = 1.0f;
#pragma warning restore CS0414

        private bool _hasSpawned = false;
        private NetworkRunner _runner;

        private void Awake()
        {
            if (itemDatabase == null)
            {
#if UNITY_EDITOR
                itemDatabase = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemDatabase>("Assets/Prefab/Invertory/ItemDatabase.asset");
#endif
            }
        }

        private void Start()
        {
            _runner = GetComponent<NetworkRunner>();
            if (_runner == null)
            {
                _runner = FindFirstObjectByType<NetworkRunner>();
            }
            StartCoroutine(SpawnRoutine());
        }

        private IEnumerator SpawnRoutine()
        {
            // Chờ NetworkRunner khởi động xong và kết nối thành công (Host/Server)
            while (_runner == null || !_runner.IsRunning || !_runner.IsServer)
            {
                if (_runner == null)
                    _runner = FindFirstObjectByType<NetworkRunner>();
                yield return new WaitForSeconds(0.5f);
            }

            // Chờ thêm 1s để player và map sẵn sàng
            yield return new WaitForSeconds(1.0f);

            if (_hasSpawned) yield break;
            _hasSpawned = true;

            SpawnTestItems();
        }

        private void Update()
        {
            if (_runner != null && _runner.IsServer && UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.f9Key.wasPressedThisFrame)
            {
                SpawnTestItems();
            }
        }

        private void SpawnTestItems()
        {
            if (_runner == null || !_runner.IsServer) return;

            var player = FindFirstObjectByType<PlayerController>();
            Vector3 basePos = player != null 
                ? player.transform.position + player.transform.forward * 1.5f + Vector3.up * 0.3f
                : startPosition;

            string[] itemIds = new string[]
            {
                "item_gold_coin",
                "item_scrap_battery",
                "item_scrap_wires",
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

                Vector3 spawnPos = basePos + new Vector3((i - 1) * itemSpacing, 0f, 0f);
                Quaternion spawnRot = Quaternion.Euler(0f, 25f * i, 0f);

                NetworkObject spawnedObj = _runner.Spawn(data.dropPrefab, spawnPos, spawnRot, inputAuthority: null);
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
                        rb.interpolation = RigidbodyInterpolation.None;
                    }
                    Debug.Log($"[DatLobbyItemSpawner] Đã spawn test item '{data.itemName}' tại {spawnPos}");
                }
            }
        }
    }
}
