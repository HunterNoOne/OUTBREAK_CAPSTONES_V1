using System;
using System.Collections.Generic;
using Fusion;
using UnityEngine;
using Outbreak.Interaction;
using Outbreak.Interaction.GeneratorPuzzle;

namespace Outbreak.Game
{
    /// <summary>
    /// Quản lý cây nguồn điện phụ thuộc lẫn nhau trên toàn bản đồ (Power Grid Dependency Tree).
    /// - Nguồn điện tổng (Main Power): Máy phát chính (FuelGenerator) + Máy biến áp chính (MainTransformer).
    /// - Nguồn điện thứ cấp (Secondary Power): Nguồn điện tổng + Máy điều áp thứ cấp (SecondaryRegulator).
    /// - Khi nguồn thay đổi, tự động phát tín hiệu cho tất cả các phòng (RoomPowerZone) cập nhật.
    /// </summary>
    public class PowerGridManager : NetworkBehaviour
    {
        public static PowerGridManager Instance { get; private set; }

        [Tooltip("Máy phát điện chính cần nạp nhiên liệu (Máy cấp điện)")]
        [SerializeField] private FuelGeneratorInteractable mainGenerator;
        public FuelGeneratorInteractable MainGenerator => mainGenerator;
        [Tooltip("Máy biến áp chính của trạm")]
        [SerializeField] private GameTaskObject mainTransformer;
        public GameTaskObject MainTransformer => mainTransformer;
        [Tooltip("Danh sách các máy phát/biến áp Hồi 1 (ví dụ Máy Phát Điện số 1, Máy Phát Điện số 2)")]
        [SerializeField] private List<GameTaskObject> mainTransformers = new List<GameTaskObject>();
        public List<GameTaskObject> MainTransformers => mainTransformers;

        [Header("Secondary Power References")]
        [Tooltip("Máy điều áp thứ cấp (Cần cho Phòng Kỹ Thuật - Hồi 2)")]
        [SerializeField] private GameTaskObject secondaryRegulator;
        public GameTaskObject SecondaryRegulator => secondaryRegulator;

        // ── Networked States ───────────────────────────────────────────────────────
        [Networked] public NetworkBool NetworkedIsMainGeneratorOnline { get; set; }
        [Networked] public NetworkBool NetworkedIsMainTransformerOnline { get; set; }
        [Networked] public NetworkBool NetworkedIsSecondaryRegulatorOnline { get; set; }

        // Local fallback (offline / test scene)
        private bool _localGenOnline = true;
        private bool _localTransOnline = false;
        private bool _localRegOnline = false;

        private ChangeDetector _changeDetector;

        public bool IsMainGeneratorOnline
        {
            get => (Object != null && Object.IsValid) ? (bool)NetworkedIsMainGeneratorOnline : _localGenOnline;
            set
            {
                if (Object != null && Object.IsValid && HasStateAuthority)
                    NetworkedIsMainGeneratorOnline = value;
                else
                    _localGenOnline = value;
                EvaluateGrid();
            }
        }

        public bool IsMainTransformerOnline
        {
            get => (Object != null && Object.IsValid) ? (bool)NetworkedIsMainTransformerOnline : _localTransOnline;
            set
            {
                if (Object != null && Object.IsValid && HasStateAuthority)
                    NetworkedIsMainTransformerOnline = value;
                else
                    _localTransOnline = value;
                EvaluateGrid();
            }
        }

        public bool IsSecondaryRegulatorOnline
        {
            get
            {
                // Nếu Scene không cấu hình máy điều áp thứ cấp riêng hoặc máy bị disable -> Theo máy biến áp chính
                if (secondaryRegulator == null || !secondaryRegulator.gameObject.activeInHierarchy)
                    return IsMainTransformerOnline;

                return (Object != null && Object.IsValid) ? (bool)NetworkedIsSecondaryRegulatorOnline : _localRegOnline;
            }
            set
            {
                if (Object != null && Object.IsValid && HasStateAuthority)
                    NetworkedIsSecondaryRegulatorOnline = value;
                else
                    _localRegOnline = value;
                EvaluateGrid();
            }
        }

        /// <summary>
        /// Nguồn điện tổng: Cả máy cấp điện chính đang chạy VÀ máy biến áp chính đã sửa
        /// </summary>
        public bool IsMainPowerOnline => IsMainGeneratorOnline && IsMainTransformerOnline;

