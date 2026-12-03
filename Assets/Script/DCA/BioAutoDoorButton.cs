using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

namespace OUTBREAK.DCA
{
    /// <summary>
    /// Gắn lên Button trong Door_Buttons_Container của DCA_Dashboard_Canvas (cả trên HUD và màn hình Máy Tính Bảng).
    /// Khi nhấn nút (hoặc bấm Space trên Tablet) → gọi RequestLockdownFromDCA() trên TẤT CẢ cửa trong danh sách để khóa 45 giây.
    /// Tự động Auto-Bind dữ liệu cửa từ Scene nếu nút nằm trên Máy Tính Bảng được instantiate runtime.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class BioAutoDoorButton : MonoBehaviour
    {
        [Header("Liên kết Cửa – Tự động đồng bộ từ Scene nếu để trống")]
        [Tooltip("Danh sách các Bio_AutoDoor sẽ bị đóng 45 giây CÙNG LÚC khi nhấn nút này")]
        [SerializeField] private BioAutoDoorController[] bioAutoDoors;

        [Header("UI Label (Tùy chọn)")]
        [SerializeField] private TextMeshProUGUI btnLabel;

        [SerializeField] private string labelWhenOpen   = "🔒 LOCK BIO DOOR";
        [SerializeField] private string labelWhenClosed = "⏳ LOCKING...";
        [SerializeField] private string labelCooldown   = "⏳ COOLDOWN...";

        private const float BindingRetryInterval = 1f;
        private const float StatusRefreshInterval = 0.2f;
        private static BioAutoDoorController[] _sceneDoorCache;
        private static BioAutoDoorButton[] _sceneButtonCache;
        private static int _sceneCacheHandle = int.MinValue;
        private static float _nextSceneCacheRefreshTime;

        private Button _btn;
        private float _nextBindingAttemptTime;
        private float _nextStatusRefreshTime;
        private bool? _lastInteractable;
        private int _lastCountdownMode = -1;
        private int _lastCountdownSeconds = int.MinValue;

        public BioAutoDoorController[] Doors => bioAutoDoors;

        // ─── Unity Lifecycle ──────────────────────────────────────────────────────

        private void Awake()
        {
            _btn = GetComponent<Button>();
            _btn.onClick.RemoveListener(OnButtonClicked);
            _btn.onClick.AddListener(OnButtonClicked);

            if (btnLabel == null)
                btnLabel = GetComponentInChildren<TextMeshProUGUI>();

            AutoBindDoorsIfEmpty();
        }

        private void Start()
        {
            AutoBindDoorsIfEmpty();
        }

        private void OnEnable()
        {
            AutoBindDoorsIfEmpty();
        }

        private void Update()
        {
            if (!HasAnyBoundDoor())
            {
                AutoBindDoorsIfEmpty();
                if (!HasAnyBoundDoor())
                {
                    SetInteractable(false);
                    return;
                }
            }

            if (Time.unscaledTime < _nextStatusRefreshTime)
                return;

            _nextStatusRefreshTime = Time.unscaledTime + StatusRefreshInterval;

            // Nút chỉ bấm được khi CỬA CÓ ĐIỆN VÀ còn có thể khóa
            bool anyPowered  = AnyIsPowered();
            bool anyCanLock  = AnyCanLockdown();
            bool allClosed   = AllAreClosed();
            bool anyCooldown = AnyOnCooldown();

            SetInteractable(anyPowered && anyCanLock);

            if (btnLabel != null)
            {
                if (!anyPowered)
                {
                    SetLabel(GetOutageReasonText());
                    _lastCountdownMode = -1;
                }
                else if (allClosed)
                {
                    int remainingSeconds = Mathf.RoundToInt(MaxRemainingLockdownTime());
                    SetCountdownLabel(0, remainingSeconds, labelWhenClosed);
                }
                else if (anyCooldown && !anyCanLock)
                {
                    int cooldownSeconds = Mathf.RoundToInt(MaxRemainingCooldown());
                    SetCountdownLabel(1, cooldownSeconds, labelCooldown);
                }
                else
                {
                    SetLabel(labelWhenOpen);
                    _lastCountdownMode = -1;
                }
            }
        }

        /// <summary>
        /// Tự động liên kết các cánh cửa tương ứng trong Scene nếu nút này nằm trên Máy tính bảng runtime.
        /// </summary>
        public void AutoBindDoorsIfEmpty()
        {
            TryAutoBindDoors(false);
        }

        private bool HasAnyBoundDoor()
        {
            if (bioAutoDoors == null) return false;
            foreach (BioAutoDoorController door in bioAutoDoors)
            {
                if (door != null) return true;
            }
            return false;
        }

        private void TryAutoBindDoors(bool force)
        {
            if (HasAnyBoundDoor())
                return;

            if (force || Time.unscaledTime >= _nextBindingAttemptTime)
            {
                _nextBindingAttemptTime = Time.unscaledTime + BindingRetryInterval;
            }
            else
            {
                return;
            }

            RefreshSceneCaches(force);

            // 1. Tìm từ Canvas HUD gốc trong Scene
            int myIndex = transform.GetSiblingIndex();

            // Ưu tiên 1: Cùng tên và cùng vị trí sibling index trong Door_Buttons_Container
            foreach (var other in _sceneButtonCache)
            {
                if (other == null || other == this)
                    continue;

                if (other.gameObject.name == this.gameObject.name)
                {
                    if (other.HasAnyBoundDoor())
                    {
                        if (other.transform.GetSiblingIndex() == myIndex)
                        {
                            this.bioAutoDoors = other.bioAutoDoors;
                            return;
                        }
                    }
                }
            }

            // Ưu tiên 2: Cùng tên GameObject
            foreach (var other in _sceneButtonCache)
            {
                if (other == null || other == this)
                    continue;

                if (other.gameObject.name == this.gameObject.name)
                {
                    if (other.HasAnyBoundDoor())
                    {
                        this.bioAutoDoors = other.bioAutoDoors;
                        return;
                    }
                }
            }

            // Ưu tiên 3: Quét trực tiếp các BioAutoDoorController trong Scene theo từ khóa phòng
            AutoBindDoorsByKeyword(_sceneDoorCache);
        }

        private static void RefreshSceneCaches(bool force)
        {
            int sceneHandle = SceneManager.GetActiveScene().handle;
            if (sceneHandle != _sceneCacheHandle)
            {
                _sceneCacheHandle = sceneHandle;
                _sceneDoorCache = null;
                _sceneButtonCache = null;
                force = true;
            }

            if (!force && _sceneDoorCache != null && Time.unscaledTime < _nextSceneCacheRefreshTime)
                return;

            _sceneDoorCache = Object.FindObjectsByType<BioAutoDoorController>(FindObjectsSortMode.None);
            _sceneButtonCache = Object.FindObjectsByType<BioAutoDoorButton>(FindObjectsSortMode.None);
            _nextSceneCacheRefreshTime = Time.unscaledTime + BindingRetryInterval;
        }

        private void AutoBindDoorsByKeyword(BioAutoDoorController[] allDoors)
        {
            string keyword = GetDoorKeyword(gameObject.name);
            if (string.IsNullOrEmpty(keyword)) return;

            var matched = new List<BioAutoDoorController>();

            foreach (var door in allDoors)
            {
                if (door == null) continue;
                string doorId = NormalizeName($"{door.DoorDisplayName} {door.gameObject.name}");
                if (doorId.Contains(keyword))
                {
                    matched.Add(door);
                }
            }

            if (matched.Count > 0)
            {
                this.bioAutoDoors = matched.ToArray();
            }
        }

        private static string GetDoorKeyword(string buttonName)
        {
            string keyword = NormalizeName(buttonName);
            if (keyword.StartsWith("BTNBIODOOR"))
                keyword = keyword.Substring("BTNBIODOOR".Length);
            else if (keyword.StartsWith("BTN"))
                keyword = keyword.Substring("BTN".Length);

            switch (keyword)
            {
                case "GENAUTX":
                    return "GENAUX";
                default:
                    return keyword;
            }
        }

        private static string NormalizeName(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;

            var normalized = new StringBuilder(value.Length);
            foreach (char character in value)
            {
                if (char.IsLetterOrDigit(character))
                    normalized.Append(char.ToUpperInvariant(character));
            }
            return normalized.ToString();
        }

        private void SetInteractable(bool interactable)
        {
            if (_btn != null && (!_lastInteractable.HasValue || _lastInteractable.Value != interactable))
            {
                _btn.interactable = interactable;
                _lastInteractable = interactable;
            }
        }

        private void SetLabel(string value)
        {
            if (btnLabel != null && btnLabel.text != value)
                btnLabel.text = value;
        }

        private void SetCountdownLabel(int mode, int seconds, string label)
        {
            if (_lastCountdownMode == mode && _lastCountdownSeconds == seconds)
                return;

            _lastCountdownMode = mode;
            _lastCountdownSeconds = seconds;
            SetLabel($"{label} ({seconds}s)");
        }

        // ─── Button Click ─────────────────────────────────────────────────────────

        public void OnButtonClicked() => TryExecuteLockdown();

        public bool TryExecuteLockdown()
        {
            if (!HasAnyBoundDoor())
            {
                TryAutoBindDoors(true);
            }

            if (!HasAnyBoundDoor())
            {
                Debug.LogWarning($"[BioAutoDoorButton] Nút {gameObject.name} chưa tìm thấy BioAutoDoorController tương ứng!");
                return false;
            }

            if (!AnyCanLockdown())
            {
                Debug.LogWarning($"[BioAutoDoorButton] {gameObject.name}: Cửa đang trong quá trình đóng, đang hồi chiêu hoặc mất điện.");
                return false;
            }

            if (DCADashboardController.Instance != null)
            {
                if (!DCADashboardController.Instance.TryPerformDCAAction($"Lock Bio Doors ({gameObject.name})"))
                    return false;
            }

            int lockedCount = 0;
            foreach (BioAutoDoorController door in bioAutoDoors)
            {
                if (door == null || !door.CanLockdown) continue;

                door.RequestLockdownFromDCA();
                lockedCount++;
            }

            if (lockedCount == 0)
            {
                Debug.LogWarning($"[BioAutoDoorButton] {gameObject.name}: Cửa đang trong quá trình đóng hoặc đang hồi chiêu.");
                return false;
            }

            Debug.Log($"[BioAutoDoorButton] {gameObject.name}: ĐÃ KHÓA 45 GIÂY THÀNH CÔNG CHO {lockedCount} CỬA!");
            DCATabletScreenController.Instance?.NotifyDoorLockdownIssued(_btn);
            return true;
        }

        // ─── Helpers – Trạng thái tổng hợp nhóm cửa ─────────────────────────────

        /// <summary>Trả về true nếu CÓ ÍT NHẤT 1 cửa còn có thể khóa.</summary>
        public bool AnyCanLockdown()
        {
            if (bioAutoDoors == null) return false;
            foreach (BioAutoDoorController door in bioAutoDoors)
            {
                if (door != null && door.CanLockdown) return true;
            }
            return false;
        }

        /// <summary>Trả về true nếu TẤT CẢ cửa hợp lệ đang ở trạng thái đóng.</summary>
        public bool AllAreClosed()
        {
            if (bioAutoDoors == null || bioAutoDoors.Length == 0) return false;
            foreach (BioAutoDoorController door in bioAutoDoors)
            {
                if (door != null && !door.IsClosed) return false;
            }
            return true;
        }

        /// <summary>Trả về true nếu CÓ ÍT NHẤT 1 cửa đang trong cooldown.</summary>
        public bool AnyOnCooldown()
        {
            if (bioAutoDoors == null) return false;
            foreach (BioAutoDoorController door in bioAutoDoors)
            {
                if (door != null && door.RemainingCooldown > 0f) return true;
            }
            return false;
        }

        /// <summary>Thời gian khóa còn lại LỚN NHẤT trong nhóm (để hiển thị label).</summary>
        public float MaxRemainingLockdownTime()
        {
            float max = 0f;
            if (bioAutoDoors == null) return max;
            foreach (BioAutoDoorController door in bioAutoDoors)
            {
                if (door != null && door.RemainingLockdownTime > max)
                    max = door.RemainingLockdownTime;
            }
            return max;
        }

        /// <summary>Cooldown còn lại LỚN NHẤT trong nhóm (để hiển thị label).</summary>
        public float MaxRemainingCooldown()
        {
            float max = 0f;
            if (bioAutoDoors == null) return max;
            foreach (BioAutoDoorController door in bioAutoDoors)
            {
                if (door != null && door.RemainingCooldown > max)
                    max = door.RemainingCooldown;
            }
            return max;
        }

        /// <summary>Trả về true nếu CÓ ÍT NHẤT 1 cửa còn có điện.</summary>
        public bool AnyIsPowered()
        {
            if (bioAutoDoors == null || bioAutoDoors.Length == 0) return true;
            foreach (var door in bioAutoDoors)
            {
                if (door != null && door.IsPowered) return true;
            }
            return false;
        }

        /// <summary>Hiển thị nguyên nhân mất điện cụ thể trên nhãn nút để DCA nắm được trên Tablet/Dashboard.</summary>
        public string GetOutageReasonText()
        {
            if (Outbreak.Game.PowerGridManager.Instance != null && !Outbreak.Game.PowerGridManager.Instance.IsMainPowerOnline)
            {
                if (!Outbreak.Game.PowerGridManager.Instance.IsMainGeneratorOnline)
                    return "[!] GENERATOR OUT OF FUEL";
                if (!Outbreak.Game.PowerGridManager.Instance.IsMainTransformerOnline)
                    return "[!] MAIN TRANSFORMER DAMAGED";
                return "[!] MAIN POWER OUTAGE";
            }

            if (bioAutoDoors != null)
            {
                foreach (var door in bioAutoDoors)
                {
                    if (door != null && door.Zone != null)
                    {
                        if (door.Zone.RequiresSecondaryRegulator && Outbreak.Game.PowerGridManager.Instance != null && !Outbreak.Game.PowerGridManager.Instance.IsSecondaryRegulatorOnline)
                        {
                            return "[!] SECONDARY REGULATOR DAMAGED (TECH)";
                        }
                        if (door.Zone.HasEBoxes && !door.Zone.IsRoomPowered)
                        {
                            return "[!] ROOM E-BOX DAMAGED";
                        }
                    }
                }
            }

            return "[!] DOOR UNPOWERED";
        }
    }
}
