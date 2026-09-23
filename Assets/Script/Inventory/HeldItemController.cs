using UnityEngine;
using Fusion;
using Outbreak.Inventory;

namespace Outbreak.Inventory
{
    /// <summary>
    /// Quản lý hiển thị model 3D của vật phẩm cầm trên tay:
    /// - Đối với người chơi khác nhìn vào: Tay nhân vật vẫn buông xuống theo animation tự nhiên,
    ///   nhưng cầm theo vật phẩm gắn trên bone tay phải (itemHoldPoint).
    /// - Đối với người đang chơi (local player): Camera góc nhìn thứ nhất thấy trực tiếp vật phẩm
    ///   ở góc dưới bên phải màn hình (First-Person Viewmodel) với hiệu ứng nhịp thở / bước đi,
    ///   tránh hoàn toàn tình trạng bẻ xương tay gây méo/lỗi model nhân vật.
    /// </summary>
    public class HeldItemController : NetworkBehaviour
    {
        [Header("World References (cho người khác nhìn)")]
        [Tooltip("Empty GameObject gắn trên bone tay phải của character model (R_Hand)")]
        [SerializeField] private Transform itemHoldPoint;

        [Header("Components")]
        [Tooltip("InventoryManager của nhân vật này (tự tìm nếu để trống)")]
        [SerializeField] private InventoryManager inventoryManager;

        [Tooltip("PlayerCamera để lấy camera của người chơi cục bộ")]
        [SerializeField] private PlayerCamera playerCameraComponent;

        [Header("Viewmodel Options")]
        [Tooltip("Bật/tắt hiển thị mô hình 3D trên Camera người cầm. Mặc định tắt (false) để tầm nhìn camera luôn sạch sẽ, thông thoáng.")]
        [SerializeField] private bool enableCameraViewModel = false;

        // ── Trạng thái nội bộ ─────────────────────────────────────────────
        private GameObject _worldVisual;     // Visual gắn trên tay model nhân vật (cho người khác)
        private GameObject _cameraVisual;    // Visual First-Person gắn trước Camera (cho người cầm)
        private Transform  _cameraAnchor;    // Điểm neo trên Camera với hiệu ứng sway / bobbing

        private int    _lastSlotIndex = -99;
        private string _lastItemId    = null;

        // Hoạt ảnh Viewmodel (Bobbing & Use)
        private float _useAnimTimer = 0f;
        private const float USE_ANIM_DURATION = 0.35f;

        // ─────────────────────────────────────────────────────────────────

        private void Awake()
        {
            if (inventoryManager == null)
                inventoryManager = GetComponentInParent<InventoryManager>();

            if (playerCameraComponent == null)
                playerCameraComponent = GetComponent<PlayerCamera>();

            // Dọn dẹp bất kỳ anchor hay visual 3D cũ nào trên camera để đảm bảo tầm nhìn luôn sạch sẽ
            Camera cam = GetPlayerCamera();
            if (cam != null)
            {
                Transform existing = cam.transform.Find("HeldItem_CameraAnchor");
                if (existing != null)
                {
                    Destroy(existing.gameObject);
                }
            }

            if (itemHoldPoint == null)
            {
                // Tự tìm bone R_Hand nếu chưa assign
                Transform rHand = FindDeepChild(transform, "R_Hand");
                if (rHand != null)
                {
                    Transform existing = rHand.Find("heltpoint");
                    if (existing == null) existing = rHand.Find("ItemHoldPoint");
                    if (existing != null)
                    {
                        itemHoldPoint = existing;
                    }
                    else
                    {
                        GameObject hp = new GameObject("ItemHoldPoint");
                        hp.transform.SetParent(rHand, false);
                        hp.transform.localPosition = new Vector3(0.012f, 0.06f, -0.016f);
                        itemHoldPoint = hp.transform;
                    }
                }
            }
        }

        private Transform FindDeepChild(Transform parent, string name)
        {
            foreach (Transform child in parent)
            {
                if (string.Equals(child.name, name, System.StringComparison.OrdinalIgnoreCase))
                    return child;
                Transform found = FindDeepChild(child, name);
                if (found != null) return found;
            }
            return null;
        }

        private void OnEnable()
        {
            UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
            Camera.onPreCull += OnCameraPreCull;
        }

        private void OnDisable()
        {
            UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            Camera.onPreCull -= OnCameraPreCull;
        }

        private void OnBeginCameraRendering(UnityEngine.Rendering.ScriptableRenderContext context, Camera cam)
        {
            HandleCameraVisibility(cam);
        }

        private void OnCameraPreCull(Camera cam)
        {
            HandleCameraVisibility(cam);
        }

