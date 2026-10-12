using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using OUTBREAK.Game;
using Outbreak.Interaction;
using Outbreak.Infected;
using OUTBREAK.Core;
using OUTBREAK.DCA;

namespace OUTBREAK.UI
{
    /// <summary>
    /// Hệ thống Radar quét vật phẩm và mục tiêu đa năng phong cách Dragon/DCA Tactical Radar.
    /// Tính toán vị trí World và vẽ dấu chấm tương ứng lên lưới 2D Canvas:
    /// - Dot Prefab (Màu Vàng): Chỉ Item thông thường rơi trên map.
    /// - Dot Prefab 1 (Màu Đỏ): Chỉ người chơi Infected (Host / Client).
    /// - Dot Prefab 2 (Màu Xanh): Chỉ nhiên liệu Than (nếu có trong hộp ItemDispenserInteractable hoặc rơi trên sàn).
    /// </summary>
    public class ItemRadarScanner : MonoBehaviour
    {
        public static ItemRadarScanner Instance { get; private set; }

        [Header("References")]
        [Tooltip("Transform của Local Player (Để trống tự tìm)")]
        public Transform player;

        [Tooltip("Tâm quét tùy chọn (nếu có, radar sẽ quét quanh tâm này thay vì player, vd: Phòng DCA hoặc Máy Phát)")]
        public Transform customCenter;

        [Tooltip("UI Image của vòng tròn Radar (dùng để đo kích thước vẽ dấu chấm)")]
        public RectTransform radarBackground;

        [Tooltip("Nơi chứa các dấu chấm sinh ra (thường là con của RadarBackground)")]
        public RectTransform dotContainer;

        [Header("3 Dot Prefabs (Đã có sẵn trong Assets/Prefab/UI/RadarScanner)")]
        [Tooltip("Dot Prefab (Màu Vàng) - Chỉ item thông thường rơi trên bản đồ")]
        public GameObject dotPrefab;

        [Tooltip("Dot Prefab 1 (Màu Đỏ) - Chỉ người chơi Infected (Host / Client)")]
        public GameObject dotPrefabInfected;

        [Tooltip("Dot Prefab 2 (Màu Xanh) - Chỉ nhiên liệu Than (trong hộp hoặc rơi trên sàn)")]
        public GameObject dotPrefabFuel;

        [Tooltip("UI Image của tia quét (vạch sáng xoay vòng quanh Radar)")]
        public RectTransform sweepArm;

        [Header("Radar Settings")]
        [Tooltip("Bán kính quét ngoài đời thực (mét). Mục tiêu nằm ngoài bán kính này sẽ bị loại.")]
        public float radarWorldRadius = 50f;

        [Tooltip("Bản đồ Radar có xoay theo hướng người chơi nhìn không? (Trên Dashboard DCA nên để false để cố định hướng Bắc)")]
        public bool rotateWithPlayer = false;

        [Tooltip("Có giữ dấu chấm ở rìa radar nếu mục tiêu nằm xa hơn bán kính không?")]
        public bool clampToEdge = true;

        [Tooltip("Tốc độ cập nhật (giây). Càng thấp radar càng mượt nhưng tốn CPU.")]
        public float updateInterval = 0.1f;

        [Tooltip("Tốc độ xoay của tia quét (độ/giây)")]
        public float sweepSpeed = -180f;

        [Tooltip("Tự động bật radar khi khởi tạo Start (thích hợp cho UI Canvas/Dashboard)")]
        public bool autoActivateOnStart = true;

        [Header("Scan Target Filters")]
        [Tooltip("Có quét item nhặt được trên bản đồ không? (Dot Vàng)")]
        public bool scanItems = true;

        [Tooltip("Có quét người chơi Infected không? (Dot Đỏ)")]
        public bool scanInfected = true;

        [Tooltip("Có quét Than/Nhiên liệu không? (Dot Xanh)")]
        public bool scanFuel = true;

        [Header("Target Items (Bộ Lọc Chỉ Định)")]
        [Tooltip("Để trống (size = 0) thì quét tất cả đồ. Thêm ID hoặc từ khóa vào danh sách để CHỈ quét những món đó")]
        public List<string> targetItemIdFilters = new List<string>();

        // Bộ nhớ đệm tĩnh lưu giữ bộ lọc qua các lần nhặt/cầm lên tay
        private static List<string> _persistedFilters = null;

        private float _radarUiRadius;
        private float _timer;
        private bool _isRadarActive = false;

