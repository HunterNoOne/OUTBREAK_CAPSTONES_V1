using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using Outbreak.Game;

namespace Outbreak.Minimap
{
    /// <summary>
    /// Điều khiển toàn bộ hệ thống Minimap kiểu Among Us (hiển thị theo phòng).
    /// - Mở/Đóng bằng phím M và nút UI góc trên bên phải.
    /// - Quản lý sự kiện bước vào / rời phòng từ các RoomZone.
    /// - Kích hoạt icon tĩnh tại vị trí phòng tương ứng.
    /// - Tự động phát hiện vị trí phòng của người chơi ngay khi mở bản đồ.
    /// - Tự động kết nối TaskManager để hiển thị dấu chấm than vàng (!) theo phòng nhiệm vụ.
    /// </summary>
    [DisallowMultipleComponent]
    public class MinimapController : MonoBehaviour
    {
        public static MinimapController Instance { get; private set; }

        [Header("Giao Diện Bản Đồ")]
        [Tooltip("Root Panel chứa toàn bộ UI Bản đồ (nền mờ + sơ đồ + các slot)")]
        [SerializeField] private GameObject mapRootPanel;

        [Tooltip("CanvasGroup của MapRootPanel để tạo hiệu ứng Fade mượt mà")]
        [SerializeField] private CanvasGroup mapCanvasGroup;

        [Tooltip("Nút bấm mở/đóng bản đồ ở góc trên bên phải")]
        [SerializeField] private Button toggleMapButton;

        [Tooltip("Chữ trên nút mở/đóng map")]
        [SerializeField] private TMPro.TextMeshProUGUI toggleButtonLabel;

        [Header("Danh Sách Slot Phòng Trên Bản Đồ")]
        [Tooltip("Danh sách 17 slot phòng trên UI map")]
        [SerializeField] private List<MinimapRoomSlot> roomSlots = new List<MinimapRoomSlot>();

        [Header("Cài Đặt Hành Vi")]
        [Tooltip("Nếu bật: Khi người chơi ở hành lang sẽ giữ icon ở phòng gần nhất vừa rời. Nếu tắt (mặc định): ở hành lang sẽ ẩn hết icon.")]
        [SerializeField] private bool keepLastRoomInCorridor = false;

        [Tooltip("Thời gian hiệu ứng fade khi mở/đóng bản đồ (giây)")]
        [SerializeField, Range(0f, 0.5f)] private float mapFadeDuration = 0.15f;

        [Header("Phím Tắt")]
        [Tooltip("Phím tắt bàn phím để mở/đóng bản đồ (mặc định: M)")]
        [SerializeField] private KeyCode toggleKey = KeyCode.M;

        [Header("Màu Sắc Icon Người Chơi")]
        [Tooltip("Tự động đổi màu icon theo vai trò (DCA: Cyan, Survivor: Xanh lá, Infected: Đỏ)")]
        [SerializeField] private bool tintByPlayerRole = true;

        [Tooltip("Màu icon mặc định nếu không phân theo vai trò")]
        [SerializeField] private Color defaultPlayerColor = new Color(0.15f, 0.9f, 1f, 1f);

        [Header("Tích Hợp Nhiệm Vụ (TaskManager)")]
        [Tooltip("Tự động theo dõi TaskManager để hiển thị dấu chấm than vàng (!) tại phòng có nhiệm vụ")]
        [SerializeField] private bool autoTrackTasks = true;

        [Tooltip("Hiển thị dấu chấm than nhiệm vụ cho cả Infected hay chỉ Survivor/DCA")]
        [SerializeField] private bool showTasksForInfected = false;

        // Trạng thái runtime
        private readonly HashSet<RoomZone> _activeRooms = new HashSet<RoomZone>();
        private readonly List<RoomZone> _allRoomZones = new List<RoomZone>();
        private readonly Dictionary<string, MinimapRoomSlot> _slotLookup = new Dictionary<string, MinimapRoomSlot>();
        private readonly Dictionary<string, HashSet<GameTaskObject>> _roomActiveTasks = new Dictionary<string, HashSet<GameTaskObject>>();
        private readonly Dictionary<string, HashSet<MinimapTaskMarker>> _roomTaskMarkers = new Dictionary<string, HashSet<MinimapTaskMarker>>();
        private RoomZone _lastActiveRoom;
        private bool _isMapOpen = false;
        private Coroutine _toggleFadeCoroutine;
        private Coroutine _taskManagerBindCoroutine;
        private TaskManager _taskManager;
        private Transform _cachedPlayerTransform;
        private Camera _cachedMainCamera;
        private float _roomScanTimer = 0f;
        private static readonly WaitForSeconds Wait03Seconds = new WaitForSeconds(0.3f);

        public bool IsMapOpen => _isMapOpen;
        public bool KeepLastRoomInCorridor { get => keepLastRoomInCorridor; set => keepLastRoomInCorridor = value; }