        private void HandleCameraVisibility(Camera cam)
        {
            Camera myLocalCam = GetPlayerCamera();
            bool isMyCamera = (cam != null && myLocalCam != null && cam == myLocalCam);

            // 1. First-Person Viewmodel (_cameraVisual):
            // Chỉ hiển thị trên Camera góc nhìn thứ 1 nếu enableCameraViewModel = true.
            // Mặc định luôn tắt để giữ màn hình người chơi sạch sẽ, tầm nhìn thông thoáng.
            if (_cameraVisual != null)
            {
                _cameraVisual.SetActive(enableCameraViewModel && isMyCamera);
            }

            // 2. World Model trên tay (_worldVisual):
            // Luôn hiển thị trên tay cho mọi camera khác (Scene View, người khác nhìn vào).
            // Với chính camera thứ 1 của mình: ẩn để không bị vướng khi nhìn xuống chân.
            if (_worldVisual != null)
            {
                _worldVisual.SetActive(!isMyCamera);
            }
        }

        private void LateUpdate()
        {
            UpdateHeldVisual();
            UpdateViewmodelBobbing();
        }

        private void OnDestroy()
        {
            ClearVisuals();
            if (_cameraAnchor != null)
            {
                Destroy(_cameraAnchor.gameObject);
                _cameraAnchor = null;
            }
        }

        // ─────────────────────────────── Core Logic ───────────────────────

        /// <summary>
        /// Cập nhật hiển thị khi đổi slot hoặc thay đổi item trong ô toolbar.
        /// </summary>
        private void UpdateHeldVisual()
        {
            if (inventoryManager == null) return;
            // Networked properties can only be read after Spawned() — guard here
            if (inventoryManager.Object == null || !inventoryManager.Object.IsValid) return;

            int    currentSlot = inventoryManager.SelectedSlotIndex;
            string currentId   = string.Empty;

            if (currentSlot >= 0 && currentSlot < InventoryManager.INVENTORY_SIZE)
            {
                var item = inventoryManager.Items[currentSlot];
                if (!item.IsEmpty)
                    currentId = item.ItemId.ToString();
            }

            if (currentSlot == _lastSlotIndex && currentId == _lastItemId)
                return;

            _lastSlotIndex = currentSlot;
            _lastItemId    = currentId;

            ClearVisuals();

            if (!string.IsNullOrEmpty(currentId))
            {
                ItemData data = inventoryManager.itemDatabase != null
                    ? inventoryManager.itemDatabase.GetById(currentId)
                    : null;

                if (data != null)
                {
                    SpawnVisuals(data);
                }
            }
        }

        /// <summary>
        /// Tạo cả 2 bản hiển thị:
        /// 1. World visual trên bone tay phải (cho người ngoài nhìn).
        /// 2. Camera viewmodel visual trên góc phải camera (cho người cầm nhìn).
        /// </summary>
        private void SpawnVisuals(ItemData data)
        {
            if (data.dropPrefab == null)
            {
                Debug.LogWarning($"[HeldItemController] '{data.itemName}' không có dropPrefab.", this);
                return;
            }

            bool isLocal = IsLocalPlayer();

            // ── 1. Tạo World Visual trên tay nhân vật (bone R_Hand) ─────────
            if (itemHoldPoint != null)
            {
                _worldVisual = Instantiate(data.dropPrefab.gameObject, itemHoldPoint);
                _worldVisual.name = $"WorldVisual_{data.itemId}";
                StripPhysicsAndNetwork(_worldVisual);

                _worldVisual.transform.localPosition = data.heldPositionOffset;
                _worldVisual.transform.localRotation = Quaternion.Euler(data.heldRotationOffset);
                float scale = data.heldScale > 0.01f ? data.heldScale : 0.7f;
                _worldVisual.transform.localScale = Vector3.one * scale;

                // Mặc định luôn bật trên tay để người chơi khác và Scene View nhìn thấy
                _worldVisual.SetActive(true);
            }

            // ── 2. Tạo First-Person Viewmodel trên Camera của người cầm ──────
            // TẮT HOÀN TOÀN MÔ HÌNH ITEM 3D SPAWN TRÊN CAMERA THEO YÊU CẦU:
            // Giữ nguyên 100% logic dữ liệu túi đồ, slot selection, chỉ số và tính năng sử dụng item.
            if (isLocal && enableCameraViewModel)
            {
                Camera cam = GetPlayerCamera();
                if (cam != null)
                {
                    EnsureCameraAnchor(cam);

                    _cameraVisual = Instantiate(data.dropPrefab.gameObject, _cameraAnchor);
                    _cameraVisual.name = $"ViewmodelVisual_{data.itemId}";
                    StripPhysicsAndNetwork(_cameraVisual);

                    // Gán vào layer Viewmodel (Layer 6)
                    int vmLayer = LayerMask.NameToLayer("Viewmodel");
                    if (vmLayer < 0) vmLayer = 6;
                    SetLayerRecursive(_cameraVisual, vmLayer);

                    // Tắt đổ bóng của Viewmodel để không tạo bóng lơ lửng dưới sàn
                    foreach (var r in _cameraVisual.GetComponentsInChildren<Renderer>(true))
                    {
                        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    }

                    // Áp toạ độ & góc xoay chuẩn đẹp cho góc nhìn thứ nhất (bên tay phải màn hình)
                    GetCameraViewModelConfig(data.itemId, out Vector3 vmPos, out Quaternion vmRot, out Vector3 vmScale);
                    _cameraVisual.transform.localPosition = vmPos;
                    _cameraVisual.transform.localRotation = vmRot;
                    _cameraVisual.transform.localScale    = vmScale;

                    // Mặc định ẩn, chỉ bật khi Camera góc nhìn thứ nhất (playerCamera) bắt đầu vẽ
                    _cameraVisual.SetActive(false);
                }
            }

            Debug.Log($"[HeldItemController] Held item active: '{data.itemName}' (IsLocal={isLocal}, CameraVisual={enableCameraViewModel}).");
        }

