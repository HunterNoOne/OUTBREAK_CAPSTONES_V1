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
        [SerializeField] public Transform itemHoldPoint;

        [Tooltip("InventoryManager của nhân vật này (tự tìm nếu để trống)")]
        [SerializeField] private InventoryManager inventoryManager;

        [Header("Local Player Visibility")]
        [Tooltip("Nếu bật, ẩn mesh model 3D của các vật phẩm tiêu hao/sử dụng đối với góc nhìn Main Camera của Local Player (Survivor / DCA) để tránh che tầm nhìn.")]
        [SerializeField] private bool hideVisualForLocalPlayer = true;

        [Header("First-Person Corner Viewmodel (Tools Only)")]
        [Tooltip("Bật chế độ giữ cố định các công cụ (Đèn pin, Súng điện, Radar, Gậy, Tablet) khuất thấp ở góc dưới bên phải màn hình Local Player")]
        [SerializeField] private bool useFirstPersonCornerViewmodel = true;

        [Tooltip("Offset góc dưới phải cho Đèn Pin (so với Main Camera: X=Phải, Y=Lên/Xuống, Z=Tới)")]
        [SerializeField] private Vector3 fpFlashlightCameraOffset = new Vector3(0.28f, -0.26f, 0.42f);
        [SerializeField] private Vector3 fpFlashlightRotationEuler = new Vector3(4f, -95f, 2f);
        [SerializeField] private float fpFlashlightScale = 0.28f;

        [Tooltip("Offset góc dưới phải cho Súng Điện (so với Main Camera)")]
        [SerializeField] private Vector3 fpPistolCameraOffset = new Vector3(0.26f, -0.24f, 0.40f);
        [SerializeField] private Vector3 fpPistolRotationEuler = new Vector3(0f, 180f, 0f);
        [SerializeField] private float fpPistolScale = 0.36f;

        [Tooltip("Offset góc dưới phải cho Radar (nghiêng màn hình hướng về mắt người chơi)")]
        [SerializeField] private Vector3 fpRadarCameraOffset = new Vector3(0.25f, -0.20f, 0.38f);
        [SerializeField] private Vector3 fpRadarRotationEuler = new Vector3(-25f, 165f, 0f);
        [SerializeField] private float fpRadarScale = 0.26f;

        [Tooltip("Offset góc dưới phải cho Gậy Gỗ Phòng Vệ")]
        [SerializeField] private Vector3 fpStickCameraOffset = new Vector3(0.32f, -0.34f, 0.44f);
        [SerializeField] private Vector3 fpStickRotationEuler = new Vector3(65f, -15f, -10f);
        [SerializeField] private float fpStickScale = 0.85f;

        [Tooltip("Offset góc dưới cho Máy Tính Bảng DCA (hạ thấp vừa tầm đọc màn hình)")]
        [SerializeField] private Vector3 fpTabletCameraOffset = new Vector3(0.18f, -0.18f, 0.42f);
        [SerializeField] private Vector3 fpTabletRotationEuler = new Vector3(18f, -12f, 0f);
        [SerializeField] private float fpTabletScale = 0.72f;

        [Tooltip("Offset góc dưới phải mặc định cho các Tool sửa chữa khác")]
        [SerializeField] private Vector3 fpDefaultToolCameraOffset = new Vector3(0.26f, -0.25f, 0.38f);
        [SerializeField] private Vector3 fpDefaultToolRotationEuler = new Vector3(10f, -20f, 0f);
        [SerializeField] private float fpDefaultToolScale = 0.35f;

        // ── Trạng thái nội bộ & Cache FPS ─────────────────────────────────
        private GameObject _currentVisual;   // Instance visual đang hiển thị
        private int        _lastSlotIndex = -99;
        private string     _lastItemId    = null;
        private bool       _lastAppliedHideState = false;
        private bool       _hasAppliedHideState  = false;
        private bool       _currentIsVisibleTool = false;

        private PlayerController            _cachedPlayerController;
        private NetworkObject               _cachedNetObj;
        private OUTBREAK.Game.PlayerState   _cachedPlayerState;
        private PlayerCamera                _cachedPlayerCamera;

        private Renderer[]                  _cachedRenderers;
        private Canvas[]                    _cachedCanvases;
        private UnityEngine.UI.Graphic[]    _cachedGraphics;

        public bool IsLocalPlayer()
        {
            if (inventoryManager != null && inventoryManager.Object != null && inventoryManager.Object.IsValid)
            {
                return inventoryManager.HasInputAuthority;
            }

            if (_cachedPlayerController == null)
                _cachedPlayerController = GetComponent<PlayerController>() ?? GetComponentInParent<PlayerController>();
            if (_cachedPlayerController != null && _cachedPlayerController.Object != null && _cachedPlayerController.Object.IsValid)
            {
                return _cachedPlayerController.HasInputAuthority;
            }

            if (_cachedNetObj == null)
                _cachedNetObj = GetComponent<NetworkObject>() ?? GetComponentInParent<NetworkObject>();
            if (_cachedNetObj != null && _cachedNetObj.IsValid)
            {
                return _cachedNetObj.HasInputAuthority;
            }

            return false;
        }

        /// <summary>
        /// Phân loại xem vật phẩm đang cầm có phải là Tool / Vũ khí được phép hiện ở góc dưới màn hình FPS hay không.
        /// Các vật phẩm sử dụng / tiêu hao / nguyên liệu (Medkit, Vaccine, Thuốc, Giấy, Hạt giống, Than...) trả về false để ẩn hoàn toàn khỏi Main Camera.
        /// </summary>
        public static bool IsFirstPersonVisibleTool(string itemId, ItemData data = null)
        {
            if (string.IsNullOrEmpty(itemId)) return false;
            string id = itemId.ToLowerInvariant();

            if (id.Contains("flashlight") ||
                id.Contains("electric_pistol") ||
                id.Contains("taser") ||
                id.Contains("radar") ||
                id.Contains("scanner") ||
                id.Contains("walking_stick") ||
                id.Contains("stick") ||
                id.Contains("cane") ||
                id.Contains("dca_tablet") ||
                id.Contains("tablet") ||
                id.Contains("repair_tool"))
            {
                return true;
            }

            if (data != null && data.itemType == ItemType.Weapon)
            {
                return true;
            }

            return false;
        }

        public bool ShouldHideForLocalPlayer()
        {
            if (!hideVisualForLocalPlayer) return false;
            if (!IsLocalPlayer()) return false;

            if (_cachedPlayerState == null)
                _cachedPlayerState = GetComponent<OUTBREAK.Game.PlayerState>() ?? GetComponentInParent<OUTBREAK.Game.PlayerState>();

            if (_cachedPlayerState != null && _cachedPlayerState.IsNetworkReady && _cachedPlayerState.IsInfected)
            {
                return false;
            }

            // Nếu đang cầm Tool / Vũ khí -> Hiển thị ở góc dưới màn hình (KHÔNG ẩn)
            if (!string.IsNullOrEmpty(_lastItemId))
            {
                ItemData data = (inventoryManager != null && inventoryManager.itemDatabase != null)
                    ? inventoryManager.itemDatabase.GetById(_lastItemId)
                    : null;
                if (IsFirstPersonVisibleTool(_lastItemId, data))
                {
                    return false;
                }
            }

            // Tất cả các vật phẩm sử dụng (Consumable, Medkit, Vaccine, Thuốc, Nguyên liệu, Giấy, Hạt giống...)
            // đều KHÔNG cho xuất hiện lên Main Camera của người chơi Local!
            return true;
        }

        // ─────────────────────────────────────────────────────────────────

        private void Awake()
        {
            if (inventoryManager == null)
                inventoryManager = GetComponent<InventoryManager>();

            if (inventoryManager == null)
                inventoryManager = GetComponentInParent<InventoryManager>();

            if (inventoryManager == null)
                Debug.LogWarning("[HeldItemController] Không tìm thấy InventoryManager trong parent!", this);

            _cachedPlayerController = GetComponent<PlayerController>() ?? GetComponentInParent<PlayerController>();
            _cachedNetObj = GetComponent<NetworkObject>() ?? GetComponentInParent<NetworkObject>();
            _cachedPlayerState = GetComponent<OUTBREAK.Game.PlayerState>() ?? GetComponentInParent<OUTBREAK.Game.PlayerState>();
            _cachedPlayerCamera = GetComponent<PlayerCamera>() ?? GetComponentInParent<PlayerCamera>();

            EnsureHoldPoint();
        }

        private void EnsureHoldPoint()
        {
            if (itemHoldPoint != null) return;

            Transform found = transform.Find("ItemHoldPoint");
            if (found == null)
            {
                foreach (Transform child in GetComponentsInChildren<Transform>(true))
                {
                    if (child.name.Equals("ItemHoldPoint", System.StringComparison.OrdinalIgnoreCase))
                    {
                        found = child;
                        break;
                    }
                }
            }

            if (found == null)
            {
                Animator anim = GetComponentInChildren<Animator>();
                if (anim != null && anim.isHuman)
                {
                    Transform rightHand = anim.GetBoneTransform(HumanBodyBones.RightHand);
                    if (rightHand != null)
                    {
                        GameObject hp = new GameObject("ItemHoldPoint");
                        hp.transform.SetParent(rightHand, false);
                        hp.transform.localPosition = new Vector3(0.025f, 0.03f, 0f);
                        found = hp.transform;
                    }
                }
            }

            if (found != null)
            {
                itemHoldPoint = found;
            }
            else
            {
                Debug.LogWarning("[HeldItemController] itemHoldPoint chưa được assign trong Inspector!", this);
            }
        }

        /// <summary>
        /// LateUpdate chạy SAU khi Animator và PlayerCamera cập nhật vị trí,
        /// đảm bảo item luôn bám đúng theo vị trí tay (cho Remote Player) hoặc góc dưới màn hình (cho Local Player).
        /// </summary>
        private void LateUpdate()
        {
            UpdateHeldVisual();
            ApplyLocalHiding(force: false);
            UpdateFirstPersonCornerPose();
        }

        private void CacheVisualComponents()
        {
            if (_currentVisual == null)
            {
                _cachedRenderers = null;
                _cachedCanvases = null;
                _cachedGraphics = null;
                return;
            }

            _cachedRenderers = _currentVisual.GetComponentsInChildren<Renderer>(true);
            _cachedCanvases  = _currentVisual.GetComponentsInChildren<Canvas>(true);
            _cachedGraphics  = _currentVisual.GetComponentsInChildren<UnityEngine.UI.Graphic>(true);
        }

        private void ApplyLocalHiding(bool force = false)
        {
            if (_currentVisual == null) return;

            bool isLocalToHide = ShouldHideForLocalPlayer();
            if (!force && _hasAppliedHideState && _lastAppliedHideState == isLocalToHide)
                return;

            _hasAppliedHideState  = true;
            _lastAppliedHideState = isLocalToHide;

            if (_cachedRenderers == null)
                CacheVisualComponents();

            if (isLocalToHide)
            {
                // Local player cầm vật phẩm sử dụng: Đặt sang layer "LocalPlayer" (Layer 8)
                // Main Camera của Local Player (First-Person) đã culling layer này nên KHÔNG xuất hiện lên màn hình người chơi,
                // trong khi các người chơi khác (Remote Camera) vẫn thấy trên tay nhân vật bình thường.
                int localPlayerLayer = LayerMask.NameToLayer("LocalPlayer");
                if (localPlayerLayer >= 0)
                {
                    SetLayerRecursive(_currentVisual, localPlayerLayer);
                }

                if (_cachedPlayerCamera == null)
                    _cachedPlayerCamera = GetComponent<PlayerCamera>() ?? GetComponentInParent<PlayerCamera>();
                if (_cachedPlayerCamera != null && _cachedPlayerCamera.Camera != null && localPlayerLayer >= 0)
                {
                    _cachedPlayerCamera.Camera.cullingMask &= ~(1 << localPlayerLayer);
                }
            }
            else
            {
                // Tool / Súng hoặc Remote players: Đặt layer Default để hiển thị
                int defaultLayer = LayerMask.NameToLayer("Default");
                if (defaultLayer >= 0)
                {
                    SetLayerRecursive(_currentVisual, defaultLayer);
                }
            }

            if (_cachedRenderers != null)
            {
                bool castShadow = !IsLocalPlayer();
                for (int i = 0; i < _cachedRenderers.Length; i++)
                {
                    Renderer r = _cachedRenderers[i];
                    if (r == null) continue;
                    r.enabled = true;
                    r.shadowCastingMode = castShadow
                        ? UnityEngine.Rendering.ShadowCastingMode.On
                        : UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }

            if (_cachedCanvases != null)
            {
                for (int i = 0; i < _cachedCanvases.Length; i++)
                {
                    if (_cachedCanvases[i] != null)
                        _cachedCanvases[i].enabled = !isLocalToHide;
                }
            }

            if (_cachedGraphics != null)
            {
                for (int i = 0; i < _cachedGraphics.Length; i++)
                {
                    if (_cachedGraphics[i] != null)
                        _cachedGraphics[i].enabled = !isLocalToHide;
                }
            }
        }

        /// <summary>
        /// Giữ cố định súng / công cụ (Tool) khuất thấp ở góc dưới bên phải màn hình đối với Local Player
        /// để không bị vung lên che giữa màn hình khi di chuyển.
        /// </summary>
        private void UpdateFirstPersonCornerPose()
        {
            if (!useFirstPersonCornerViewmodel || _currentVisual == null || !_currentIsVisibleTool)
                return;

            if (!IsLocalPlayer() || ShouldHideForLocalPlayer())
                return;

            if (_cachedPlayerCamera == null)
                _cachedPlayerCamera = GetComponent<PlayerCamera>() ?? GetComponentInParent<PlayerCamera>();

            Camera cam = (_cachedPlayerCamera != null && _cachedPlayerCamera.Camera != null)
                ? _cachedPlayerCamera.Camera
                : Camera.main;
            if (cam == null) return;

            Transform camTr = cam.transform;
            string id = (_lastItemId ?? string.Empty).ToLowerInvariant();

            Vector3 camOffset;
            Vector3 rotEuler;
            float targetWorldScale;

            if (id.Contains("flashlight"))
            {
                camOffset = fpFlashlightCameraOffset;
                rotEuler = fpFlashlightRotationEuler;
                targetWorldScale = fpFlashlightScale;
            }
            else if (id.Contains("electric_pistol") || id.Contains("taser"))
            {
                camOffset = fpPistolCameraOffset;
                rotEuler = fpPistolRotationEuler;
                targetWorldScale = fpPistolScale;
            }
            else if (id.Contains("radar") || id.Contains("scanner"))
            {
                camOffset = fpRadarCameraOffset;
                rotEuler = fpRadarRotationEuler;
                targetWorldScale = fpRadarScale;
            }
            else if (id.Contains("stick") || id.Contains("cane"))
            {
                camOffset = fpStickCameraOffset;
                rotEuler = fpStickRotationEuler;
                targetWorldScale = fpStickScale;
            }
            else if (id.Contains("tablet"))
            {
                camOffset = fpTabletCameraOffset;
                rotEuler = fpTabletRotationEuler;
                targetWorldScale = fpTabletScale;
            }
            else
            {
                camOffset = fpDefaultToolCameraOffset;
                rotEuler = fpDefaultToolRotationEuler;
                targetWorldScale = fpDefaultToolScale;
            }

            _currentVisual.transform.position = camTr.position
                + camTr.right * camOffset.x
                + camTr.up * camOffset.y
                + camTr.forward * camOffset.z;

            _currentVisual.transform.rotation = camTr.rotation * Quaternion.Euler(rotEuler);

            Transform parent = _currentVisual.transform.parent;
            if (parent != null)
            {
                Vector3 pScale = parent.lossyScale;
                float sx = Mathf.Abs(pScale.x) > 0.0001f ? targetWorldScale / pScale.x : targetWorldScale;
                float sy = Mathf.Abs(pScale.y) > 0.0001f ? targetWorldScale / pScale.y : targetWorldScale;
                float sz = Mathf.Abs(pScale.z) > 0.0001f ? targetWorldScale / pScale.z : targetWorldScale;
                _currentVisual.transform.localScale = new Vector3(sx, sy, sz);
            }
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
            GameObject source = ResolveHeldModel(data);
            if (source == null)
            {
                Debug.LogWarning($"[HeldItemController] '{data.itemName}' không có model cầm tay.", this);
                return;
            }

            _currentVisual = Instantiate(source, itemHoldPoint);
            _currentVisual.name = $"HeldVisual_{data.itemId}";
            StripPhysicsAndNetwork(_currentVisual);

            string id = data.itemId.ToLower();
            if (id.Contains("plant"))
            {
                PosePlantInHand(_currentVisual);
            }
            else if (id.Contains("seed"))
            {
                _currentVisual.transform.localRotation = Quaternion.Euler(8f, 30f, 0f);
                FitHeldSize(_currentVisual, 0.28f);
            }
            else if (id.Contains("formula") || id.Contains("paper"))
            {
                PoseFormulaPaperInHand(_currentVisual, data);
            }
            else
            {
                _currentVisual.transform.localPosition = data.heldPositionOffset;
                _currentVisual.transform.localRotation = Quaternion.Euler(data.heldRotationOffset);
                _currentVisual.transform.localScale = Vector3.one * data.heldScale;
            }

            _currentIsVisibleTool = IsFirstPersonVisibleTool(data.itemId, data);
            _hasAppliedHideState = false;
            CacheVisualComponents();
            ApplyLocalHiding(force: true);
        }

        private void PosePlantInHand(GameObject visual)
        {
            if (itemHoldPoint == null) return;
            visual.transform.SetParent(itemHoldPoint, false);

            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;
            visual.transform.localPosition = Vector3.zero;
            float height = Mathf.Max(CombinedBounds(visual).size.y, 0.001f);
            visual.transform.localScale = Vector3.one * (0.28f / height);
            visual.transform.localRotation = Quaternion.Euler(-18f, 28f, 6f);
            visual.transform.localPosition = new Vector3(0.02f, 0.04f, 0.03f);
        }

        private void PoseFormulaPaperInHand(GameObject visual, ItemData data)
        {
            visual.transform.localPosition = data.heldPositionOffset != Vector3.zero
                ? data.heldPositionOffset
                : new Vector3(0.03f, 0.04f, 0.08f);
            visual.transform.localRotation = Quaternion.Euler(
                data.heldRotationOffset != Vector3.zero
                    ? data.heldRotationOffset
                    : new Vector3(70f, -15f, 10f));
            float scale = data.heldScale > 0.05f ? data.heldScale : 0.9f;
            visual.transform.localScale = Vector3.one * scale;
        }

        private static void FitHeldSize(GameObject visual, float targetHeight)
        {
            visual.transform.localScale = Vector3.one;
            visual.transform.localPosition = Vector3.zero;
            Bounds bounds = CombinedBounds(visual);
            float height = Mathf.Max(bounds.size.y, 0.001f);
            float factor = targetHeight / height;
            visual.transform.localScale = Vector3.one * factor;

            bounds = CombinedBounds(visual);
            Transform parent = visual.transform.parent;
            Vector3 bottom = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            Vector3 localBottom = parent.InverseTransformPoint(bottom);
            visual.transform.localPosition += new Vector3(0.03f, 0.05f, 0.05f) - localBottom;
        }

        private static Bounds CombinedBounds(GameObject visual)
        {
            Renderer[] renderers = visual.GetComponentsInChildren<Renderer>(true);
            Bounds bounds = new Bounds(visual.transform.position, Vector3.one * 0.05f);
            bool found = false;
            foreach (Renderer renderer in renderers)
            {
                if (!found)
                {
                    bounds = renderer.bounds;
                    found = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }
            return bounds;
        }

        private static GameObject _formulaPaperTemplate;

        private static GameObject ResolveHeldModel(ItemData data)
        {
            if (data == null) return null;
            if (data.equipPrefab != null)
                return data.equipPrefab;
            if (data.dropPrefab != null)
                return data.dropPrefab.gameObject;

            string id = data.itemId.ToLower();
            if (id.Contains("formula") || id.Contains("paper"))
                return GetOrCreateFormulaPaperTemplate();
            if (id.Contains("plant_aloe"))
                return Resources.Load<GameObject>("Crafting/HeldPlant_Aloe");
            if (id.Contains("plant_herb"))
                return Resources.Load<GameObject>("Crafting/HeldPlant_Herb");
            if (id.Contains("plant_"))
                return Resources.Load<GameObject>("Crafting/HeldPlant_Mint");
            if (id.Contains("seed"))
                return Resources.Load<GameObject>("Crafting/WheatSeed");
            return null;
        }

        /// <summary>
        /// Fallback tờ giấy cầm tay khi ItemData chưa gắn dropPrefab (editor chưa Build).
        /// </summary>
        private static GameObject GetOrCreateFormulaPaperTemplate()
        {
            if (_formulaPaperTemplate != null)
                return _formulaPaperTemplate;

            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "FormulaPaperHeldTemplate";
            Collider col = go.GetComponent<Collider>();
            if (col != null)
                Object.Destroy(col);

            go.transform.localScale = new Vector3(0.16f, 0.22f, 1f);
            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer != null)
            {
                Shader shader = Shader.Find("HDRP/Unlit") ?? Shader.Find("HDRP/Lit") ?? Shader.Find("Unlit/Color");
                if (shader != null)
                {
                    Material mat = new Material(shader);
                    Color paper = new Color(0.96f, 0.93f, 0.84f, 1f);
                    if (mat.HasProperty("_UnlitColor")) mat.SetColor("_UnlitColor", paper);
                    else if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", paper);
                    else mat.color = paper;
                    renderer.sharedMaterial = mat;
                }
            }

            go.SetActive(false);
            Object.DontDestroyOnLoad(go);
            _formulaPaperTemplate = go;
            return _formulaPaperTemplate;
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
            _cachedRenderers = null;
            _cachedCanvases = null;
            _cachedGraphics = null;
            _hasAppliedHideState = false;
            _currentIsVisibleTool = false;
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
