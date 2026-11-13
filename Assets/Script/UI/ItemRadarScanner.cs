using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using OUTBREAK.Game;
using Outbreak.Interaction;
using Outbreak.Interaction.Implementations;
using Outbreak.Infected;
using OUTBREAK.Core;

namespace OUTBREAK.UI
{
    /// <summary>
    /// Hệ thống Radar quét vật phẩm và sinh học (Bio-Radar) phong cách Dragon Radar.
    /// Hỗ trợ cả Radar cầm tay và Radar trên DCA Dashboard Canvas.
    /// Tính toán vị trí của mục tiêu trên World và vẽ dấu chấm tương ứng lên lưới 2D Canvas.
    /// Chỉ sử dụng duy nhất 1 dotPrefab theo quy định.
    /// </summary>
    public class ItemRadarScanner : MonoBehaviour
    {
        public static ItemRadarScanner Instance { get; private set; }

        [Header("References")]
        [Tooltip("Transform của Local Player (Để trống tự tìm)")]
        public Transform player;

        [Tooltip("Tâm quét tùy chọn (nếu để trống sẽ lấy theo player)")]
        public Transform customCenter;

        [Tooltip("UI Image của vòng tròn Radar (dùng để đo kích thước vẽ dấu chấm)")]
        public RectTransform radarBackground;

        [Tooltip("Nơi chứa các dấu chấm sinh ra (thường là con của RadarBackground)")]
        public RectTransform dotContainer;

        [Header("3 Dot Prefabs")]
        [Tooltip("Prefab của dấu chấm (Dot Prefab - Màu Vàng) chỉ item")]
        public GameObject dotPrefab;

        [Tooltip("Prefab của dấu chấm (Dot Prefab 1 - Màu Đỏ) chỉ vào người chơi Infected (Host/client)")]
        public GameObject dotPrefabInfected;

        [Tooltip("Prefab của dấu chấm (Dot Prefab 2 - Màu Xanh) chỉ vào nhiên liệu / Than (rơi dưới đất hoặc trong hộp)")]
        public GameObject dotPrefabFuel;

        [Tooltip("UI Image của tia quét (vạch sáng xoay vòng quanh Radar)")]
        public RectTransform sweepArm;

        [Header("Radar Settings")]
        [Tooltip("Bán kính quét ngoài đời thực (mét). Đồ nằm ngoài bán kính này sẽ bị loại.")]
        public float radarWorldRadius = 40f;

        [Tooltip("Bản đồ Radar có xoay theo hướng người chơi nhìn không?")]
        public bool rotateWithPlayer = false;

        [Tooltip("Có giữ dấu chấm ở rìa radar nếu vật phẩm nằm xa hơn bán kính không?")]
        public bool clampToEdge = true;

        [Tooltip("Tốc độ cập nhật (giây). Càng thấp radar càng mượt nhưng tốn CPU.")]
        public float updateInterval = 0.1f;

        [Tooltip("Tốc độ xoay của tia quét (độ/giây)")]
        public float sweepSpeed = -180f;

        [Tooltip("Tự động kích hoạt khi Start")]
        public bool autoActivateOnStart = true;

        [Header("Scan Targets")]
        [Tooltip("Có quét vật phẩm trên bản đồ không")]
        public bool scanItems = true;

        [Tooltip("Có quét Infected (Bio-Radar) không")]
        public bool scanInfected = true;

        [Tooltip("Có quét thùng than / năng lượng không")]
        public bool scanFuel = true;

        [Header("Target Items (Bộ Lọc Chỉ Định)")]
        [Tooltip("Để trống (size = 0) thì quét tất cả đồ. Thêm ID hoặc từ khóa vào danh sách để CHỈ quét những món đó (VD: item_medkit, item_flashlight, walking_stick, key...)")]
        public List<string> targetItemIdFilters = new List<string>();

        // Bộ nhớ đệm tĩnh lưu giữ bộ lọc qua các lần nhặt/cầm lên tay
        private static List<string> _persistedFilters = null;