        /// <summary>
        /// Nguồn điện phòng kỹ thuật: Cần nguồn tổng VÀ máy điều áp thứ cấp
        /// </summary>
        public bool IsTechRoomPowerAvailable => IsMainPowerOnline && IsSecondaryRegulatorOnline;

        // Events
        public event Action<bool> OnMainPowerChanged;
        public event Action<bool> OnSecondaryPowerChanged;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this) { Destroy(this); return; }

            AutoFindReferences();
        }

        public override void Spawned()
        {
            _changeDetector = GetChangeDetector(ChangeDetector.Source.SimulationState);

            if (HasStateAuthority)
            {
                // Kiểm tra trạng thái ban đầu của máy phát
                if (mainGenerator != null && mainGenerator.Object != null && mainGenerator.Object.IsValid)
                {
                    NetworkedIsMainGeneratorOnline = mainGenerator.IsRunning;
                }
                EvaluateGrid();
            }
            else
            {
                NotifyLocalGridChanged();
            }
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;
            PollGridState();
        }

        public override void Render()
        {
            if (_changeDetector == null) return;

            foreach (var change in _changeDetector.DetectChanges(this))
            {
                switch (change)
                {
                    case nameof(NetworkedIsMainGeneratorOnline):
                    case nameof(NetworkedIsMainTransformerOnline):
                    case nameof(NetworkedIsSecondaryRegulatorOnline):
                        NotifyLocalGridChanged();
                        break;
                }
            }
        }

        private void Update()
        {
            if (Object != null && Object.IsValid) return;
            PollGridState();
        }

        private void PollGridState()
        {
            // 1. Kiểm tra GỐC CÂY: Máy cấp điện chính (FuelGenerator)
            bool isGenBroken = mainGenerator != null && mainGenerator.IsBroken;
            if (isGenBroken)
            {
                if (IsMainGeneratorOnline) IsMainGeneratorOnline = false;
            }
            else if (mainGenerator != null && mainGenerator.Object != null && mainGenerator.Object.IsValid)
            {
                bool running = mainGenerator.IsRunning;
                if (running != IsMainGeneratorOnline)
                {
                    IsMainGeneratorOnline = running;
                }
            }
            else
            {
                // Fallback nếu ở Hồi 2 trở đi mà không tìm thấy generator
                if (TaskManager.Instance != null && TaskManager.Instance.CurrentAct >= MatchAct.Act2_Labs)
                {
                    if (!IsMainGeneratorOnline) IsMainGeneratorOnline = true;
                }
            }

            // 2. Kiểm tra THÂN CÂY: 2 Máy biến áp (Transformers) - Cả 2 biến áp phải hoạt động
            bool transDone = false;
            if (mainTransformers != null && mainTransformers.Count > 0)
            {
                bool allDone = true;
                foreach (var t in mainTransformers)
                {
                    if (t == null) continue;
                    bool done = IsTaskDeviceRepaired(t);
                    if (!done) { allDone = false; break; }
                }
                transDone = allDone;
            }
            else if (mainTransformer != null)
            {
                transDone = IsTaskDeviceRepaired(mainTransformer);
            }
            else
            {
                // Fallback nếu không có biến áp trong scene
                transDone = true;
            }

            if (transDone != IsMainTransformerOnline)
            {
                IsMainTransformerOnline = transDone;
            }

            // 3. Kiểm tra điều áp thứ cấp (Cần cho Tech Room)
            if (secondaryRegulator != null && secondaryRegulator.gameObject.activeInHierarchy && secondaryRegulator.enabled)
            {
                bool regDone = IsTaskDeviceRepaired(secondaryRegulator);
                if (regDone != IsSecondaryRegulatorOnline)
                {
                    IsSecondaryRegulatorOnline = regDone;
                }
            }
            else
            {
                // Nếu không có máy điều áp thứ cấp riêng -> Đi theo biến áp chính
                if (IsMainTransformerOnline != IsSecondaryRegulatorOnline)
                {
                    IsSecondaryRegulatorOnline = IsMainTransformerOnline;
                }
            }
        }

        private bool IsTaskDeviceRepaired(GameTaskObject t)
        {
            if (t == null) return false;
            var genPuzzle = t.GetComponent<GeneratorPuzzleInteractable>();
            if (genPuzzle != null) return genPuzzle.IsRepaired;

            var circuitPuzzle = t.GetComponent<Outbreak.CircuitMinigame.SecondaryRegulatorCircuitInteractable>();
            if (circuitPuzzle != null) return circuitPuzzle.IsRepaired;

            return t.IsCompleted;
        }

        /// <summary>
        /// Tự động tìm các máy móc trên Scene nếu chưa được kéo vào Inspector
        /// </summary>
        public void AutoFindReferences()
        {
            if (mainGenerator == null)
            {
                mainGenerator = FindFirstObjectByType<FuelGeneratorInteractable>(FindObjectsInactive.Include);
            }

            if (mainTransformers == null) mainTransformers = new List<GameTaskObject>();
            mainTransformers.RemoveAll(t => t == null);

            var allTasks = FindObjectsByType<GameTaskObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            // Tìm biến áp / máy phát Hồi 1
            if (mainTransformers.Count == 0 && mainTransformer == null)
            {
                foreach (var t in allTasks)
                {
                    if (t == null) continue;
                    string n = (t.displayName + " " + t.gameObject.name).ToLower();
                    if (n.Contains("phát điện") || n.Contains("biến áp") || n.Contains("transformer"))
                    {
                        if (!n.Contains("số 3") && !n.Contains("điều áp") && !n.Contains("regulator"))
                        {
                            if (!mainTransformers.Contains(t)) mainTransformers.Add(t);
                        }
                    }
                }
                if (mainTransformers.Count > 0)
                {
                    mainTransformer = mainTransformers[0];
                }
            }
            else if (mainTransformer != null && !mainTransformers.Contains(mainTransformer))
            {
                mainTransformers.Add(mainTransformer);
            }

            // Tìm máy điều áp thứ cấp (Phòng Kỹ Thuật - Hồi 2)
            if (secondaryRegulator == null)
            {
                foreach (var t in allTasks)
                {
                    if (t == null || !t.gameObject.activeInHierarchy || !t.enabled) continue;
                    string n = (t.displayName + " " + t.gameObject.name).ToLower();
                    if (t.GetComponent<Outbreak.CircuitMinigame.SecondaryRegulatorCircuitInteractable>() != null || n.Contains("điều áp") || n.Contains("regulator"))
                    {
                        secondaryRegulator = t;
                        break;
                    }
                }
            }
        }

        /// <summary>
        /// Đánh giá lại toàn bộ lưới điện và thông báo cho các phòng
        /// </summary>
        public void EvaluateGrid()
        {
            NotifyLocalGridChanged();
        }

        private void NotifyLocalGridChanged()
        {
            bool mainPower = IsMainPowerOnline;
            bool secPower = IsTechRoomPowerAvailable;

            OnMainPowerChanged?.Invoke(mainPower);
            OnSecondaryPowerChanged?.Invoke(secPower);

            // Cập nhật đèn khu vực thông qua PowerZoneController tuân thủ điện tổng
            PowerZoneController.Instance?.SetPower(mainPower);

            // Cập nhật tất cả các phòng RoomPowerZone trong Scene
            RoomPowerZone.EvaluateAllRooms(mainPower, secPower);
        }

        /// <summary>
        /// Cho phép script bên ngoài báo cáo trạng thái biến áp hoặc máy phát
        /// </summary>
        public void SetTransformerRepaired(bool repaired)
        {
            if (mainTransformers != null && mainTransformers.Count > 1)
            {
                bool allDone = true;
                foreach (var t in mainTransformers)
                {
                    if (t == null) continue;
                    var genPuzzle = t.GetComponent<GeneratorPuzzleInteractable>();
                    bool done = (genPuzzle != null) ? genPuzzle.IsRepaired : t.IsCompleted;
                    if (!done) { allDone = false; break; }
                }
                IsMainTransformerOnline = allDone;
            }
            else
            {
                IsMainTransformerOnline = repaired;
            }
            Debug.Log($"[PowerGridManager] Biến áp chính: {(IsMainTransformerOnline ? "ĐÃ SỬA" : "CHƯA XONG")}. Lưới điện tổng: {(IsMainPowerOnline ? "ONLINE" : "OFFLINE")}");
        }

        public void SetSecondaryRegulatorRepaired(bool repaired)
        {
            IsSecondaryRegulatorOnline = repaired;
            Debug.Log($"[PowerGridManager] Máy điều áp thứ cấp: {(repaired ? "ĐÃ SỬA" : "HỎNG")}. Điện phòng kỹ thuật: {(IsTechRoomPowerAvailable ? "ONLINE" : "OFFLINE")}");
        }
    }
}
