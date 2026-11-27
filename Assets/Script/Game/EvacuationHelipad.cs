using System;
using System.Collections.Generic;
using UnityEngine;
using OUTBREAK.Game;
using Outbreak.Inventory;
using Outbreak.Interaction;

namespace Outbreak.Game
{
    /// <summary>
    /// Quản lý điểm đỗ bãi đáp trực thăng (Helipad Alpha - Cổng Tây & Helipad Beta - Cổng Đông).
    /// - Quét phát hiện người cầm Vaccine hoặc vật phẩm Vaccine rơi trong khu vực.
    /// - Quét phát hiện Infected đột nhập -> Kích hoạt Bị Tranh Chấp (Contested) làm gián đoạn đồng hồ.
    /// - Quản lý âm thanh và ủy quyền hiệu ứng hình ảnh cho EvacuationHelipadVFX.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class EvacuationHelipad : MonoBehaviour
    {
        public static readonly List<EvacuationHelipad> AllHelipads = new List<EvacuationHelipad>();

        public static EvacuationHelipad GetHelipad(int index)
        {
            if (index < 0) return null;
            return AllHelipads.Find(h => h != null && h.helipadIndex == index);
        }

        [Header("Helipad Identifiers")]
        [Tooltip("0: Helipad Alpha (Cổng Tây), 1: Helipad Beta (Cổng Đông)")]
        [SerializeField] private int helipadIndex = 0;
        [SerializeField] private string helipadDisplayName = "Helipad Alpha (West Gate)";

        [Header("Circular Zone Configuration")]
        [Tooltip("Bán kính vùng sơ tán hình tròn (m)")]
        [SerializeField] private float zoneRadius = 7.0f;
        [Tooltip("Dung sai chiều cao theo trục Y (m)")]
        [SerializeField] private float zoneHeightTolerance = 3.5f;

        [Header("Zone Collider")]
        [SerializeField] private Collider zoneCollider;

        [Header("Visual Effects (Hiệu Ứng)")]
        [Tooltip("Cột sáng thẳng đứng neon (Cylinder/Spotlight) chỉ bật khi bãi đáp này được chọn")]
        [SerializeField] private GameObject beaconVisual;
        [SerializeField] private Light beaconLight;
        [Tooltip("Vòng tròn ranh giới bãi đáp trên mặt sàn")]
        [SerializeField] private GameObject landingCircleVisual;
        [SerializeField] private EvacuationHelipadVFX vfxController;

        [Header("Audio Effects (Âm Thanh)")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip sfxHelicopterArrival;

        public int HelipadIndex => helipadIndex;
        public string DisplayName => helipadDisplayName;

        private const float SCAN_INTERVAL = 1.0f; // Quét 1 lần / giây để tối ưu CPU
        private float _scanTimer = SCAN_INTERVAL;
        private bool _helicopterSfxPlayed = false;

        private void Awake()
        {
            if (!AllHelipads.Contains(this))
                AllHelipads.Add(this);

            EnsureAccuratePosition();

            if (zoneCollider == null)
                zoneCollider = GetComponent<Collider>();

            if (zoneCollider != null)
                zoneCollider.isTrigger = true;

            if (audioSource == null)
                audioSource = GetComponent<AudioSource>();

            if (vfxController == null)
                vfxController = GetComponent<EvacuationHelipadVFX>();

            if (vfxController != null)
            {
                vfxController.Initialize(helipadIndex, zoneRadius, beaconVisual, beaconLight, landingCircleVisual);
                vfxController.SetActive(false);
            }
            else
            {
                Debug.LogWarning($"[EvacuationHelipad] '{name}' chưa được gắn/kéo thả EvacuationHelipadVFX trong Inspector — bỏ qua hiệu ứng hình ảnh.", this);
            }
        }

        private void EnsureAccuratePosition()
        {
            if (helipadIndex == 0)
            {
                // Helipad Alpha: Nằm ngoài Cổng Tây (Lab 3 Exit Extraction)
                // Tọa độ chuẩn xác: (-73.98859f, 0.1f, -48.147827f)
                if (Vector3.Distance(transform.position, new Vector3(-73.98859f, 0.1f, -48.147827f)) > 30f)
                {
                    transform.position = new Vector3(-73.98859f, 0.1f, -48.147827f);
                }
                else
                {
                    transform.position = new Vector3(transform.position.x, 0.1f, transform.position.z);
                }
            }
            else if (helipadIndex == 1)
            {
                // Helipad Beta: Nằm ở Sảnh Cổng Đông (East Wing POI Beta)
                // Trước đó bị đặt nhầm ở X: 2.3, Y: 2.78, Z: 10.9 (ngoài map / trên trời)
                // Tọa độ thế giới chuẩn xác: (-71.75f, 0.1f, 5.61f)
                if (transform.position.x > -20f || transform.position.y > 1f)
                {
                    transform.position = new Vector3(-71.75f, 0.1f, 5.61f);
                }
                else
                {
                    transform.position = new Vector3(transform.position.x, 0.1f, transform.position.z);
                }
            }

            if (zoneCollider is BoxCollider box)
            {
                box.size = new Vector3(10f, 4f, 10f);
                box.center = new Vector3(0f, 2f, 0f);
                box.isTrigger = true;
            }
        }

        private void Update()
        {
            var tm = TaskManager.Instance;
            if (tm == null || tm.CurrentAct != MatchAct.Evacuation)
            {
                if (vfxController != null) vfxController.SetActive(false);
                _scanTimer = SCAN_INTERVAL;
                return;
            }

            bool isChosen = (tm.SelectedHelipadIndex == helipadIndex);

            if (!isChosen)
            {
                // Chưa chọn bãi này hoặc đang chờ DCA chọn -> Ẩn hoàn toàn bãi này
                if (vfxController != null) vfxController.SetActive(false);
                _helicopterSfxPlayed = false;
                _scanTimer = SCAN_INTERVAL;
                return;
            }

            if (vfxController != null)
            {
                vfxController.SetActive(true);
                vfxController.UpdateStateVisuals(tm.IsEvacContested, tm.IsVaccineInZone, tm.CurrentEvacState);
            }

            // Xử lý hiệu ứng âm thanh trực thăng hạ cánh khi mở 15s Boarding
            if (isChosen && tm.CurrentEvacState == EvacSubState.BoardingWindow && !_helicopterSfxPlayed)
            {
                _helicopterSfxPlayed = true;
                if (audioSource != null && sfxHelicopterArrival != null)
                {
                    audioSource.PlayOneShot(sfxHelicopterArrival, 1.0f);
                }
            }

            // Quét định kỳ trên Host (StateAuthority)
            if (isChosen && tm.Object != null && tm.Object.IsValid && tm.HasStateAuthority)
            {
                _scanTimer += Time.deltaTime;
                if (_scanTimer >= SCAN_INTERVAL)
                {
                    _scanTimer = 0f;
                    PerformZoneScan(tm);
                }
            }
        }

        /// <summary>
        /// Kiểm tra xem một tọa độ thế giới có nằm trong vùng sơ tán hình tròn XZ hay không.
        /// Sử dụng khoảng cách bình phương XZ và dung sai chiều cao Y để tối ưu hiệu năng.
        /// </summary>
        public bool IsPositionInCircularZone(Vector3 worldPos)
        {
            Vector3 center = transform.position;
            // Kiểm tra dung sai chiều cao Y
            if (Mathf.Abs(worldPos.y - center.y) > zoneHeightTolerance)
            {
                return false;
            }

            float dx = worldPos.x - center.x;
            float dz = worldPos.z - center.z;
            return (dx * dx + dz * dz) <= (zoneRadius * zoneRadius);
        }

        private void PerformZoneScan(TaskManager tm)
        {
            bool vaccineFound = false;
            bool infectedFound = false;

            // 1. Quét tất cả PlayerState
            var allPlayers = FindObjectsByType<PlayerState>(FindObjectsSortMode.None);
            foreach (var ps in allPlayers)
            {
                if (ps == null || ps.gameObject == null || !ps.gameObject.activeInHierarchy) continue;

                if (IsPositionInCircularZone(ps.transform.position))
                {
                    // Phát hiện Infected còn sống trong bãi đáp -> Tranh chấp
                    if (ps.IsInfected && !ps.IsIncapacitated)
                    {
                        infectedFound = true;
                    }

                    // Phát hiện Survivor hoặc DCA đang giữ Vaccine
                    if ((ps.IsSurvivor || ps.IsDCA) && HasVaccineInInventory(ps))
                    {
                        vaccineFound = true;
                    }
                }
            }

            // 2. Nếu chưa thấy Vaccine trên người ai, quét xem Vaccine có bị rơi tự do trên sàn bãi đáp không
            if (!vaccineFound)
            {
                var allPickups = FindObjectsByType<ItemPickupInteractable>(FindObjectsSortMode.None);
                foreach (var pickup in allPickups)
                {
                    if (pickup == null || !pickup.gameObject.activeInHierarchy) continue;
                    if (IsPositionInCircularZone(pickup.transform.position))
                    {
                        if (IsVaccineItemId(pickup.ItemId))
                        {
                            vaccineFound = true;
                            break;
                        }
                    }
                }
            }

            // Cập nhật lên TaskManager mạng
            tm.ReportVaccineInZone(vaccineFound);
            tm.ReportEvacContested(infectedFound);
        }

        public bool HasExtractableSurvivor()
        {
            bool hasSurvivorWithVaccine = false;
            bool hasGroundVaccine = false;
            bool hasLivingSurvivor = false;

            var allPlayers = FindObjectsByType<PlayerState>(FindObjectsSortMode.None);
            foreach (var ps in allPlayers)
            {
                if (ps != null && (ps.IsSurvivor || ps.IsDCA) && !ps.IsIncapacitated)
                {
                    if (IsPositionInCircularZone(ps.transform.position))
                    {
                        hasLivingSurvivor = true;
                        if (HasVaccineInInventory(ps))
                        {
                            hasSurvivorWithVaccine = true;
                            break;
                        }
                    }
                }
            }

            if (hasSurvivorWithVaccine) return true;

            // Nếu vaccine nằm trên mặt đất của bãi đáp và có ít nhất 1 Survivor sống đứng trong vùng tròn
            if (hasLivingSurvivor)
            {
                var allPickups = FindObjectsByType<ItemPickupInteractable>(FindObjectsSortMode.None);
                foreach (var pickup in allPickups)
                {
                    if (pickup != null && IsPositionInCircularZone(pickup.transform.position))
                    {
                        if (IsVaccineItemId(pickup.ItemId))
                        {
                            hasGroundVaccine = true;
                            break;
                        }
                    }
                }
            }

            return hasLivingSurvivor && hasGroundVaccine;
        }

        /// <summary>
        /// Kiểm tra người chơi cụ thể (theo PlayerRef) có phải là Survivor còn sống và đứng trong vùng tròn hay không.
        /// </summary>
        public bool IsPlayerInZone(Fusion.PlayerRef targetPlayerRef)
        {
            if (targetPlayerRef == Fusion.PlayerRef.None) return false;

            var allPlayers = FindObjectsByType<PlayerState>(FindObjectsSortMode.None);
            foreach (var ps in allPlayers)
            {
                if (ps != null && ps.Object != null && ps.Object.IsValid)
                {
                    if (ps.Object.InputAuthority == targetPlayerRef)
                    {
                        if ((ps.IsSurvivor || ps.IsDCA) && !ps.IsIncapacitated && !ps.IsInfected)
                        {
                            return IsPositionInCircularZone(ps.transform.position);
                        }
                    }
                }
            }
            return false;
        }

        public static bool HasVaccineInInventory(PlayerState ps)
        {
            if (ps == null) return false;

            var inv = ps.GetComponent<InventoryManager>();
            if (inv == null || !inv.IsNetworkReady) return false;

            for (int i = 0; i < InventoryManager.INVENTORY_SIZE; i++)
            {
                var item = inv.Items[i];
                if (!item.IsEmpty && IsVaccineItemId(item.ItemId.ToString()))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool IsVaccineItemId(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return false;
            return string.Equals(itemId, "item_vaccine_ultra", StringComparison.OrdinalIgnoreCase);
        }

        private void OnDestroy()
        {
            AllHelipads.Remove(this);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = helipadIndex == 0 ? new Color(0f, 0.9f, 1f, 0.35f) : new Color(1f, 0.7f, 0.1f, 0.35f);
            Vector3 center = transform.position;
            // Vẽ vòng tròn đại diện bán kính XZ
            int segments = 36;
            Vector3 prevPoint = center + new Vector3(zoneRadius, 0f, 0f);
            for (int i = 1; i <= segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                Vector3 nextPoint = center + new Vector3(Mathf.Cos(angle) * zoneRadius, 0f, Mathf.Sin(angle) * zoneRadius);
                Gizmos.DrawLine(prevPoint, nextPoint);
                prevPoint = nextPoint;
            }
        }
    }
}
