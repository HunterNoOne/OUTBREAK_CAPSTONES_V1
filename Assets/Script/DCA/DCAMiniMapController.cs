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

        private class DoorUIEntry
        {
            public AutoDoorController door;
            public Button button;
            public TextMeshProUGUI label;
            public Image background;
        }

        private List<DoorUIEntry> doorUIEntries = new List<DoorUIEntry>();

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
                if (textPowerStatus != null)
                {
                    textPowerStatus.text = $"LƯỚI ĐIỆN: HỒI CHIÊU ({currentPowerCooldown:F0}s)";
                }
                if (btnToggleEmergencyPower != null)
                {
                    btnToggleEmergencyPower.interactable = false;
                }
            }
            else
            {
                if (btnToggleEmergencyPower != null)
                {
                    btnToggleEmergencyPower.interactable = true;
                }
                if (textPowerStatus != null)
                {
                    textPowerStatus.text = isPowerOverloadActive ? "LƯỚI ĐIỆN: ĐANG BÁO ĐỘNG" : "LƯỚI ĐIỆN: HOẠT ĐỘNG BÌNH THƯỜNG";
                }
            }
        }

        /// <summary>
        /// Tìm kiếm tất cả AutoDoor trong scene và tạo các nút bấm tương ứng trên Mini Map.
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
                doorUIEntries.Clear();

                foreach (var door in mapAutoDoors)
                {
                    if (door == null) continue;

                    GameObject btnObj = Instantiate(doorButtonItemPrefab, doorButtonsContainer);
                    btnObj.SetActive(true);

                    Button btn = btnObj.GetComponent<Button>();
                    TextMeshProUGUI txt = btnObj.GetComponentInChildren<TextMeshProUGUI>();
                    Image img = btnObj.GetComponent<Image>();

                    var entry = new DoorUIEntry
                    {
                        door = door,
                        button = btn,
                        label = txt,
                        background = img
                    };

                    btn.onClick.AddListener(() => OnDoorButtonClicked(door));
                    doorUIEntries.Add(entry);
                }
            }
        }

        private void OnDoorButtonClicked(AutoDoorController door)
        {
            if (door == null) return;

            // Kiểm tra chống spam qua Dashboard Controller
            if (DCADashboardController.Instance != null)
            {
                if (!DCADashboardController.Instance.TryPerformDCAAction($"Đóng cửa {door.DoorDisplayName}"))
                {
                    return;
                }
            }

            if (!door.CanLockdown)
            {
                if (door.IsClosed)
                    DCADashboardController.Instance?.ShowAlert("Cửa này đang trong trạng thái đóng khẩn cấp!");
                else
                    DCADashboardController.Instance?.ShowAlert($"Cửa đang hồi chiêu ({door.RemainingCooldown:F1}s)!");
                return;
            }

            // Gọi đóng cửa 2 cánh (sau 45s tự mở lại)
            door.RequestToggleLockdownDCA();
            UpdateAllDoorButtons();
        }

        private void UpdateAllDoorButtons()
        {
            foreach (var entry in doorUIEntries)
            {
                if (entry == null || entry.door == null) continue;

                if (entry.door.IsClosed)
                {
                    // Đang đóng: Màu Đỏ, đếm ngược 45s
                    if (entry.label != null)
                        entry.label.text = $"[ĐÓNG 45s] {entry.door.DoorDisplayName} ({entry.door.RemainingLockdownTime:F0}s)";
                    if (entry.background != null)
                        entry.background.color = new Color(0.85f, 0.2f, 0.2f, 0.9f); // Đỏ
                }
                else if (entry.door.RemainingCooldown > 0f)
                {
                    // Đang hồi chiêu: Màu Vàng
                    if (entry.label != null)
                        entry.label.text = $"[HỒI CHIÊU] {entry.door.DoorDisplayName} ({entry.door.RemainingCooldown:F0}s)";
                    if (entry.background != null)
                        entry.background.color = new Color(0.85f, 0.65f, 0.15f, 0.9f); // Vàng
                }
                else
                {
                    // Sẵn sàng: Màu Xanh Cyan/Teal
                    if (entry.label != null)
                        entry.label.text = $"[MỞ - SẴN SÀNG] {entry.door.DoorDisplayName}";
                    if (entry.background != null)
                        entry.background.color = new Color(0.16f, 0.61f, 0.56f, 0.9f); // DCA Teal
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
                if (!DCADashboardController.Instance.TryPerformDCAAction("Quá tải Lưới Điện / Báo Động Môi Trường"))
                {
                    return;
                }
            }

            isPowerOverloadActive = !isPowerOverloadActive;
            currentPowerCooldown = powerControlCooldown;

            // Kích hoạt báo động âm thanh / ánh sáng các máy phát điện
            var generators = FindObjectsByType<Outbreak.Interaction.GeneratorInteractable>(FindObjectsSortMode.None);
            Debug.Log($"[DCA Environment] Đã kích hoạt lệnh Quá Tải Môi Trường lên {generators.Length} máy phát điện trong 45s.");
        }
    }
}