        // Quản lý riêng 3 danh sách chấm tương ứng với 3 loại mục tiêu
        private readonly Dictionary<ItemPickupInteractable, GameObject> _activeItemDots = new Dictionary<ItemPickupInteractable, GameObject>();
        private readonly Dictionary<Component, GameObject> _activeInfectedDots = new Dictionary<Component, GameObject>();
        private readonly Dictionary<Component, GameObject> _activeFuelDots = new Dictionary<Component, GameObject>();

        public bool IsActive => _isRadarActive;

        // Reflection an toàn để đọc dữ liệu ItemDispenserInteractable mà TUYỆT ĐỐI KHÔNG sửa script ItemDispenserInteractable.cs
        private static readonly System.Reflection.FieldInfo DispenserItemNameField =
            typeof(ItemDispenserInteractable).GetField("itemName", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        private static readonly System.Reflection.FieldInfo DispenserItemIdField =
            typeof(ItemDispenserInteractable).GetField("itemId", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        private static readonly System.Reflection.FieldInfo DispenserMaxDispensesField =
            typeof(ItemDispenserInteractable).GetField("maxTotalDispenses", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        private void Awake()
        {
            Instance = this;

            if (targetItemIdFilters != null && targetItemIdFilters.Count > 0)
            {
                _persistedFilters = new List<string>(targetItemIdFilters);
            }
            else if (_persistedFilters != null && _persistedFilters.Count > 0)
            {
                targetItemIdFilters = new List<string>(_persistedFilters);
            }
        }

        private void OnEnable()
        {
            if (radarBackground != null)
            {
                _isRadarActive = true;
                radarBackground.gameObject.SetActive(true);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
            ClearAllDots();
        }

        private void Start()
        {
            if (radarBackground != null)
            {
                _radarUiRadius = radarBackground.rect.width > 0 ? radarBackground.rect.width / 2f : 150f;
            }

            bool isHeld = GetComponentInParent<Outbreak.Visual.PlayerHeldItemVisual>() != null
                       || GetComponentInParent<PlayerController>() != null;
            bool isDashboard = GetComponentInParent<DCADashboardController>() != null
                            || GetComponentInParent<Canvas>() != null;

            SetRadarActive(autoActivateOnStart || isHeld || isDashboard);
        }

        public void SetRadarActive(bool active)
        {
            _isRadarActive = active;
            if (radarBackground != null)
            {
                radarBackground.gameObject.SetActive(_isRadarActive);
            }
            if (!_isRadarActive)
            {
                HideAllDots();
            }
        }

        public void ToggleRadar()
        {
            SetRadarActive(!_isRadarActive);
        }

        /// <summary>
        /// Bản dành cho DCA: Cấu hình Radar quét và hiển thị đầy đủ Than và Infected.
        /// </summary>
        public void SetupForDCA(bool pingFuelOnly = false)
        {
            scanFuel = true;
            scanInfected = true;
            scanItems = !pingFuelOnly;
            SetRadarActive(true);
        }

        /// <summary>
        /// Tìm và trả về danh sách vị trí tất cả các nguồn Than (rơi ngoài sàn hoặc trong hộp cấp phát).
        /// </summary>
        public int PingFuelPositions(out List<Vector3> fuelPositions)
        {
            fuelPositions = new List<Vector3>();

            var allItems = FindObjectsByType<ItemPickupInteractable>(FindObjectsSortMode.None);
            foreach (var item in allItems)
            {
                if (item == null || !item.gameObject.activeInHierarchy) continue;
                if (IsFuelItem(item))
                {
                    fuelPositions.Add(item.transform.position);
                }
            }

            var allDispensers = FindObjectsByType<ItemDispenserInteractable>(FindObjectsSortMode.None);
            foreach (var disp in allDispensers)
            {
                if (disp == null || !disp.gameObject.activeInHierarchy) continue;
                if (IsDispenserFuel(disp))
                {
                    fuelPositions.Add(disp.transform.position);
                }
            }

            return fuelPositions.Count;
        }

        private void Update()
        {
            if (targetItemIdFilters != null && targetItemIdFilters.Count > 0)
            {
                _persistedFilters = targetItemIdFilters;
            }

            if (!_isRadarActive) return;

            // Xoay tia quét (Sweep Arm)
            if (sweepArm != null)
            {
                sweepArm.Rotate(0, 0, sweepSpeed * Time.deltaTime);
            }

            _timer += Time.deltaTime;
            if (_timer >= updateInterval)
            {
                _timer = 0f;
                UpdateRadar();
            }
        }

        private void UpdateRadar()
        {
            if (player == null)
            {
                FindLocalPlayer();
            }

            if (radarBackground == null || dotContainer == null) return;

            if (_radarUiRadius <= 0f && radarBackground != null)
            {
                _radarUiRadius = radarBackground.rect.width > 0 ? radarBackground.rect.width / 2f : 150f;
            }

            Vector3 centerPos = customCenter != null ? customCenter.position : (player != null ? player.position : Vector3.zero);
            float centerYaw = (rotateWithPlayer && player != null) ? player.eulerAngles.y : 0f;

            // 1. Quét Item thông thường (Dot Vàng)
            if (scanItems) UpdateItemDots(centerPos, centerYaw);
            else ClearDictionaryDots(_activeItemDots);

            // 2. Quét Người chơi Infected Host/Client (Dot Đỏ)
            if (scanInfected) UpdateInfectedDots(centerPos, centerYaw);
            else ClearDictionaryDots(_activeInfectedDots);

            // 3. Quét Than trong hộp & Than rơi (Dot Xanh)
            if (scanFuel) UpdateFuelDots(centerPos, centerYaw);
            else ClearDictionaryDots(_activeFuelDots);
        }

        #region Scan 1: Item Dots (Dot Vàng)

        private void UpdateItemDots(Vector3 centerPos, float centerYaw)
        {
            if (dotPrefab == null) return;

            var allItems = FindObjectsByType<ItemPickupInteractable>(FindObjectsSortMode.None);

            var keysToRemove = new List<ItemPickupInteractable>();
            foreach (var kvp in _activeItemDots)
            {
                if (kvp.Key == null || !kvp.Key.gameObject.activeInHierarchy || IsFuelItem(kvp.Key))
                {
                    if (kvp.Value != null) Destroy(kvp.Value);
                    keysToRemove.Add(kvp.Key);
                }
            }
            foreach (var k in keysToRemove) _activeItemDots.Remove(k);

            foreach (var item in allItems)
            {
                if (item == null || item.gameObject == gameObject) continue;
                if (player != null && (item.transform.IsChildOf(player) || item.transform == player)) continue;

                // Nếu là Than -> nhường cho FuelDots (Dot Xanh) xử lý
                if (IsFuelItem(item)) continue;

                // Bộ lọc chỉ định nếu có cấu hình
                if (targetItemIdFilters != null && targetItemIdFilters.Count > 0)
                {
                    bool isMatch = false;
                    foreach (var filter in targetItemIdFilters)
                    {
                        if (string.IsNullOrEmpty(filter)) continue;
                        if (MatchItemWithFilter(item, filter))
                        {
                            isMatch = true;
                            break;
                        }
                    }
                    if (!isMatch)
                    {
                        if (_activeItemDots.ContainsKey(item) && _activeItemDots[item] != null)
                            _activeItemDots[item].SetActive(false);
                        continue;
                    }
                }

                if (!TryCalculateDotPosition(item.transform.position, centerPos, centerYaw, out Vector2 finalAnchoredPos))
                {
                    if (_activeItemDots.ContainsKey(item) && _activeItemDots[item] != null)
                        _activeItemDots[item].SetActive(false);
                    continue;
                }

                if (!_activeItemDots.ContainsKey(item))
                {
                    GameObject newDot = Instantiate(dotPrefab, dotContainer);
                    _activeItemDots.Add(item, newDot);
                }

                GameObject dot = _activeItemDots[item];
                if (dot != null)
                {
                    dot.SetActive(true);
                    RectTransform dotRect = dot.GetComponent<RectTransform>();
                    if (dotRect != null) dotRect.anchoredPosition = finalAnchoredPos;
                }
            }
        }

        #endregion

        #region Scan 2: Infected Players (Dot 1 - Màu Đỏ)

        private void UpdateInfectedDots(Vector3 centerPos, float centerYaw)
        {
            GameObject prefab = dotPrefabInfected != null ? dotPrefabInfected : dotPrefab;
            if (prefab == null) return;

            var infectedTargets = new List<Component>();

            // Quét PlayerState có role Infected
            var playerStates = FindObjectsByType<PlayerState>(FindObjectsSortMode.None);
            foreach (var ps in playerStates)
            {
                if (ps == null || !ps.gameObject.activeInHierarchy) continue;
                if (ps.CurrentRole == PlayerRole.Infected || ps.IsInfected)
                {
                    infectedTargets.Add(ps);
                }
            }

            // Quét các controller Infected
            var controllers = FindObjectsByType<InfectedController>(FindObjectsSortMode.None);
            foreach (var ic in controllers)
            {
                if (ic == null || !ic.gameObject.activeInHierarchy) continue;
                if (ic.GetComponent<PlayerState>() != null) continue; // Tránh trùng nếu đã có PlayerState
                infectedTargets.Add(ic);
            }

            var keysToRemove = new List<Component>();
            foreach (var kvp in _activeInfectedDots)
            {
                if (kvp.Key == null || !kvp.Key.gameObject.activeInHierarchy || !infectedTargets.Contains(kvp.Key))
                {
                    if (kvp.Value != null) Destroy(kvp.Value);
                    keysToRemove.Add(kvp.Key);
                }
            }
            foreach (var k in keysToRemove) _activeInfectedDots.Remove(k);

            foreach (var target in infectedTargets)
            {
                if (target == null) continue;

                if (!TryCalculateDotPosition(target.transform.position, centerPos, centerYaw, out Vector2 finalAnchoredPos))
                {
                    if (_activeInfectedDots.ContainsKey(target) && _activeInfectedDots[target] != null)
                        _activeInfectedDots[target].SetActive(false);
                    continue;
                }

                if (!_activeInfectedDots.ContainsKey(target))
                {
                    GameObject newDot = Instantiate(prefab, dotContainer);
                    _activeInfectedDots.Add(target, newDot);
                }

                GameObject dot = _activeInfectedDots[target];
                if (dot != null)
                {
                    dot.SetActive(true);
                    RectTransform dotRect = dot.GetComponent<RectTransform>();
                    if (dotRect != null) dotRect.anchoredPosition = finalAnchoredPos;
                }
            }
        }

        #endregion

        #region Scan 3: Fuel / Than (Dot 2 - Màu Xanh)

        private void UpdateFuelDots(Vector3 centerPos, float centerYaw)
        {
            GameObject prefab = dotPrefabFuel != null ? dotPrefabFuel : dotPrefab;
            if (prefab == null) return;

            var fuelTargets = new List<Component>();

            // Nguồn 1: Hộp Than (ItemDispenserInteractable nếu itemName = "Than" và còn lượt lấy)
            var dispensers = FindObjectsByType<ItemDispenserInteractable>(FindObjectsSortMode.None);
            foreach (var disp in dispensers)
            {
                if (disp == null || !disp.gameObject.activeInHierarchy) continue;
                if (IsDispenserFuel(disp))
                {
                    fuelTargets.Add(disp);
                }
            }

            // Nguồn 2: Than rơi rớt dưới sàn (ItemPickupInteractable)
            var allItems = FindObjectsByType<ItemPickupInteractable>(FindObjectsSortMode.None);
            foreach (var item in allItems)
            {
                if (item == null || !item.gameObject.activeInHierarchy) continue;
                if (player != null && (item.transform.IsChildOf(player) || item.transform == player)) continue;
                if (IsFuelItem(item))
                {
                    fuelTargets.Add(item);
                }
            }

            var keysToRemove = new List<Component>();
            foreach (var kvp in _activeFuelDots)
            {
                if (kvp.Key == null || !kvp.Key.gameObject.activeInHierarchy || !fuelTargets.Contains(kvp.Key))
                {
                    if (kvp.Value != null) Destroy(kvp.Value);
                    keysToRemove.Add(kvp.Key);
                }
            }
            foreach (var k in keysToRemove) _activeFuelDots.Remove(k);

            foreach (var target in fuelTargets)
            {
                if (target == null) continue;

                if (!TryCalculateDotPosition(target.transform.position, centerPos, centerYaw, out Vector2 finalAnchoredPos))
                {
                    if (_activeFuelDots.ContainsKey(target) && _activeFuelDots[target] != null)
                        _activeFuelDots[target].SetActive(false);
                    continue;
                }

                if (!_activeFuelDots.ContainsKey(target))
                {
                    GameObject newDot = Instantiate(prefab, dotContainer);
                    _activeFuelDots.Add(target, newDot);
                }

                GameObject dot = _activeFuelDots[target];
                if (dot != null)
                {
                    dot.SetActive(true);
                    RectTransform dotRect = dot.GetComponent<RectTransform>();
                    if (dotRect != null) dotRect.anchoredPosition = finalAnchoredPos;
                }
            }
        }

        #endregion

        #region Helpers & Calculations

        private bool TryCalculateDotPosition(Vector3 worldTargetPos, Vector3 centerPos, float centerYaw, out Vector2 anchoredPos)
        {
            anchoredPos = Vector2.zero;
            Vector3 offset = worldTargetPos - centerPos;
            offset.y = 0f;

            float distance = offset.magnitude;
            if (distance > radarWorldRadius)
            {
                if (!clampToEdge) return false;
                offset = offset.normalized * radarWorldRadius;
            }

            Vector2 uiPos = new Vector2(offset.x, offset.z);

            if (rotateWithPlayer && centerYaw != 0f)
            {
                float angle = -centerYaw * Mathf.Deg2Rad;
                float s = Mathf.Sin(angle);
                float c = Mathf.Cos(angle);
                float rotX = uiPos.x * c - uiPos.y * s;
                float rotY = uiPos.x * s + uiPos.y * c;
                uiPos = new Vector2(rotX, rotY);
            }

            float scale = _radarUiRadius / radarWorldRadius;
            anchoredPos = uiPos * scale;
            return true;
        }

        public static bool IsDispenserFuel(ItemDispenserInteractable dispenser)
        {
            if (dispenser == null) return false;

            string itemName = DispenserItemNameField?.GetValue(dispenser) as string;
            string itemId = DispenserItemIdField?.GetValue(dispenser) as string;

            bool isFuel = (!string.IsNullOrEmpty(itemName) && (itemName.IndexOf("Than", System.StringComparison.OrdinalIgnoreCase) >= 0 || itemName.IndexOf("Fuel", System.StringComparison.OrdinalIgnoreCase) >= 0))
                       || (!string.IsNullOrEmpty(itemId) && (itemId.IndexOf("coal", System.StringComparison.OrdinalIgnoreCase) >= 0 || itemId.IndexOf("energy", System.StringComparison.OrdinalIgnoreCase) >= 0));

            if (!isFuel) return false;

            // Kiểm tra số lượng than còn lại trong hộp (if Item Name = "Than" và còn Than)
            if (dispenser.Object != null && dispenser.Object.IsValid)
            {
                return dispenser.NetworkRemainingDispenses > 0;
            }

            // Nếu chưa Spawned hoặc chạy offline trong Editor, an toàn dùng maxTotalDispenses qua reflection
            int maxTotal = DispenserMaxDispensesField != null ? (int)DispenserMaxDispensesField.GetValue(dispenser) : 1;
            return maxTotal > 0;
        }

        public static bool IsFuelItem(ItemPickupInteractable item)
        {
            if (item == null) return false;
            string id = item.ItemId ?? "";
            string name = item.ItemName ?? "";
            string goName = item.gameObject != null ? item.gameObject.name : "";

            return id.IndexOf("energy", System.StringComparison.OrdinalIgnoreCase) >= 0
                || id.IndexOf("coal", System.StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Than", System.StringComparison.OrdinalIgnoreCase) >= 0
                || goName.IndexOf("Than", System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool MatchItemWithFilter(ItemPickupInteractable item, string filter)
        {
            if (item == null || string.IsNullOrEmpty(filter)) return false;
            filter = filter.Trim().ToLowerInvariant();

            string id = (item.ItemId ?? "").ToLowerInvariant();
            string netId = (item.NetworkItemId.ToString() ?? "").ToLowerInvariant();
            string name = (item.ItemName ?? "").ToLowerInvariant();
            string goName = (item.gameObject != null ? item.gameObject.name : "").ToLowerInvariant();

            return id == filter || id.Contains(filter)
                || netId == filter || netId.Contains(filter)
                || name == filter || name.Contains(filter)
                || goName == filter || goName.Contains(filter);
        }

        private void HideAllDots()
        {
            HideDictionaryDots(_activeItemDots);
            HideDictionaryDots(_activeInfectedDots);
            HideDictionaryDots(_activeFuelDots);
        }

        private void ClearAllDots()
        {
            ClearDictionaryDots(_activeItemDots);
            ClearDictionaryDots(_activeInfectedDots);
            ClearDictionaryDots(_activeFuelDots);
        }

        private static void HideDictionaryDots<T>(Dictionary<T, GameObject> dict)
        {
            if (dict == null) return;
            foreach (var dot in dict.Values)
            {
                if (dot != null) dot.SetActive(false);
            }
        }

        private static void ClearDictionaryDots<T>(Dictionary<T, GameObject> dict)
        {
            if (dict == null) return;
            foreach (var dot in dict.Values)
            {
                if (dot != null) Destroy(dot);
            }
            dict.Clear();
        }

        private void FindLocalPlayer()
        {
            var parentController = GetComponentInParent<PlayerController>();
            if (parentController != null)
            {
                player = parentController.transform;
                return;
            }

            var localPlayerState = PlayerState.FindLocalPlayer();
            if (localPlayerState != null)
            {
                player = localPlayerState.transform;
                return;
            }

            var controllers = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            foreach (var pc in controllers)
            {
                if (pc.HasInputAuthority || controllers.Length == 1)
                {
                    player = pc.transform;
                    break;
                }
            }
        }

        #endregion
    }
}