        private bool IsLocalPlayer()
        {
            if (Object != null && Object.IsValid)
            {
                return HasInputAuthority;
            }
            // Fallback khi test offline đơn lẻ
            return true;
        }

        private Camera GetPlayerCamera()
        {
            if (playerCameraComponent != null && playerCameraComponent.Camera != null)
                return playerCameraComponent.Camera;

            return Camera.main;
        }

        private void EnsureCameraAnchor(Camera cam)
        {
            if (_cameraAnchor == null)
            {
                Transform existing = cam.transform.Find("HeldItem_CameraAnchor");
                if (existing != null)
                {
                    _cameraAnchor = existing;
                }
                else
                {
                    GameObject anchorGO = new GameObject("HeldItem_CameraAnchor");
                    anchorGO.transform.SetParent(cam.transform, false);
                    anchorGO.transform.localPosition = Vector3.zero;
                    anchorGO.transform.localRotation = Quaternion.identity;
                    anchorGO.transform.localScale    = Vector3.one;
                    _cameraAnchor = anchorGO.transform;
                }
            }
        }

        /// <summary>
        /// Tọa độ, góc xoay và kích thước tối ưu cho từng loại vật phẩm
        /// khi hiển thị ở góc dưới bên phải màn hình Camera người chơi.
        /// </summary>
        private void GetCameraViewModelConfig(string itemId, out Vector3 localPos, out Quaternion localRot, out Vector3 localScale)
        {
            string id = itemId != null ? itemId.ToLower() : "";

            if (id.Contains("medkit"))
            {
                // Vali cứu thương: góc nhìn nghiêng 3/4 thấy rõ quai xách và chữ thập đỏ
                localPos = new Vector3(0.24f, -0.18f, 0.44f);
                localRot = Quaternion.Euler(15f, -35f, 10f);
                localScale = Vector3.one * 0.38f;
            }
            else if (id.Contains("vaccine"))
            {
                // Ống tiêm Vaccine: cầm chếch lên, thấy rõ chất lỏng xanh phát quang
                localPos = new Vector3(0.22f, -0.15f, 0.40f);
                localRot = Quaternion.Euler(20f, -25f, -15f);
                localScale = Vector3.one * 0.60f;
            }
            else if (id.Contains("adrenaline"))
            {
                // Bút tiêm Adrenaline: dựng thẳng đứng nhẹ
                localPos = new Vector3(0.22f, -0.15f, 0.40f);
                localRot = Quaternion.Euler(25f, -20f, -10f);
                localScale = Vector3.one * 0.60f;
            }
            else if (id.Contains("key"))
            {
                // Chìa khóa vàng: cầm nghiêng hướng về trước
                localPos = new Vector3(0.20f, -0.14f, 0.38f);
                localRot = Quaternion.Euler(20f, -30f, 15f);
                localScale = Vector3.one * 0.45f;
            }
            else if (id.Contains("core") || id.Contains("energy"))
            {
                // Lõi năng lượng Bio-Core: hiển thị nổi bật khối phát quang
                localPos = new Vector3(0.22f, -0.16f, 0.42f);
                localRot = Quaternion.Euler(15f, -25f, 5f);
                localScale = Vector3.one * 0.42f;
            }
            else if (id.Contains("mask"))
            {
                // Khẩu trang y tế: hiển thị ở góc tay phải
                localPos = new Vector3(0.22f, -0.15f, 0.40f);
                localRot = Quaternion.Euler(15f, -25f, 10f);
                localScale = Vector3.one * 0.55f;
            }
            else if (id.Contains("gloves"))
            {
                // Găng tay y tế: hiển thị gọn gàng
                localPos = new Vector3(0.22f, -0.16f, 0.40f);
                localRot = Quaternion.Euler(20f, -20f, 15f);
                localScale = Vector3.one * 0.55f;
            }
            else if (id.Contains("sedative"))
            {
                // Lọ thuốc an thần: xoay nhẹ thấy nhãn lọ thuốc
                localPos = new Vector3(0.22f, -0.16f, 0.38f);
                localRot = Quaternion.Euler(15f, -20f, 10f);
                localScale = Vector3.one * 0.50f;
            }
            else
            {
                // Mặc định cho mọi item khác
                localPos = new Vector3(0.24f, -0.16f, 0.42f);
                localRot = Quaternion.Euler(15f, -25f, 10f);
                localScale = Vector3.one * 0.45f;
            }
        }