        public static System.Action<bool> OnMapToggleStateChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (toggleKey == KeyCode.Tab)
            {
                toggleKey = KeyCode.M;
            }

            BuildSlotLookup();
        }

        private void Start()
        {
            if (toggleMapButton != null)
            {
                toggleMapButton.onClick.RemoveListener(ToggleMap);
                toggleMapButton.onClick.AddListener(ToggleMap);
            }

            // Quét tìm tất cả RoomZone trong scene hiện tại
            var existingZones = FindObjectsByType<RoomZone>(FindObjectsSortMode.None);
            foreach (var z in existingZones)
            {
                RegisterRoomZone(z);
            }

            // Tự động khởi tạo vùng phòng dự phòng runtime nếu scene chưa được bake
            if (_allRoomZones.Count == 0)
            {
                EnsureRuntimeRoomZones();
            }

            // Tự động kết nối TaskManager
            if (autoTrackTasks)
            {
                _taskManagerBindCoroutine = StartCoroutine(BindTaskManagerEventsRoutine());
            }

            // Khởi tạo trạng thái ban đầu: Map ẩn
            TaskPinService.Instance.OnPinnedTaskChanged += HandlePinnedTaskChanged;
            SetMapOpen(false, instant: true);
            CheckCurrentPlayerRoomImmediate();
            RefreshAllSlotsVisual();
            RefreshPinnedSlotVisuals();
        }

        /// <summary>
        /// Khởi tạo các vùng phòng RoomZone ngay tại runtime nếu scene chưa kịp bake sẵn GameObject --- [MINIMAP ROOM ZONES] ---.
        /// Đảm bảo hệ thống hoạt động 100% trong mọi tình huống (kể cả vừa vào Play Mode).
        /// </summary>
        public void EnsureRuntimeRoomZones()
        {
            GameObject root = GameObject.Find("--- [MINIMAP ROOM ZONES] ---");
            if (root == null)
            {
                root = new GameObject("--- [MINIMAP ROOM ZONES] ---");
                root.transform.position = Vector3.zero;
                root.transform.rotation = Quaternion.identity;
                root.transform.localScale = Vector3.one;
            }

            foreach (var slot in roomSlots)
            {
                if (slot == null || string.IsNullOrEmpty(slot.RoomId)) continue;

                string objName = "LAB3_Room_" + slot.RoomId + ".001";
                GameObject roomObj = GameObject.Find(objName);
                if (roomObj == null) continue;

                string zoneName = "Zone_" + slot.RoomId;
                Transform existingZone = root.transform.Find(zoneName);
                GameObject zoneObj = existingZone != null ? existingZone.gameObject : new GameObject(zoneName);
                zoneObj.transform.SetParent(root.transform, false);
                zoneObj.transform.position = roomObj.transform.position;
                zoneObj.transform.rotation = Quaternion.identity;
                zoneObj.transform.localScale = Vector3.one;

                BoxCollider box = zoneObj.GetComponent<BoxCollider>();
                if (box == null) box = zoneObj.AddComponent<BoxCollider>();
                box.isTrigger = true;
                Vector3 size = GetDefaultRoomTriggerSize(slot.RoomId);
                box.size = size;
                box.center = new Vector3(0f, size.y * 0.5f - 1f, 0f);

                RoomZone rz = zoneObj.GetComponent<RoomZone>();
                if (rz == null) rz = zoneObj.AddComponent<RoomZone>();
                rz.Configure(slot.RoomId, slot.RoomName, slot);

                RegisterRoomZone(rz);
            }
        }

        private static Vector3 GetDefaultRoomTriggerSize(string roomId)
        {
            switch (roomId)
            {
                case "HUB": return new Vector3(26f, 12f, 22f);
                case "POI_BETA": return new Vector3(18f, 12f, 18f);
                case "MAIN_RESEARCH": return new Vector3(26f, 12f, 20f);
                case "EQUIPMENT": return new Vector3(18f, 12f, 14f);
                default: return new Vector3(20f, 12f, 16f);
            }
        }

        private void OnDestroy()
        {
            TaskPinService.Instance.OnPinnedTaskChanged -= HandlePinnedTaskChanged;
            UnbindTaskManagerEvents();

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            // Kiểm tra phím M (hỗ trợ cả New Input System và Legacy Input)
            if (IsMapToggleKeyPressed())
            {
                if (!IsTextInputFocused())
                {
                    ToggleMap();
                }
            }

            // Quét định kỳ nhẹ nhàng mỗi 0.4s để nhận diện phòng (kể cả khi spawn hoặc đi qua mép)
            _roomScanTimer -= Time.deltaTime;
            if (_roomScanTimer <= 0f)
            {
                _roomScanTimer = 0.4f;
                CheckCurrentPlayerRoomImmediate();
            }
        }

