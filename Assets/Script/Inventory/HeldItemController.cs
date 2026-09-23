using UnityEngine;
using Fusion;
using Outbreak.Inventory;

namespace Outbreak.Inventory
{
    /// <summary>
    /// Quản lý hiển thị model 3D của vật phẩm đang cầm trên tay nhân vật.
    ///
    /// Cách dùng trong Unity Editor:
    /// 1. Làm xong model + animation character.
    /// 2. Tạo empty GameObject tên "ItemHoldPoint", gắn làm child của bone tay phải.
    /// 3. Gắn script này lên player GameObject.
    /// 4. Kéo "ItemHoldPoint" vào field [Item Hold Point] trong Inspector.
    ///
    /// Script chạy trên TẤT CẢ client (không check InputAuthority).
    /// Dữ liệu đọc từ InventoryManager.SelectedSlotIndex vốn đã [Networked] qua Fusion.
    /// </summary>
    public class HeldItemController : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Empty GameObject gắn trên bone tay phải của character model")]
        [SerializeField] private Transform itemHoldPoint;

        [Tooltip("InventoryManager của nhân vật này (tự tìm nếu để trống)")]
        [SerializeField] private InventoryManager inventoryManager;

        // ── Trạng thái nội bộ ─────────────────────────────────────────────
        private GameObject _currentVisual;   // Instance visual đang hiển thị
        private int        _lastSlotIndex = -99;
        private string     _lastItemId    = null;

        // ─────────────────────────────────────────────────────────────────

        private void Awake()
        {
            if (inventoryManager == null)
                inventoryManager = GetComponentInParent<InventoryManager>();

            if (inventoryManager == null)
                Debug.LogWarning("[HeldItemController] Không tìm thấy InventoryManager trong parent!", this);

            if (itemHoldPoint == null)
                Debug.LogWarning("[HeldItemController] itemHoldPoint chưa được assign trong Inspector!", this);
        }

        /// <summary>
        /// LateUpdate chạy SAU khi Animator cập nhật vị trí bone,
        /// đảm bảo item luôn bám đúng theo vị trí tay sau animation.
        /// </summary>
        private void LateUpdate()
        {
            UpdateHeldVisual();
        }

        // ─────────────────────────────── Core Logic ───────────────────────

        /// <summary>
        /// Đọc slot đang chọn từ InventoryManager (Networked), so sánh với
        /// frame trước. Chỉ rebuild visual khi có thay đổi để tránh Instantiate mỗi frame.
        /// </summary>
        private void UpdateHeldVisual()
        {
            if (inventoryManager == null || !inventoryManager.IsNetworkReady || itemHoldPoint == null) return;

            int    currentSlot = inventoryManager.SelectedSlotIndex;
            string currentId   = string.Empty;

            // Lấy itemId của slot đang chọn
            if (currentSlot >= 0 && currentSlot < InventoryManager.INVENTORY_SIZE)
            {
                var item = inventoryManager.Items[currentSlot];
                if (!item.IsEmpty)
                    currentId = item.ItemId.ToString();
            }

            // Không có gì thay đổi → bỏ qua
            if (currentSlot == _lastSlotIndex && currentId == _lastItemId)
                return;

            _lastSlotIndex = currentSlot;
            _lastItemId    = currentId;

            // Xóa visual cũ
            ClearVisual();

            // Spawn visual mới nếu slot có item
            if (!string.IsNullOrEmpty(currentId))
            {
                ItemData data = inventoryManager.itemDatabase != null
                    ? inventoryManager.itemDatabase.GetById(currentId)
                    : null;

                if (data != null)
                    SpawnVisual(data);
            }
        }

        /// <summary>
        /// Instantiate dropPrefab làm visual cầm tay.
        /// Strip toàn bộ Collider / Rigidbody / NetworkObject / NetworkBehaviour
        /// để tránh xung đột vật lý và mạng.
        /// Áp dụng offset từ ItemData (chỉnh trong Inspector của mỗi asset).
        /// </summary>
        private void SpawnVisual(ItemData data)
        {
            if (data.dropPrefab == null)
            {
                Debug.LogWarning($"[HeldItemController] '{data.itemName}' không có dropPrefab.", this);
                return;
            }

            // Instantiate vào itemHoldPoint
            _currentVisual      = Instantiate(data.dropPrefab.gameObject, itemHoldPoint);
            _currentVisual.name = $"HeldVisual_{data.itemId}";

            // Xóa toàn bộ thành phần không cần thiết cho visual
            StripPhysicsAndNetwork(_currentVisual);

            // Áp dụng offset (chỉnh trong Inspector của ItemData asset)
            _currentVisual.transform.localPosition = data.heldPositionOffset;
            _currentVisual.transform.localRotation = Quaternion.Euler(data.heldRotationOffset);
            _currentVisual.transform.localScale    = Vector3.one * data.heldScale;

            Debug.Log($"[HeldItemController] Spawned held visual '{data.itemName}'.");
        }

        /// <summary>
        /// Hủy visual đang hiển thị trên tay (nếu có).
        /// </summary>
        private void ClearVisual()
        {
            if (_currentVisual != null)
            {
                Destroy(_currentVisual);
                _currentVisual = null;
            }
        }

        // ─────────────────────────────── Strip Helpers ────────────────────

        /// <summary>
        /// Loại bỏ Collider, Rigidbody, NetworkBehaviour, NetworkObject
        /// khỏi object visual để tránh tương tác vật lý và mạng không mong muốn.
        /// </summary>
        private void StripPhysicsAndNetwork(GameObject go)
        {
            // Colliders
            foreach (var col in go.GetComponentsInChildren<Collider>(true))
                Destroy(col);

            // Rigidbody
            var rb = go.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
                Destroy(rb);
            }

            // NetworkBehaviour (phải xóa trước NetworkObject)
            foreach (var nb in go.GetComponentsInChildren<NetworkBehaviour>(true))
                Destroy(nb);

            // NetworkObject
            var netObj = go.GetComponent<NetworkObject>();
            if (netObj != null)
                Destroy(netObj);

            // Chuyển về layer Default để không va chạm/raycast nhầm
            SetLayerRecursive(go, LayerMask.NameToLayer("Default"));
        }

        private static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform)
                SetLayerRecursive(child.gameObject, layer);
        }

        // ─────────────────────────────── Public API ───────────────────────

        /// <summary>
        /// Buộc làm mới visual ngay lập tức (gọi từ ngoài nếu cần).
        /// Ví dụ: sau khi swap item hoặc khi cần đảm bảo sync.
        /// </summary>
        public void ForceRefresh()
        {
            _lastSlotIndex = -99;
            _lastItemId    = null;
        }
    }
}