        /// <summary>
        /// Hiệu ứng nhịp thở (Breathing) và bước đi (Walking Sway) cho vật phẩm cầm trên màn hình.
        /// </summary>
        private void UpdateViewmodelBobbing()
        {
            if (_cameraAnchor == null || _cameraVisual == null) return;

            float dt = Time.deltaTime;
            float t  = Time.time;

            bool isMoving = false;
            var cc = GetComponent<CharacterController>();
            if (cc != null)
            {
                Vector3 horiz = new Vector3(cc.velocity.x, 0f, cc.velocity.z);
                isMoving = horiz.sqrMagnitude > 0.04f;
            }

            // Nhịp dao động: chậm khi đứng yên (thở), nhanh hơn khi bước đi
            float bobFreq = isMoving ? 8f : 2.2f;
            float bobAmpX = isMoving ? 0.007f : 0.0018f;
            float bobAmpY = isMoving ? 0.005f : 0.0022f;

            float bobX = Mathf.Cos(t * bobFreq * 0.5f) * bobAmpX;
            float bobY = Mathf.Sin(t * bobFreq) * bobAmpY;

            // Hiệu ứng giật nhẹ khi bấm dùng vật phẩm
            if (_useAnimTimer > 0f)
            {
                _useAnimTimer -= dt;
                float progress = 1f - Mathf.Clamp01(_useAnimTimer / USE_ANIM_DURATION);
                float thrust = Mathf.Sin(progress * Mathf.PI) * 0.035f;
                bobY += thrust;
                bobX -= thrust * 0.4f;
            }

            _cameraAnchor.localPosition = new Vector3(bobX, bobY, 0f);
        }

        /// <summary>
        /// Kích hoạt hoạt ảnh dùng item trên Viewmodel (gọi khi dùng Medkit, Adrenaline, v.v.)
        /// </summary>
        public void TriggerUseAnimation()
        {
            _useAnimTimer = USE_ANIM_DURATION;
        }

        private void ClearVisuals()
        {
            if (_worldVisual != null)
            {
                Destroy(_worldVisual);
                _worldVisual = null;
            }

            if (_cameraVisual != null)
            {
                Destroy(_cameraVisual);
                _cameraVisual = null;
            }
        }

        // ─────────────────────────────── Strip Helpers ────────────────────

        /// <summary>
        /// Loại bỏ toàn bộ thành phần va chạm, vật lý, mạng để tránh xung đột
        /// </summary>
        private void StripPhysicsAndNetwork(GameObject go)
        {
            foreach (var col in go.GetComponentsInChildren<Collider>(true))
                Destroy(col);

            var rb = go.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
                Destroy(rb);
            }

            foreach (var nb in go.GetComponentsInChildren<NetworkBehaviour>(true))
                Destroy(nb);

            var netObj = go.GetComponent<NetworkObject>();
            if (netObj != null)
                Destroy(netObj);

            // Gỡ bỏ script nhặt đồ và outline trên bản visual
            foreach (var inter in go.GetComponentsInChildren<Interaction.ItemPickupInteractable>(true))
                Destroy(inter);

            foreach (var outline in go.GetComponentsInChildren<Interaction.InteractableOutline>(true))
                Destroy(outline);

            SetLayerRecursive(go, LayerMask.NameToLayer("Default"));
        }

        private static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform)
                SetLayerRecursive(child.gameObject, layer);
        }

        // ─────────────────────────────── Public API ───────────────────────

        public void ForceRefresh()
        {
            _lastSlotIndex = -99;
            _lastItemId    = null;
        }
    }
}