        private float _radarUiRadius;
        private float _timer;
        private bool _isRadarActive = false;

        // 3 từ điển lưu trữ tương ứng 3 loại Dot Prefab
        private readonly Dictionary<ItemPickupInteractable, GameObject> _activeItemDots = new Dictionary<ItemPickupInteractable, GameObject>();
        private readonly Dictionary<Component, GameObject> _activeFuelDots = new Dictionary<Component, GameObject>();
        private readonly Dictionary<Component, GameObject> _activeInfectedDots = new Dictionary<Component, GameObject>();

        // Reusable collections to prevent GC Allocations in UpdateRadar
        private readonly HashSet<Component> _reusableComponentSet = new HashSet<Component>();
        private readonly List<Component> _reusableComponentList = new List<Component>();
        private readonly List<ItemPickupInteractable> _reusablePickupList = new List<ItemPickupInteractable>();

        public bool IsActive => _isRadarActive;

        private static readonly System.Reflection.FieldInfo _dispenserItemNameField =
            typeof(ItemDispenserInteractable).GetField("itemName", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        private static readonly System.Reflection.FieldInfo _dispenserItemIdField =
            typeof(ItemDispenserInteractable).GetField("itemId", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        private static readonly System.Reflection.FieldInfo _dispenserMaxTotalField =
            typeof(ItemDispenserInteractable).GetField("maxTotalDispenses", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }

            // Tự động tìm Dot Prefab nếu bị thiếu
            if (dotPrefab == null && dotPrefabFuel != null)
            {
                dotPrefab = dotPrefabFuel;
            }

            // Đồng bộ bộ lọc tĩnh và đảm bảo có item_radar nếu đang quét bộ lọc mục tiêu
            if (targetItemIdFilters != null && targetItemIdFilters.Count > 0)
            {
                if (!targetItemIdFilters.Contains("item_radar"))
                {
                    targetItemIdFilters.Add("item_radar");
                }
                _persistedFilters = new List<string>(targetItemIdFilters);
            }
            else if (_persistedFilters != null && _persistedFilters.Count > 0)
            {
                targetItemIdFilters = new List<string>(_persistedFilters);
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

        private void OnEnable()
        {
            AutoAssignReferences();
            if (radarBackground != null)
            {
                radarBackground.gameObject.SetActive(true);
            }
            _isRadarActive = true;
            UpdateRadar();
        }

        private void OnDisable()
        {
            HideAllDots();
        }

        private void Start()
        {
            AutoAssignReferences();

            if (radarBackground != null)
            {
                _radarUiRadius = radarBackground.rect.width / 2f;
                if (_radarUiRadius <= 0f) _radarUiRadius = 50f;

                bool isHeld = GetComponentInParent<Outbreak.Visual.PlayerHeldItemVisual>() != null
                           || GetComponentInParent<PlayerController>() != null;
                bool isDCA = GetComponentInParent<OUTBREAK.DCA.DCADashboardController>() != null
                          || (transform.parent != null && transform.parent.name.Contains("Radar"));

                SetRadarActive(isHeld || isDCA || autoActivateOnStart);
            }
        }

        public void AutoAssignReferences()
        {
            if (dotContainer == null)
            {
                dotContainer = GetComponent<RectTransform>();
            }

            if (radarBackground == null && transform.parent != null)
            {
                radarBackground = transform.parent.GetComponent<RectTransform>();
            }

            if (sweepArm == null && radarBackground != null)
            {
                var arm = radarBackground.Find("Sweep_Arm");
                if (arm != null)
                {
                    sweepArm = arm.GetComponent<RectTransform>();
                }
            }

            if (player == null)
            {
                FindLocalPlayer();
            }

            if (radarBackground != null && _radarUiRadius <= 0f)
            {
                _radarUiRadius = radarBackground.rect.width > 0 ? radarBackground.rect.width / 2f : 50f;
            }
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
            else
            {
                UpdateRadar();
            }
        }

        public void ToggleRadar()
        {
            SetRadarActive(!_isRadarActive);
        }

        /// <summary>
        /// Bản dành cho DCA: Cấu hình Radar quét và ping vị trí Nhiên Liệu (Than).
        /// </summary>
        public void SetupForDCA(bool pingFuelOnly = true)
        {
            if (pingFuelOnly)
            {
                targetItemIdFilters = new List<string> { "item_energy", "than" };
            }
            SetRadarActive(true);
        }

        /// <summary>
        /// Tìm và trả về danh sách vị trí tất cả các thùng Than/Nhiên liệu (item_energy) và hộp cấp phát Than trên toàn bản đồ.
        /// </summary>
        public int PingFuelPositions(out List<Vector3> fuelPositions)
        {
            fuelPositions = new List<Vector3>();

            var allItems = ItemPickupInteractable.AllPickups;
            for (int i = 0; i < allItems.Count; i++)
            {
                var item = allItems[i];
                if (item == null || !item.gameObject.activeInHierarchy) continue;
                if (IsFuelItem(item))
                {
                    fuelPositions.Add(item.transform.position);
                }
            }

            var allDispensers = ItemDispenserInteractable.AllDispensers;
            for (int i = 0; i < allDispensers.Count; i++)
            {
                var dispenser = allDispensers[i];
                if (dispenser == null || !dispenser.gameObject.activeInHierarchy) continue;
                if (IsFuelDispenser(dispenser))
                {
                    fuelPositions.Add(dispenser.transform.position);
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
                _radarUiRadius = radarBackground.rect.width > 0 ? radarBackground.rect.width / 2f : 50f;
            }

            Vector3 centerPos = customCenter != null ? customCenter.position : (player != null ? player.position : Vector3.zero);

            // 1. Quét Nhiên liệu / Than (Dot Prefab 2 - Màu Xanh)
            if (scanFuel)
            {
                UpdateFuelDots(centerPos);
            }
            else
            {
                ClearDotsDictionary(_activeFuelDots);
            }

            // 2. Quét Vật phẩm thường (Dot Prefab - Màu Vàng)
            if (scanItems)
            {
                UpdateItemDots(centerPos);
            }
            else
            {
                ClearDotsDictionary(_activeItemDots);
            }

            // 3. Quét Người chơi Infected (Dot Prefab 1 - Màu Đỏ)
            if (scanInfected)
            {
                UpdateInfectedDots(centerPos);
            }
            else
            {
                ClearDotsDictionary(_activeInfectedDots);
            }
        }

        /// <summary>
        /// Dot Prefab 2 (Màu Xanh): Chỉ vào nhiên liệu Than (nằm ngoài sàn hoặc trong hộp cấp phát).
        /// </summary>
        private void UpdateFuelDots(Vector3 centerPos)
        {
            GameObject prefabToUse = dotPrefabFuel != null ? dotPrefabFuel : dotPrefab;
            if (prefabToUse == null) return;

            _reusableComponentSet.Clear();

            // Quét Than rớt dưới đất (ItemPickupInteractable)
            var allItems = ItemPickupInteractable.AllPickups;
            for (int i = 0; i < allItems.Count; i++)
            {
                var item = allItems[i];
                if (item == null || !item.gameObject.activeInHierarchy || item.gameObject == gameObject) continue;
                if (player != null && (item.transform.IsChildOf(player) || item.transform == player)) continue;

                if (!IsFuelItem(item)) continue;

                _reusableComponentSet.Add(item);
                UpdateSingleDot(_activeFuelDots, item, item.transform.position, centerPos, prefabToUse);
            }

            // Quét Than trong hộp cấp phát (ItemDispenserInteractable)
            var allDispensers = ItemDispenserInteractable.AllDispensers;
            for (int i = 0; i < allDispensers.Count; i++)
            {
                var dispenser = allDispensers[i];
                if (dispenser == null || !dispenser.gameObject.activeInHierarchy) continue;

                if (!IsFuelDispenser(dispenser)) continue;

                _reusableComponentSet.Add(dispenser);
                UpdateSingleDot(_activeFuelDots, dispenser, dispenser.transform.position, centerPos, prefabToUse);
            }

            // Xóa các dot nhiên liệu không còn tồn tại
            _reusableComponentList.Clear();
            foreach (var kvp in _activeFuelDots)
            {
                if (kvp.Key == null || !kvp.Key.gameObject.activeInHierarchy || !_reusableComponentSet.Contains(kvp.Key))
                {
                    if (kvp.Value != null) Destroy(kvp.Value);
                    _reusableComponentList.Add(kvp.Key);
                }
            }
            for (int i = 0; i < _reusableComponentList.Count; i++)
            {
                _activeFuelDots.Remove(_reusableComponentList[i]);
            }
        }

        /// <summary>
        /// Dot Prefab (Màu Vàng): Chỉ vào Item thông thường.
        /// </summary>
        private void UpdateItemDots(Vector3 centerPos)
        {
            GameObject prefabToUse = dotPrefab;
            if (prefabToUse == null) return;

            var allItems = ItemPickupInteractable.AllPickups;
            _reusablePickupList.Clear();

            foreach (var kvp in _activeItemDots)
            {
                if (kvp.Key == null || !kvp.Key.gameObject.activeInHierarchy)
                {
                    if (kvp.Value != null) Destroy(kvp.Value);
                    _reusablePickupList.Add(kvp.Key);
                }
            }
            for (int i = 0; i < _reusablePickupList.Count; i++)
            {
                _activeItemDots.Remove(_reusablePickupList[i]);
            }

            for (int i = 0; i < allItems.Count; i++)
            {
                var item = allItems[i];
                if (item == null || !item.gameObject.activeInHierarchy || item.gameObject == gameObject) continue;
                if (player != null && (item.transform.IsChildOf(player) || item.transform == player)) continue;

                // Than đã được hiển thị bằng Dot Prefab 2 màu xanh -> bỏ qua ở đây
                if (IsFuelItem(item)) continue;

                if (targetItemIdFilters != null && targetItemIdFilters.Count > 0)
                {
                    bool isMatch = false;
                    for (int f = 0; f < targetItemIdFilters.Count; f++)
                    {
                        var filter = targetItemIdFilters[f];
                        if (string.IsNullOrEmpty(filter)) continue;
                        if (MatchItemWithFilter(item, filter))
                        {
                            isMatch = true;
                            break;
                        }
                    }
                    if (!isMatch)
                    {
                        if (_activeItemDots.TryGetValue(item, out var dotObj) && dotObj != null)
                        {
                            dotObj.SetActive(false);
                        }
                        continue;
                    }
                }

                Vector3 offset = item.transform.position - centerPos;
                offset.y = 0;
                float distance = offset.magnitude;

                if (distance > radarWorldRadius)
                {
                    if (!clampToEdge)
                    {
                        if (_activeItemDots.TryGetValue(item, out var dotObj) && dotObj != null)
                        {
                            dotObj.SetActive(false);
                        }
                        continue;
                    }
                    offset = offset.normalized * radarWorldRadius;
                }

                Vector2 uiPos = CalculateUiPosition(offset);

                if (!_activeItemDots.TryGetValue(item, out GameObject dot))
                {
                    dot = Instantiate(prefabToUse, dotContainer);
                    _activeItemDots.Add(item, dot);
                }

                if (dot != null)
                {
                    dot.SetActive(true);
                    RectTransform dotRect = dot.GetComponent<RectTransform>();
                    if (dotRect != null)
                    {
                        dotRect.anchoredPosition = uiPos;
                    }
                }
            }
        }

        /// <summary>
        /// Dot Prefab 1 (Màu Đỏ): Chỉ vào người chơi có Role Infected (Host và Client).
        /// </summary>
        private void UpdateInfectedDots(Vector3 centerPos)
        {
            GameObject prefabToUse = dotPrefabInfected != null ? dotPrefabInfected : dotPrefab;
            if (prefabToUse == null) return;

            _reusableComponentSet.Clear();

            // Quét Infected qua InfectedController (Cả Host lẫn Client)
            var infectedList = InfectedController.AllInfected;
            for (int i = 0; i < infectedList.Count; i++)
            {
                var inf = infectedList[i];
                if (inf == null || !inf.gameObject.activeInHierarchy) continue;

                // Phản đòn: Đi chậm (slow walk) thì không bị phát hiện
                bool isSlowWalking = inf.IsSlowWalking;
                if (!isSlowWalking)
                {
                    var stamina = inf.GetComponent<PlayerStamina>();
                    if (stamina != null && stamina.State == MovementState.SlowWalking)
                        isSlowWalking = true;
                }
                if (isSlowWalking) continue;

                _reusableComponentSet.Add(inf);
            }

            // Quét Infected qua PlayerState Role == Infected (dành cho client / puppet)
            var playerStates = PlayerState.AllPlayers;
            for (int i = 0; i < playerStates.Count; i++)
            {
                var ps = playerStates[i];
                if (ps == null || !ps.gameObject.activeInHierarchy) continue;
                if (ps.CurrentRole != PlayerRole.Infected) continue;
                if (ps.GetComponent<InfectedController>() != null) continue;

                if (ps.IsSlowWalking) continue;

                _reusableComponentSet.Add(ps);
            }

            // Xóa dot không còn tồn tại
            _reusableComponentList.Clear();
            foreach (var kvp in _activeInfectedDots)
            {
                if (kvp.Key == null || !kvp.Key.gameObject.activeInHierarchy || !_reusableComponentSet.Contains(kvp.Key))
                {
                    if (kvp.Value != null) Destroy(kvp.Value);
                    _reusableComponentList.Add(kvp.Key);
                }
            }
            for (int i = 0; i < _reusableComponentList.Count; i++)
            {
                _activeInfectedDots.Remove(_reusableComponentList[i]);
            }

            // Cập nhật vị trí dot đỏ
            foreach (var infComp in _reusableComponentSet)
            {
                UpdateSingleDot(_activeInfectedDots, infComp, infComp.transform.position, centerPos, prefabToUse);
            }
        }

        private void UpdateSingleDot<T>(Dictionary<T, GameObject> dict, T target, Vector3 targetWorldPos, Vector3 centerPos, GameObject prefabToUse) where T : Component
        {
            Vector3 offset = targetWorldPos - centerPos;
            offset.y = 0;
            float distance = offset.magnitude;

            if (distance > radarWorldRadius)
            {
                if (!clampToEdge)
                {
                    if (dict.ContainsKey(target) && dict[target] != null)
                    {
                        dict[target].SetActive(false);
                    }
                    return;
                }
                offset = offset.normalized * radarWorldRadius;
            }

            Vector2 uiPos = CalculateUiPosition(offset);

            if (!dict.ContainsKey(target))
            {
                GameObject newDot = Instantiate(prefabToUse, dotContainer);
                dict.Add(target, newDot);
            }

            GameObject dot = dict[target];
            if (dot != null)
            {
                dot.SetActive(true);
                RectTransform dotRect = dot.GetComponent<RectTransform>();
                if (dotRect != null)
                {
                    dotRect.anchoredPosition = uiPos;
                }
            }
        }

        private Vector2 CalculateUiPosition(Vector3 offset)
        {
            Vector2 uiPos = new Vector2(offset.x, offset.z);

            if (rotateWithPlayer && player != null)
            {
                float angle = -player.eulerAngles.y * Mathf.Deg2Rad;
                float s = Mathf.Sin(angle);
                float c = Mathf.Cos(angle);

                float rotX = uiPos.x * c - uiPos.y * s;
                float rotY = uiPos.x * s + uiPos.y * c;
                uiPos = new Vector2(rotX, rotY);
            }

            float scale = _radarUiRadius / radarWorldRadius;
            return uiPos * scale;
        }

        private static bool IsFuelItem(ItemPickupInteractable item)
        {
            if (item == null || !item.gameObject.activeInHierarchy) return false;
            string id = (item.ItemId ?? "").Trim().ToLowerInvariant();
            string name = (item.ItemName ?? "").Trim().ToLowerInvariant();
            string goName = (item.gameObject.name ?? "").ToLowerInvariant();

            return name == "than" || name.Contains("than")
                || id == "than" || id == "item_energy" || id == "item_coal"
                || goName.Contains("than") || goName.Contains("item_energy");
        }

        private static bool IsFuelDispenser(ItemDispenserInteractable dispenser)
        {
            if (dispenser == null || !dispenser.gameObject.activeInHierarchy) return false;

            string dItemName = _dispenserItemNameField?.GetValue(dispenser) as string ?? "";
            string dItemId = _dispenserItemIdField?.GetValue(dispenser) as string ?? "";
            string goName = dispenser.gameObject.name;

            bool isFuel = dItemName.Equals("Than", System.StringComparison.OrdinalIgnoreCase)
                       || dItemId.Equals("item_energy", System.StringComparison.OrdinalIgnoreCase)
                       || dItemId.Equals("than", System.StringComparison.OrdinalIgnoreCase)
                       || dItemId.Equals("item_coal", System.StringComparison.OrdinalIgnoreCase)
                       || goName.IndexOf("than", System.StringComparison.OrdinalIgnoreCase) >= 0;

            if (!isFuel) return false;

            // Kiểm tra xem hộp còn Than không
            int remaining = 1;
            if (dispenser.Object != null && dispenser.Object.IsValid)
            {
                try { remaining = dispenser.NetworkRemainingDispenses; } catch { remaining = 1; }
            }
            else if (_dispenserMaxTotalField != null)
            {
                object val = _dispenserMaxTotalField.GetValue(dispenser);
                if (val is int m) remaining = m;
            }

            return remaining > 0;
        }

        private static bool MatchItemWithFilter(ItemPickupInteractable item, string filter)
        {
            if (item == null || string.IsNullOrEmpty(filter)) return false;
            filter = filter.Trim().ToLowerInvariant();

            string id = (item.ItemId ?? "").ToLowerInvariant();
            string name = (item.ItemName ?? "").ToLowerInvariant();
            string goName = (item.gameObject != null ? item.gameObject.name : "").ToLowerInvariant();

            string netId = "";
            if (item.Object != null && item.Object.IsValid)
            {
                try
                {
                    netId = item.NetworkItemId.ToString().ToLowerInvariant();
                }
                catch
                {
                    // Network property not ready yet
                }
            }

            return id == filter || id.Contains(filter)
                || (!string.IsNullOrEmpty(netId) && (netId == filter || netId.Contains(filter)))
                || name == filter || name.Contains(filter)
                || goName == filter || goName.Contains(filter);
        }

        private void ClearDotsDictionary<T>(Dictionary<T, GameObject> dict)
        {
            if (dict == null) return;
            foreach (var dot in dict.Values)
            {
                if (dot != null) Destroy(dot);
            }
            dict.Clear();
        }

        private void HideDotsInDict<T>(Dictionary<T, GameObject> dict)
        {
            if (dict == null) return;
            foreach (var dot in dict.Values)
            {
                if (dot != null) dot.SetActive(false);
            }
        }

        private void HideAllDots()
        {
            HideDotsInDict(_activeItemDots);
            HideDotsInDict(_activeFuelDots);
            HideDotsInDict(_activeInfectedDots);
        }

        private void ClearAllDots()
        {
            ClearDotsDictionary(_activeItemDots);
            ClearDotsDictionary(_activeFuelDots);
            ClearDotsDictionary(_activeInfectedDots);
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
    }
}