        private bool IsMapToggleKeyPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.mKey.wasPressedThisFrame)
            {
                return true;
            }
#endif
            try
            {
                if (Input.GetKeyDown(toggleKey))
                {
                    return true;
                }
            }
            catch
            {
                // Bỏ qua nếu Legacy Input bị vô hiệu hóa bởi package mới
            }

            return false;
        }

        private static bool IsTextInputFocused()
        {
            if (UnityEngine.EventSystems.EventSystem.current == null) return false;
            var sel = UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject;
            if (sel == null) return false;
            return sel.GetComponent<InputField>() != null || sel.GetComponent<TMPro.TMP_InputField>() != null;
        }

        private void BuildSlotLookup()
        {
            _slotLookup.Clear();
            foreach (var slot in roomSlots)
            {
                if (slot != null && !string.IsNullOrEmpty(slot.RoomId))
                {
                    _slotLookup[slot.RoomId] = slot;
                }
            }
        }

        public void RegisterRoomZone(RoomZone zone)
        {
            if (zone == null || _allRoomZones.Contains(zone)) return;
            _allRoomZones.Add(zone);
        }

        public void UnregisterRoomZone(RoomZone zone)
        {
            if (zone == null) return;
            _allRoomZones.Remove(zone);
            _activeRooms.Remove(zone);
        }

        // ══════════════════════════════════════════════════════════════════
        // SỰ KIỆN ENTER / EXIT PHÒNG (GỌI TỪ ROOMZONE)
        // ══════════════════════════════════════════════════════════════════

        public void OnPlayerEnteredRoom(RoomZone zone)
        {
            if (zone == null) return;

            _activeRooms.Add(zone);
            _lastActiveRoom = zone;

            UpdateRoomMarkers();
        }

        public void OnPlayerExitedRoom(RoomZone zone)
        {
            if (zone == null) return;

            _activeRooms.Remove(zone);

            UpdateRoomMarkers();
        }

        /// <summary>
        /// Quét tọa độ người chơi ngay lập tức so với tất cả RoomZone trong scene.
        /// Đảm bảo dù người chơi spawn đứng im trong phòng thì khi mở bản đồ vẫn hiển thị chính xác 100%.
        /// </summary>
        public void CheckCurrentPlayerRoomImmediate()
        {
            if (_allRoomZones.Count == 0)
            {
                EnsureRuntimeRoomZones();
            }

            Transform playerTr = GetLocalPlayerTransform();
            if (playerTr == null) return;

            Vector3 checkPos = playerTr.position;

            RoomZone foundZone = null;
            foreach (var zone in _allRoomZones)
            {
                if (zone != null && zone.ContainsPoint(checkPos))
                {
                    foundZone = zone;
                    break;
                }
            }

            if (foundZone != null)
            {
                if (!_activeRooms.Contains(foundZone) || _activeRooms.Count > 1)
                {
                    _activeRooms.Clear();
                    _activeRooms.Add(foundZone);
                    _lastActiveRoom = foundZone;
                    UpdateRoomMarkers();
                }
            }
            else
            {
                // Người chơi đang ở hành lang
                if (!keepLastRoomInCorridor && _activeRooms.Count > 0)
                {
                    _activeRooms.Clear();
                    UpdateRoomMarkers();
                }
            }
        }

        private Transform GetLocalPlayerTransform()
        {
            if (_cachedPlayerTransform != null && _cachedPlayerTransform.gameObject.activeInHierarchy)
            {
                return _cachedPlayerTransform;
            }
            _cachedPlayerTransform = null;

            // 1. Tìm PlayerController có Input Authority
            var controllers = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            foreach (var pc in controllers)
            {
                if (pc != null)
                {
                    if (pc.Object != null && pc.Object.IsValid)
                    {
                        if (pc.HasInputAuthority)
                        {
                            _cachedPlayerTransform = pc.transform;
                            return _cachedPlayerTransform;
                        }
                    }
                    else
                    {
                        _cachedPlayerTransform = pc.transform;
                        return _cachedPlayerTransform;
                    }
                }
            }

            // 2. Tìm InfectedController
            var infected = FindObjectsByType<Outbreak.Infected.InfectedController>(FindObjectsSortMode.None);
            foreach (var ic in infected)
            {
                if (ic != null && ic.Object != null && ic.Object.IsValid && ic.HasInputAuthority)
                {
                    _cachedPlayerTransform = ic.transform;
                    return _cachedPlayerTransform;
                }
            }

            // 3. Tìm theo Tag Player
            var playerTagObj = GameObject.FindWithTag("Player");
            if (playerTagObj != null)
            {
                _cachedPlayerTransform = playerTagObj.transform;
                return _cachedPlayerTransform;
            }

            // 4. Fallback theo Camera chính nếu ở góc nhìn thứ nhất
            Camera mainCam = _cachedMainCamera != null && _cachedMainCamera.isActiveAndEnabled
                ? _cachedMainCamera
                : (_cachedMainCamera = Camera.main);
            if (mainCam != null)
            {
                return mainCam.transform;
            }

            return null;
        }

        /// <summary>
        /// Cập nhật hiển thị icon trên các Slot dựa vào danh sách phòng đang chứa người chơi.
        /// </summary>
        private void UpdateRoomMarkers()
        {
            Color markerColor = GetCurrentPlayerColor();

            MinimapRoomSlot activeSlot = null;

            if (_activeRooms.Count > 0)
            {
                foreach (var r in _activeRooms)
                {
                    if (r != null)
                    {
                        activeSlot = GetSlot(r.RoomId);
                        if (activeSlot != null) break;
                    }
                }
            }
            else if (keepLastRoomInCorridor && _lastActiveRoom != null)
            {
                activeSlot = GetSlot(_lastActiveRoom.RoomId);
            }

            foreach (var slot in roomSlots)
            {
                if (slot == null) continue;
                bool isThisSlotActive = (slot == activeSlot);
                slot.SetPlayerPresent(isThisSlotActive, markerColor);
            }
        }

        private void RefreshAllSlotsVisual()
        {
            BuildSlotLookup();
            UpdateRoomMarkers();
        }

        public MinimapRoomSlot GetSlot(string roomId)
        {
            if (string.IsNullOrEmpty(roomId)) return null;
            if (_slotLookup.TryGetValue(roomId, out var slot))
            {
                return slot;
            }
            return null;
        }

        // ══════════════════════════════════════════════════════════════════
        // NHIỆM VỤ (TASK INDICATOR & TASKMANAGER INTEGRATION)
        // ══════════════════════════════════════════════════════════════════

        private System.Collections.IEnumerator BindTaskManagerEventsRoutine()
        {
            while (TaskManager.Instance == null)
            {
                yield return Wait03Seconds;
            }

            _taskManager = TaskManager.Instance;
            _taskManager.OnLocalTasksChanged += HandleTasksActivated;
            _taskManager.OnLocalTaskCompleted += HandleLocalTaskCompleted;
            _taskManager.OnLocalTaskReopened += HandleLocalTaskReopened;
            _taskManager.OnTasksActivated += HandleTasksActivated;
            _taskManager.OnTaskCompleted += HandleTaskCompleted;
            _taskManager.OnTaskReopened += HandleTaskReopened;
            _taskManager.OnActChanged += HandleActChanged;

            if (_taskManager.ActiveTasks != null && _taskManager.ActiveTasks.Count > 0)
            {
                HandleTasksActivated(_taskManager.ActiveTasks);
            }

            _taskManagerBindCoroutine = null;
        }

        private void UnbindTaskManagerEvents()
        {
            if (_taskManagerBindCoroutine != null)
            {
                StopCoroutine(_taskManagerBindCoroutine);
                _taskManagerBindCoroutine = null;
            }

            if (_taskManager != null)
            {
                _taskManager.OnLocalTasksChanged -= HandleTasksActivated;
                _taskManager.OnLocalTaskCompleted -= HandleLocalTaskCompleted;
                _taskManager.OnLocalTaskReopened -= HandleLocalTaskReopened;
                _taskManager.OnTasksActivated -= HandleTasksActivated;
                _taskManager.OnTaskCompleted -= HandleTaskCompleted;
                _taskManager.OnTaskReopened -= HandleTaskReopened;
                _taskManager.OnActChanged -= HandleActChanged;
                _taskManager = null;
            }
        }

        private void HandleTasksActivated(List<GameTaskObject> activeTasks)
        {
            _roomActiveTasks.Clear();

            if (activeTasks != null)
            {
                foreach (var task in activeTasks)
                {
                    if (task == null || task.IsCompleted) continue;

                    string roomId = ResolveRoomIdForTask(task);
                    if (!string.IsNullOrEmpty(roomId))
                    {
                        var slot = GetSlot(roomId);
                        if (slot == null)
                        {
                            Debug.LogWarning($"<color=#FF9900>[Minimap] CẢNH BÁO: Task '{task.displayName}' (ID: {task.TaskIdInt}) được gán phòng '{roomId}', nhưng không tìm thấy Slot phòng này trên Minimap UI!</color>");
                        }

                        if (!_roomActiveTasks.TryGetValue(roomId, out var set))
                        {
                            set = new HashSet<GameTaskObject>();
                            _roomActiveTasks[roomId] = set;
                        }
                        set.Add(task);
                    }
                    else
                    {
                        Debug.LogWarning($"<color=#FF5555>[Minimap] CẢNH BÁO: Không thể nhận diện RoomId cho Task '{task.displayName}' (GameObject: {task.gameObject.name})!</color>");
                    }
                }
            }

            RefreshTaskMarkersVisual();
            TaskPinService.Instance.RefreshPinStatus();
        }

        private void HandleLocalTaskCompleted(GameTaskObject task, string roomId)
        {
            if (string.IsNullOrEmpty(roomId) && task != null)
            {
                roomId = ResolveRoomIdForTask(task);
            }

            if (!string.IsNullOrEmpty(roomId))
            {
                int remaining = 0;
                if (_roomActiveTasks.TryGetValue(roomId, out var set))
                {
                    if (task != null) set.Remove(task);
                    remaining = set.Count;
                }

                var slot = GetSlot(roomId);
                if (slot != null)
                {
                    int totalCount = GetRoomActiveTaskCount(roomId);
                    slot.SetTaskActive(totalCount > 0 && ShouldShowTasksForCurrentRole(), totalCount);
                }
                TaskPinService.Instance.RefreshPinStatus();
            }
            else
            {
                HandleTaskCompleted(task);
            }
        }

        private void HandleLocalTaskReopened(GameTaskObject task, string roomId)
        {
            if (string.IsNullOrEmpty(roomId) && task != null)
            {
                roomId = ResolveRoomIdForTask(task);
            }

            if (!string.IsNullOrEmpty(roomId))
            {
                if (!_roomActiveTasks.TryGetValue(roomId, out var set))
                {
                    set = new HashSet<GameTaskObject>();
                    _roomActiveTasks[roomId] = set;
                }
                if (task != null) set.Add(task);

                int count = set.Count;
                var slot = GetSlot(roomId);
                if (slot != null)
                {
                    slot.SetTaskActive(ShouldShowTasksForCurrentRole(), count);
                }
            }
        }

        private void HandleTaskCompleted(GameTaskObject task)
        {
            if (task == null) return;

            string foundRoomId = null;
            int remainingCount = 0;
            foreach (var kvp in _roomActiveTasks)
            {
                if (kvp.Value.Remove(task))
                {
                    foundRoomId = kvp.Key;
                    remainingCount = kvp.Value.Count;
                    break;
                }
            }

            if (foundRoomId == null)
            {
                foundRoomId = ResolveRoomIdForTask(task);
                if (foundRoomId != null && _roomActiveTasks.TryGetValue(foundRoomId, out var set))
                {
                    set.Remove(task);
                    remainingCount = set.Count;
                }
            }

            if (foundRoomId != null)
            {
                var slot = GetSlot(foundRoomId);
                if (slot != null)
                {
                    int totalCount = GetRoomActiveTaskCount(foundRoomId);
                    slot.SetTaskActive(totalCount > 0 && ShouldShowTasksForCurrentRole(), totalCount);
                }
                TaskPinService.Instance.RefreshPinStatus();
            }
        }

        private void HandleTaskReopened(GameTaskObject task)
        {
            if (task == null) return;

            string roomId = ResolveRoomIdForTask(task);
            if (!string.IsNullOrEmpty(roomId))
            {
                if (!_roomActiveTasks.TryGetValue(roomId, out var set))
                {
                    set = new HashSet<GameTaskObject>();
                    _roomActiveTasks[roomId] = set;
                }
                set.Add(task);

                int count = set.Count;
                var slot = GetSlot(roomId);
                if (slot != null)
                {
                    slot.SetTaskActive(ShouldShowTasksForCurrentRole(), count);
                }
            }
        }

        private void HandleActChanged(MatchAct newAct)
        {
            if (_taskManager != null && _taskManager.ActiveTasks != null)
            {
                HandleTasksActivated(_taskManager.ActiveTasks);
            }
        }

        public void RefreshTaskMarkersVisual()
        {
            bool showTasks = ShouldShowTasksForCurrentRole();

            foreach (var slot in roomSlots)
            {
                if (slot == null || string.IsNullOrEmpty(slot.RoomId)) continue;

                int count = showTasks ? GetRoomActiveTaskCount(slot.RoomId) : 0;
                slot.SetTaskActive(count > 0, count);
            }

            RefreshPinnedSlotVisuals();
        }

        private bool ShouldShowTasksForCurrentRole()
        {
            if (showTasksForInfected) return true;

            var allStates = OUTBREAK.Game.PlayerState.AllPlayers;
            for (int i = 0; i < allStates.Count; i++)
            {
                var state = allStates[i];
                if (state == null) continue;
                var pc = state.GetComponent<PlayerController>();
                if (pc != null && pc.Object != null && pc.Object.IsValid && pc.HasInputAuthority)
                {
                    return state.IsSurvivor || state.IsDCA;
                }
                var ic = state.GetComponent<Outbreak.Infected.InfectedController>();
                if (ic != null && ic.Object != null && ic.Object.IsValid && ic.HasInputAuthority)
                {
                    return false;
                }
            }

            return true;
        }

        public string ResolveRoomIdForTask(GameTaskObject task)
        {
            if (task == null) return null;

            // 1. Kiểm tra targetRoomId gán trực tiếp trên GameTaskObject
            if (!string.IsNullOrEmpty(task.TargetRoomId))
            {
                return task.TargetRoomId;
            }

            // 2. Kiểm tra nếu task có component MinimapTaskMarker được cấu hình thủ công
            var marker = task.GetComponent<MinimapTaskMarker>();
            if (marker != null && !string.IsNullOrEmpty(marker.TargetRoomId))
            {
                task.TargetRoomId = marker.TargetRoomId;
                return marker.TargetRoomId;
            }

            // 3. Tra cứu từ TaskDatabaseSO
            string dbRoom = TaskDatabaseSO.Instance?.GetRoomIdForTask(task.TaskIdInt, task.displayName);
            if (!string.IsNullOrEmpty(dbRoom))
            {
                task.TargetRoomId = dbRoom;
                return dbRoom;
            }

            // 4. Nhận diện theo từ khóa trong tên GameObject / DisplayName nếu có
            string lowerName = (task.displayName + " " + task.gameObject.name).ToLower();
            if (lowerName.Contains("secret_lab") || lowerName.Contains("bí mật")) return "SECRET_LAB";
            if (lowerName.Contains("chemical") || lowerName.Contains("pha chế") || lowerName.Contains("vaccine")) return "CHEMICAL";
            if (lowerName.Contains("medical") || lowerName.Contains("y tế")) return "MEDICAL";
            if (lowerName.Contains("quarantine") || lowerName.Contains("cách ly")) return "QUARANTINE";
            if (lowerName.Contains("workshop") || lowerName.Contains("xưởng")) return "WORKSHOP";
            if (lowerName.Contains("armory") || lowerName.Contains("vũ khí")) return "ARMORY";
            if (lowerName.Contains("security") || lowerName.Contains("an ninh")) return "SECURITY";
            if (lowerName.Contains("storage") || lowerName.Contains("lưu trữ")) return "STORAGE";
            if (lowerName.Contains("supply") || lowerName.Contains("tiếp tế")) return "SUPPLY";
            if (lowerName.Contains("biology") || lowerName.Contains("sinh học")) return "BIOLOGY";

            // 5. Tự động nhận diện theo tọa độ thế giới (Vector3) đối chiếu thể tích RoomZone
            string roomFromPos = GetRoomIdFromPosition(task.transform.position);
            if (!string.IsNullOrEmpty(roomFromPos))
            {
                task.TargetRoomId = roomFromPos;
                return roomFromPos;
            }

            return null;
        }

        public string GetRoomIdFromPosition(Vector3 worldPos)
        {
            if (_allRoomZones.Count == 0)
            {
                EnsureRuntimeRoomZones();
            }

            // A. Kiểm tra thể tích collider RoomZone
            foreach (var zone in _allRoomZones)
            {
                if (zone != null && zone.ContainsPoint(worldPos))
                {
                    return zone.RoomId;
                }
            }

            // B. Dự phòng: Tìm phòng có tâm 2D (XZ) gần nhất trong phạm vi 35m
            RoomZone closestZone = null;
            float closestDistSqr = float.MaxValue;
            Vector2 p2D = new Vector2(worldPos.x, worldPos.z);

            foreach (var zone in _allRoomZones)
            {
                if (zone == null) continue;
                Vector2 z2D = new Vector2(zone.transform.position.x, zone.transform.position.z);
                float d = (p2D - z2D).sqrMagnitude;
                if (d < closestDistSqr)
                {
                    closestDistSqr = d;
                    closestZone = zone;
                }
            }

            if (closestZone != null && closestDistSqr < 35f * 35f)
            {
                return closestZone.RoomId;
            }

            return null;
        }

        public void RegisterTaskMarker(MinimapTaskMarker marker)
        {
            if (marker == null || string.IsNullOrEmpty(marker.TargetRoomId)) return;

            if (!_roomTaskMarkers.TryGetValue(marker.TargetRoomId, out var markers))
            {
                markers = new HashSet<MinimapTaskMarker>();
                _roomTaskMarkers[marker.TargetRoomId] = markers;
            }

            markers.Add(marker);
            UpdateRoomTaskSlot(marker.TargetRoomId);
        }

        public void UnregisterTaskMarker(MinimapTaskMarker marker)
        {
            if (marker == null || string.IsNullOrEmpty(marker.TargetRoomId)) return;

            if (_roomTaskMarkers.TryGetValue(marker.TargetRoomId, out var markers))
            {
                markers.Remove(marker);
                if (markers.Count == 0)
                {
                    _roomTaskMarkers.Remove(marker.TargetRoomId);
                }
            }

            UpdateRoomTaskSlot(marker.TargetRoomId);
        }

        public void ToggleRoomTaskPin(string roomId)
        {
            if (string.IsNullOrEmpty(roomId) || !CanLocalPlayerPin()) return;

            TaskPinTarget target = ResolvePinTargetForRoom(roomId);
            if (target == null) return;

            TaskPinService.Instance.TogglePin(target);
            if (TaskPinService.Instance.HasPinnedTarget)
            {
                Outbreak.UI.TaskWaypointMarker.EnsureInstance();
            }
        }

        public void SetRoomTaskActive(string roomId, bool active)
        {
            var slot = GetSlot(roomId);
            if (slot != null)
            {
                slot.SetTaskActive(active);
                slot.SetPinned(active && TaskPinService.Instance.IsRoomPinned(roomId));
            }
        }

        private void HandlePinnedTaskChanged(TaskPinTarget pinnedTarget)
        {
            RefreshPinnedSlotVisuals();
        }

        private void RefreshPinnedSlotVisuals()
        {
            foreach (var slot in roomSlots)
            {
                if (slot == null || string.IsNullOrEmpty(slot.RoomId)) continue;
                bool isPinned = slot.HasActiveTask && TaskPinService.Instance.IsRoomPinned(slot.RoomId);
                slot.SetPinned(isPinned);
            }
        }

        private void UpdateRoomTaskSlot(string roomId)
        {
            var slot = GetSlot(roomId);
            if (slot == null) return;

            bool showTasks = ShouldShowTasksForCurrentRole();
            int count = showTasks ? GetRoomActiveTaskCount(roomId) : 0;
            slot.SetTaskActive(count > 0, count);
            slot.SetPinned(count > 0 && TaskPinService.Instance.IsRoomPinned(roomId));
        }

        private int GetRoomActiveTaskCount(string roomId)
        {
            int taskCount = 0;
            if (_roomActiveTasks.TryGetValue(roomId, out var tasks) && tasks != null)
            {
                taskCount = tasks.Count;
            }

            int markerCount = 0;
            if (_roomTaskMarkers.TryGetValue(roomId, out var markers) && markers != null)
            {
                foreach (var marker in markers)
                {
                    if (marker != null && marker.IsActiveForPin)
                    {
                        markerCount++;
                    }
                }
            }

            return Mathf.Max(taskCount, markerCount);
        }

        private bool CanLocalPlayerPin()
        {
            var allStates = FindObjectsByType<OUTBREAK.Game.PlayerState>(FindObjectsSortMode.None);
            foreach (var state in allStates)
            {
                if (state == null) continue;

                var pc = state.GetComponent<PlayerController>();
                if (pc != null && pc.Object != null && pc.Object.IsValid && pc.HasInputAuthority)
                {
                    return !state.IsInfected;
                }

                var ic = state.GetComponent<Outbreak.Infected.InfectedController>();
                if (ic != null && ic.Object != null && ic.Object.IsValid && ic.HasInputAuthority)
                {
                    return false;
                }
            }

            return true;
        }

        private TaskPinTarget ResolvePinTargetForRoom(string roomId)
        {
            Transform playerTransform = GetLocalPlayerTransform();
            Vector3 referencePosition = playerTransform != null ? playerTransform.position : Vector3.zero;
            bool hasPlayerPos = playerTransform != null;

            MinimapTaskMarker bestMarker = FindBestMarkerInRoom(roomId, referencePosition, hasPlayerPos);
            if (bestMarker != null)
            {
                return bestMarker.CreatePinTarget();
            }

            GameTaskObject bestTask = FindBestTaskInRoom(roomId, referencePosition, hasPlayerPos);
            if (bestTask != null)
            {
                string displayName = !string.IsNullOrWhiteSpace(bestTask.displayName)
                    ? bestTask.displayName
                    : bestTask.gameObject.name;
                return new TaskPinTarget(
                    roomId,
                    bestTask.transform,
                    displayName,
                    bestTask.GetComponent<ITaskRequirementProvider>(),
                    () => bestTask == null || bestTask.IsCompleted || !bestTask.gameObject.activeInHierarchy);
            }

            return null;
        }

        private MinimapTaskMarker FindBestMarkerInRoom(string roomId, Vector3 referencePosition, bool hasPlayerPos)
        {
            if (!_roomTaskMarkers.TryGetValue(roomId, out var markers) || markers == null || markers.Count == 0)
            {
                return null;
            }

            MinimapTaskMarker best = null;
            float bestDistSqr = float.MaxValue;

            foreach (var marker in markers)
            {
                if (marker == null || !marker.IsActiveForPin) continue;

                if (!hasPlayerPos)
                {
                    return marker;
                }

                float distSqr = (marker.transform.position - referencePosition).sqrMagnitude;
                if (distSqr < bestDistSqr)
                {
                    bestDistSqr = distSqr;
                    best = marker;
                }
            }

            return best;
        }

        private GameTaskObject FindBestTaskInRoom(string roomId, Vector3 referencePosition, bool hasPlayerPos)
        {
            if (!_roomActiveTasks.TryGetValue(roomId, out var tasks) || tasks == null || tasks.Count == 0)
            {
                return null;
            }

            GameTaskObject best = null;
            float bestDistSqr = float.MaxValue;

            foreach (var task in tasks)
            {
                if (task == null || task.IsCompleted || !task.gameObject.activeInHierarchy) continue;

                if (!hasPlayerPos)
                {
                    return task;
                }

                float distSqr = (task.transform.position - referencePosition).sqrMagnitude;
                if (distSqr < bestDistSqr)
                {
                    bestDistSqr = distSqr;
                    best = task;
                }
            }

            return best;
        }

        // ══════════════════════════════════════════════════════════════════
        // MỞ / ĐÓNG GIAO DIỆN BẢN ĐỒ
        // ══════════════════════════════════════════════════════════════════

        public void ToggleMap()
        {
            SetMapOpen(!_isMapOpen);
        }

        public void SetMapOpen(bool open, bool instant = false)
        {
            _isMapOpen = open;
            OnMapToggleStateChanged?.Invoke(open);

            if (mapRootPanel == null) return;

            if (open)
            {
                CheckCurrentPlayerRoomImmediate();
                UpdateRoomMarkers();
                RefreshTaskMarkersVisual();
            }

            if (toggleButtonLabel != null)
            {
                toggleButtonLabel.text = open ? "CLOSE MAP <color=#00F5FF>[M]</color>" : "OPEN MAP<color=#00F5FF>[M]</color>";
            }

            if (instant || mapFadeDuration <= 0f)
            {
                if (_toggleFadeCoroutine != null) StopCoroutine(_toggleFadeCoroutine);
                mapRootPanel.SetActive(open);
                if (mapCanvasGroup != null)
                {
                    mapCanvasGroup.alpha = open ? 1f : 0f;
                    mapCanvasGroup.interactable = open;
                    mapCanvasGroup.blocksRaycasts = open;
                }
            }
            else
            {
                if (_toggleFadeCoroutine != null) StopCoroutine(_toggleFadeCoroutine);
                _toggleFadeCoroutine = StartCoroutine(FadeMapRoutine(open));
            }
        }

        private System.Collections.IEnumerator FadeMapRoutine(bool targetOpen)
        {
            if (targetOpen)
            {
                mapRootPanel.SetActive(true);
            }

            if (mapCanvasGroup != null)
            {
                float startAlpha = mapCanvasGroup.alpha;
                float targetAlpha = targetOpen ? 1f : 0f;
                float elapsed = 0f;

                while (elapsed < mapFadeDuration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(elapsed / mapFadeDuration);
                    mapCanvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, t);
                    yield return null;
                }

                mapCanvasGroup.alpha = targetAlpha;
                mapCanvasGroup.interactable = targetOpen;
                mapCanvasGroup.blocksRaycasts = targetOpen;
            }

            if (!targetOpen)
            {
                mapRootPanel.SetActive(false);
            }

            _toggleFadeCoroutine = null;
        }

        // ══════════════════════════════════════════════════════════════════
        // MÀU SẮC THEO VAI TRÒ (DCA / SURVIVOR / INFECTED)
        // ══════════════════════════════════════════════════════════════════

        public Color GetCurrentPlayerColor()
        {
            if (!tintByPlayerRole) return defaultPlayerColor;

            var allStates = FindObjectsByType<OUTBREAK.Game.PlayerState>(FindObjectsSortMode.None);
            foreach (var state in allStates)
            {
                if (state == null) continue;
                var pc = state.GetComponent<PlayerController>();
                if (pc != null && pc.Object != null && pc.Object.IsValid && pc.HasInputAuthority)
                {
                    return GetRoleColor(state.CurrentRole);
                }
                var ic = state.GetComponent<Outbreak.Infected.InfectedController>();
                if (ic != null && ic.Object != null && ic.Object.IsValid && ic.HasInputAuthority)
                {
                    return new Color(1f, 0.25f, 0.25f, 1f); // Đỏ rực
                }
            }

            return defaultPlayerColor;
        }

        private static Color GetRoleColor(OUTBREAK.Core.PlayerRole role)
        {
            switch (role)
            {
                case OUTBREAK.Core.PlayerRole.DCA:
                    return new Color(0.15f, 0.9f, 1f, 1f);      // Cyan
                case OUTBREAK.Core.PlayerRole.Survivor:
                    return new Color(0.25f, 1f, 0.45f, 1f);     // Xanh lá
                case OUTBREAK.Core.PlayerRole.Infected:
                    return new Color(1f, 0.25f, 0.25f, 1f);     // Đỏ rực
                default:
                    return Color.white;
            }
        }

        public void RegisterRoomSlot(MinimapRoomSlot slot)
        {
            if (slot == null || roomSlots.Contains(slot)) return;
            roomSlots.Add(slot);
            BuildSlotLookup();
        }
    }
}
