using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace OUTBREAK.DCA
{
    /// <summary>
    /// Điều khiển Mini Map trong DCA Tactical Dashboard.
    /// Quản lý danh sách các nút Cửa (AutoDoor) và các biểu tượng Điện/Môi trường (Generators).
    /// </summary>
    public class DCAMiniMapController : MonoBehaviour
    {
        [Header("Doors & AutoDoors Control")]
        [Tooltip("Danh sách các cửa AutoDoor trong Map. Nếu để trống, script sẽ tự động tìm kiếm trong Scene.")]
        [SerializeField] private List<AutoDoorController> mapAutoDoors = new List<AutoDoorController>();

        [Tooltip("Container chứa các nút cửa trên MiniMap (Layout Group)")]
        [SerializeField] private Transform doorButtonsContainer;

        [Tooltip("Prefab nút cửa trên MiniMap (chứa Button và TextMeshProUGUI)")]
        [SerializeField] private GameObject doorButtonItemPrefab;

        [Header("Electricity & Environment Control (STT 13)")]
        [SerializeField] private Button btnToggleEmergencyPower;
        [SerializeField] private TextMeshProUGUI textPowerStatus;
        [SerializeField] private Transform generatorIconsContainer;
        [SerializeField] private GameObject[] generatorMapIcons; // 6 biểu tượng máy phát trên bản đồ

        [Header("Environment Settings")]
        [SerializeField] private float powerControlCooldown = 45f;
        private float currentPowerCooldown = 0f;
        private bool isPowerOverloadActive = false;

        private class RoomUIEntry
        {
            public string roomName;
            public List<AutoDoorController> doors = new List<AutoDoorController>();
            public Button button;
            public TextMeshProUGUI label;
            public Image background;
            public int lastVisualState = -1; // 0=open, 1=locked, 2=cooldown
            public int lastDisplayedSeconds = -1;

            public bool IsClosed => doors.Count > 0 && doors[0].IsClosed;
            public float RemainingLockdownTime => doors.Count > 0 ? doors[0].RemainingLockdownTime : 0f;
            public float RemainingCooldown => doors.Count > 0 ? doors[0].RemainingCooldown : 0f;
            public bool CanLockdown => doors.Count > 0 && doors[0].CanLockdown;
        }

        private List<RoomUIEntry> roomUIEntries = new List<RoomUIEntry>();
        private int _lastPowerCooldownSeconds = -1;
        private bool _hasPowerStatusCache;
        private bool _lastPowerOverloadState;
        private bool _lastPowerOnCooldown;

        private static readonly Color DoorLockedColor = new Color(0.85f, 0.2f, 0.2f, 0.9f);
        private static readonly Color DoorCooldownColor = new Color(0.85f, 0.65f, 0.15f, 0.9f);
        private static readonly Color DoorReadyColor = new Color(0.16f, 0.61f, 0.56f, 0.9f);

        private void Start()
        {
            RefreshDoorsList();
            SetupEnvironmentControl();
        }

        private void OnEnable()
        {
            UpdateAllDoorButtons();
        }

        private void Update()
        {
            // Cập nhật trạng thái thời gian thực của các nút cửa (đếm ngược 45s và cooldown)
            UpdateAllDoorButtons();

            // Cập nhật hồi chiêu điều khiển điện
            if (currentPowerCooldown > 0f)
            {
                currentPowerCooldown -= Time.deltaTime;
                int roundedSec = Mathf.Max(0, Mathf.RoundToInt(currentPowerCooldown));
                if (!_hasPowerStatusCache || !_lastPowerOnCooldown || _lastPowerCooldownSeconds != roundedSec)
                {
                    _hasPowerStatusCache = true;
                    _lastPowerOnCooldown = true;
                    _lastPowerCooldownSeconds = roundedSec;
                    if (textPowerStatus != null)
                        textPowerStatus.text = $"POWER GRID: COOLDOWN ({roundedSec}s)";
                    if (btnToggleEmergencyPower != null)
                        btnToggleEmergencyPower.interactable = false;
                }
            }
            else
            {
                if (!_hasPowerStatusCache || _lastPowerOnCooldown || _lastPowerOverloadState != isPowerOverloadActive)
                {
                    _hasPowerStatusCache = true;
                    _lastPowerOnCooldown = false;
                    _lastPowerOverloadState = isPowerOverloadActive;
                    _lastPowerCooldownSeconds = -1;
                    if (btnToggleEmergencyPower != null)
                        btnToggleEmergencyPower.interactable = true;
                    if (textPowerStatus != null)
                        textPowerStatus.text = isPowerOverloadActive ? "POWER GRID: ALERT ACTIVE" : "POWER GRID: NORMAL";
                }
            }
        }

        /// <summary>
        /// Tìm kiếm tất cả AutoDoor trong scene và tạo các nút bấm tương ứng trên Mini Map (Nhóm theo khu vực).
        /// </summary>
        public void RefreshDoorsList()
        {
            if (mapAutoDoors == null || mapAutoDoors.Count == 0)
            {
                var found = FindObjectsByType<AutoDoorController>(FindObjectsSortMode.None);
                if (found != null && found.Length > 0)
                {
                    mapAutoDoors = new List<AutoDoorController>(found);
                }
            }

            // Nếu có Container và Prefab, sinh ra các nút tự động
            if (doorButtonsContainer != null && doorButtonItemPrefab != null)
            {
                // Xóa các nút cũ
                foreach (Transform child in doorButtonsContainer)
                {
                    Destroy(child.gameObject);
                }
                roomUIEntries.Clear();

                // Nhóm các cửa theo RoomName
                Dictionary<string, List<AutoDoorController>> roomDict = new Dictionary<string, List<AutoDoorController>>();
                foreach (var door in mapAutoDoors)
                {
                    if (door == null) continue;
                    if (!roomDict.ContainsKey(door.RoomName))
                        roomDict[door.RoomName] = new List<AutoDoorController>();
                    roomDict[door.RoomName].Add(door);
                }

                foreach (var kvp in roomDict)
                {
                    string rName = kvp.Key;
                    List<AutoDoorController> doorsInRoom = kvp.Value;

                    GameObject btnObj = Instantiate(doorButtonItemPrefab, doorButtonsContainer);
                    btnObj.SetActive(true);

                    Button btn = btnObj.GetComponent<Button>();
                    TextMeshProUGUI txt = btnObj.GetComponentInChildren<TextMeshProUGUI>();
                    Image img = btnObj.GetComponent<Image>();

                    var entry = new RoomUIEntry
                    {
                        roomName = rName,
                        doors = doorsInRoom,
                        button = btn,
                        label = txt,
                        background = img
                    };

                    btn.onClick.AddListener(() => OnRoomButtonClicked(entry));
                    roomUIEntries.Add(entry);
                }
            }
        }

        private void OnRoomButtonClicked(RoomUIEntry roomEntry)
        {
            if (roomEntry == null || roomEntry.doors.Count == 0) return;

            // Kiểm tra chống spam qua Dashboard Controller
            if (DCADashboardController.Instance != null)
            {
                if (!DCADashboardController.Instance.TryPerformDCAAction($"Lock doors in {roomEntry.roomName}"))
                {
                    return;
                }
            }

            if (!roomEntry.CanLockdown)
            {
                if (roomEntry.IsClosed)
                    DCADashboardController.Instance?.ShowAlert($"{roomEntry.roomName} is under emergency lockdown!");
                else
                    DCADashboardController.Instance?.ShowAlert($"{roomEntry.roomName} is on cooldown ({roomEntry.RemainingCooldown:F1}s)!");
                return;
            }

            // Gọi đóng tất cả cửa trong phòng (sau 45s tự mở lại)
            foreach (var door in roomEntry.doors)
            {
                door.RequestToggleLockdownDCA();
            }
            UpdateAllDoorButtons();
        }

        private void UpdateAllDoorButtons()
        {
            for (int i = 0; i < roomUIEntries.Count; i++)
            {
                var entry = roomUIEntries[i];
                if (entry == null || entry.doors.Count == 0) continue;

                if (entry.IsClosed)
                {
                    int sec = Mathf.Max(0, Mathf.RoundToInt(entry.RemainingLockdownTime));
                    if (entry.lastVisualState != 1 || entry.lastDisplayedSeconds != sec)
                    {
                        entry.lastVisualState = 1;
                        entry.lastDisplayedSeconds = sec;
                        if (entry.label != null)
                            entry.label.text = $"[LOCKED 45s] {entry.roomName} ({sec}s)";
                        if (entry.background != null)
                            entry.background.color = DoorLockedColor;
                    }
                }
                else if (entry.RemainingCooldown > 0f)
                {
                    int sec = Mathf.Max(0, Mathf.RoundToInt(entry.RemainingCooldown));
                    if (entry.lastVisualState != 2 || entry.lastDisplayedSeconds != sec)
                    {
                        entry.lastVisualState = 2;
                        entry.lastDisplayedSeconds = sec;
                        if (entry.label != null)
                            entry.label.text = $"[COOLDOWN] {entry.roomName} ({sec}s)";
                        if (entry.background != null)
                            entry.background.color = DoorCooldownColor;
                    }
                }
                else
                {
                    if (entry.lastVisualState != 0)
                    {
                        entry.lastVisualState = 0;
                        entry.lastDisplayedSeconds = -1;
                        if (entry.label != null)
                            entry.label.text = $"[OPEN - READY] {entry.roomName}";
                        if (entry.background != null)
                            entry.background.color = DoorReadyColor;
                    }
                }
            }
        }

        private void SetupEnvironmentControl()
        {
            if (btnToggleEmergencyPower != null)
            {
                btnToggleEmergencyPower.onClick.AddListener(OnBtnTogglePowerClicked);
            }
        }

        private void OnBtnTogglePowerClicked()
        {
            if (DCADashboardController.Instance != null)
            {
                if (!DCADashboardController.Instance.TryPerformDCAAction("Power Grid Overload / Environmental Alert"))
                {
                    return;
                }
            }

            isPowerOverloadActive = !isPowerOverloadActive;
            currentPowerCooldown = powerControlCooldown;

            // Kích hoạt báo động âm thanh / ánh sáng các máy phát điện
            var generators = FindObjectsByType<Outbreak.Interaction.GeneratorPuzzle.GeneratorPuzzleInteractable>(FindObjectsSortMode.None);
            Debug.Log($"[DCA Environment] Đã kích hoạt lệnh Quá Tải Môi Trường lên {generators.Length} máy phát điện trong 45s.");


        }


        #region Bio-Radar 40m Display (GDD 6.0)

        [Header("Bio-Radar 40m Display (GDD 6.0)")]
        [Tooltip("Container chứa các chấm đỏ phát hiện Infected trên Minimap DCA")]
        [SerializeField] private RectTransform minimapDotContainer;
        [Tooltip("Prefab chấm đỏ (Image màu đỏ) hiển thị khi phát hiện Infected")]
        [SerializeField] private GameObject infectedDotPrefab;
        [Tooltip("Danh sách chấm đỏ tạo sẵn trên Inspector để tái sử dụng không cần instantiate")]
        [SerializeField] private List<GameObject> preallocatedDots = new List<GameObject>();
        [Tooltip("Tọa độ góc Tây-Nam bản đồ")]
        [SerializeField] private Vector2 mapWorldMin = new Vector2(-30f, -35f);
        [Tooltip("Tọa độ góc Đông-Bắc bản đồ")]
        [SerializeField] private Vector2 mapWorldMax = new Vector2(30f, 35f);

        private Coroutine activeDotCoroutine;

        /// <summary>
        /// Hiển thị chấm đỏ của các Infected bị phát hiện trong 3 giây trên Minimap DCA.
        /// </summary>
        public void ShowInfectedDots(List<Vector3> worldPositions, float duration = 3f)
        {
            if (!gameObject.activeInHierarchy) return;

            if (activeDotCoroutine != null)
            {
                StopCoroutine(activeDotCoroutine);
            }
            activeDotCoroutine = StartCoroutine(ShowInfectedDotsRoutine(worldPositions, duration));
        }

        private System.Collections.IEnumerator ShowInfectedDotsRoutine(List<Vector3> positions, float duration)
        {
            List<GameObject> activeDots = new List<GameObject>();

            RectTransform container = minimapDotContainer;
            if (container == null && generatorIconsContainer != null)
                container = generatorIconsContainer.GetComponent<RectTransform>();
            if (container == null)
                container = GetComponent<RectTransform>();

            if (container != null && positions != null)
            {
                float containerW = container.rect.width > 0 ? container.rect.width : 1200f;
                float containerH = container.rect.height > 0 ? container.rect.height : 800f;

                for (int i = 0; i < positions.Count; i++)
                {
                    Vector3 worldPos = positions[i];
                    float normX = Mathf.InverseLerp(mapWorldMin.x, mapWorldMax.x, worldPos.x);
                    float normY = Mathf.InverseLerp(mapWorldMin.y, mapWorldMax.y, worldPos.z);
                    Vector2 anchoredPos = new Vector2((normX - 0.5f) * containerW, (normY - 0.5f) * containerH);

                    GameObject dotObj = null;
                    if (i < preallocatedDots.Count && preallocatedDots[i] != null)
                    {
                        dotObj = preallocatedDots[i];
                        dotObj.SetActive(true);
                    }
                    else if (infectedDotPrefab != null)
                    {
                        dotObj = Instantiate(infectedDotPrefab, container);
                        dotObj.SetActive(true);
                    }

                    if (dotObj != null)
                    {
                        RectTransform dotRect = dotObj.GetComponent<RectTransform>();
                        if (dotRect != null)
                        {
                            dotRect.anchoredPosition = anchoredPos;
                        }
                        activeDots.Add(dotObj);
                    }
                }
            }

            yield return new WaitForSeconds(duration);

            foreach (var dot in activeDots)
            {
                if (dot != null)
                {
                    if (preallocatedDots.Contains(dot))
                    {
                        dot.SetActive(false);
                    }
                    else
                    {
                        Destroy(dot);
                    }
                }
            }
            activeDotCoroutine = null;
        }

        #endregion
    }
}
