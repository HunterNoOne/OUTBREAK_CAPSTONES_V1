using System.Collections.Generic;
using Fusion;
using UnityEngine;
using Outbreak.WireTask;
using Outbreak.PasswordDoor;
using OUTBREAK.DCA;

namespace Outbreak.Game
{
    /// <summary>
    /// Quản lý trạng thái điện độc lập cho từng căn phòng:
    /// - 2 E-Box độc lập (chỉ cần 1 trong 2 hoạt động là phòng có điện).
    /// - Cửa tự động (BioAutoDoorController) & Bảng mật khẩu (DoorPasswordBoard).
    /// - Thiết bị làm task trong phòng (labEquipment).
    /// - Đèn chọn được (roomLights): Tự cấu hình danh sách đèn riêng của phòng, hiệu ứng khi mất điện (TurnOff / Flicker / EmergencyRed).
    /// </summary>
    public class RoomPowerZone : NetworkBehaviour
    {
        public static List<RoomPowerZone> AllRooms { get; private set; } = new List<RoomPowerZone>();
        public static int RegistryVersion { get; private set; }

        [Header("Room Identity")]
        [SerializeField] private string roomID = "ColdStorage";
        [SerializeField] private string roomDisplayName = "Phòng Đông Lạnh";

        [Header("Power Requirements")]
        [Tooltip("Nếu bật, phòng này yêu cầu CẢ máy biến áp chính LẪN máy điều áp thứ cấp (Phòng Kỹ Thuật)")]
        [SerializeField] private bool requiresSecondaryRegulator = false;

        [Header("E-Box Pair (2 E-Box Chống Camp)")]
        [Tooltip("Hộp điện E-Box 1 trong phòng")]
        [SerializeField] private EBoxInteraction eBox1;
        [Tooltip("Hộp điện E-Box 2 trong phòng")]
        [SerializeField] private EBoxInteraction eBox2;
        [Tooltip("Các hộp điện E-Box bổ sung trong phòng (ví dụ: phòng có E-Box (4), E-Box (5)...). Chỉ cần 1 trong các E-Box này hoạt động là phòng có điện.")]
        [SerializeField] private List<EBoxInteraction> additionalEBoxes = new List<EBoxInteraction>();
        [Tooltip("Nếu phòng có 2 E-Box: tự động ngẫu nhiên hộp bị hỏng khi bắt đầu ván (Hộp 1, Hộp 2 hoặc cả hai)")]
        [SerializeField] private bool randomizeEBoxesOnStart = true;

        [Header("Room Doors & Security (Hỗ trợ 1 hoặc nhiều cửa)")]
        [Tooltip("Danh sách tất cả các cửa tự động thuộc căn phòng này")]
        [SerializeField] private List<BioAutoDoorController> roomDoors = new List<BioAutoDoorController>();
        [SerializeField] private BioAutoDoorController roomDoor; // Legacy fallback nếu chỉ gán 1 cửa
        [SerializeField] private DoorPasswordBoard passwordBoard;

        [Header("Lab / Task Equipment")]
        [Tooltip("Thiết bị hoặc máy làm task trong phòng (sẽ bị tắt khi mất điện)")]
        [SerializeField] private GameObject labEquipment;

        [Header("💡 Đèn Chọn Được (Configurable Room Lights)")]
        [Tooltip("Danh sách các bóng đèn riêng của phòng này (kéo thả hoặc dùng nút trong Inspector)")]
        [SerializeField] private List<Light> roomLights = new List<Light>();

        public enum OutageEffect { TurnOff, Flicker, EmergencyRed }
        [Tooltip("Hiệu ứng đèn khi phòng này bị mất điện")]
        [SerializeField] private OutageEffect whenUnpowered = OutageEffect.Flicker;
        [SerializeField] private Color emergencyColor = new Color(1f, 0.15f, 0.15f);
        [SerializeField] private float flickerSpeed = 12f;

        // ── Networked State ────────────────────────────────────────────────────────
        [Networked] public NetworkBool NetworkedIsRoomPowered { get; set; } = false;
        [Networked] public NetworkBool NetworkedEBox1Fixed { get; set; }
        [Networked] public NetworkBool NetworkedEBox2Fixed { get; set; }
        [Networked] public NetworkBool NetworkedIsPasswordUnlocked { get; set; }
        private bool _localIsRoomPowered = false;
        private bool _localIsPasswordUnlocked = false;

        public bool IsPasswordUnlocked
        {
            get => (Object != null && Object.IsValid) ? (bool)NetworkedIsPasswordUnlocked : _localIsPasswordUnlocked;
            set
            {
                if (Object != null && Object.IsValid && HasStateAuthority)
                    NetworkedIsPasswordUnlocked = value;
                else
                    _localIsPasswordUnlocked = value;
            }
        }

        private float[] _originalIntensities;
        private Color[] _originalColors;
        private float _flickerOffset;
        private bool _initialDoorStateApplied;
        private bool _randomizingEBoxStates;

        public string RoomID => roomID;
        public string RoomDisplayName => roomDisplayName;
        public List<Light> RoomLights => roomLights;
        public List<BioAutoDoorController> RoomDoors => roomDoors;
        public BioAutoDoorController RoomDoor => roomDoor;
        public DoorPasswordBoard PasswordBoard => passwordBoard;
        public bool HasEBoxes => (eBox1 != null || eBox2 != null);
        public bool RequiresSecondaryRegulator => requiresSecondaryRegulator;
        public EBoxInteraction EBox1 => eBox1;
        public EBoxInteraction EBox2 => eBox2;
        public List<EBoxInteraction> AdditionalEBoxes => additionalEBoxes;
        public bool IsAnyEBoxFixed
        {
            get
            {
                if (eBox1 == null && eBox2 == null && (additionalEBoxes == null || additionalEBoxes.Count == 0)) return true;
                bool b1 = (eBox1 != null && (eBox1.IsFixed || (eBox1.GetComponent<GameTaskObject>()?.IsCompleted ?? false)))
                       || (Object != null && Object.IsValid && (bool)NetworkedEBox1Fixed);
                bool b2 = (eBox2 != null && (eBox2.IsFixed || (eBox2.GetComponent<GameTaskObject>()?.IsCompleted ?? false)))
                       || (Object != null && Object.IsValid && (bool)NetworkedEBox2Fixed);
                if (b1 || b2) return true;

                if (additionalEBoxes != null)
                {
                    foreach (var eb in additionalEBoxes)
                    {
                        if (eb != null && (eb.IsFixed || (eb.GetComponent<GameTaskObject>()?.IsCompleted ?? false)))
                            return true;
                    }
                }
                return false;
            }
        }

        public bool IsRoomPowered
        {
            get => (Object != null && Object.IsValid) ? (bool)NetworkedIsRoomPowered : _localIsRoomPowered;
            private set
            {
                if (Object != null && Object.IsValid && HasStateAuthority)
                    NetworkedIsRoomPowered = value;
                else
                    _localIsRoomPowered = value;
            }
        }

        private void Awake()
        {
            if (!AllRooms.Contains(this))
            {
                AllRooms.Add(this);
                RegistryVersion++;
            }

            _flickerOffset = Random.Range(0f, 100f);

            // Tự động tìm passwordBoard nếu chưa gán
            if (passwordBoard == null)
            {
                passwordBoard = GetComponentInChildren<DoorPasswordBoard>();
                if (passwordBoard == null && roomDoor != null)
                {
                    passwordBoard = roomDoor.GetComponentInChildren<DoorPasswordBoard>();
                }
            }

            // Đồng bộ passwordBoard cho tất cả các cửa thuộc phòng
            if (passwordBoard != null && roomDoors != null)
            {
                foreach (var d in roomDoors)
                {
                    if (d != null && d.PasswordBoard == null)
                    {
                        d.SetPasswordBoard(passwordBoard);
                    }
                }
            }

            // Lưu trữ cường độ và màu sắc gốc của đèn phòng
            CacheLightSettings();

            // Đăng ký sự kiện từ 2 E-Box
            SubscribeEBoxEvents();

            // Đánh giá trạng thái điện ngay khi khởi tạo scene
            EvaluatePowerFromGrid();
        }

        private void Start()
        {
            if (Object == null || !Object.IsValid)
            {
                if (randomizeEBoxesOnStart && eBox1 != null && eBox2 != null)
                {
                    RandomizeEBoxStates();
                }
            }
            EvaluatePowerFromGrid();
            if ((Object == null || !Object.IsValid || HasStateAuthority) && !IsRoomPowered)
            {
                InitializeRoomDoorsClosed();
            }
        }

        private void OnDestroy()
        {
            if (AllRooms.Remove(this))
            {
                RegistryVersion++;
            }
            UnsubscribeEBoxEvents();
        }

        private void OnValidate()
        {
            RegistryVersion++;
        }

        public static void NotifyZoneConfigurationChanged()
        {
            RegistryVersion++;
        }

        public void CacheLightSettings()
        {
            if (roomLights == null) return;
            roomLights.RemoveAll(l => l == null);

            _originalIntensities = new float[roomLights.Count];
            _originalColors = new Color[roomLights.Count];

            for (int i = 0; i < roomLights.Count; i++)
            {
                if (roomLights[i] != null)
                {
                    _originalIntensities[i] = roomLights[i].intensity;
                    _originalColors[i] = roomLights[i].color;
                }
            }
        }

        private void SubscribeEBoxEvents()
        {
            if (eBox1 != null) eBox1.OnEBoxFixedStateChanged += HandleEBoxStateChanged;
            if (eBox2 != null) eBox2.OnEBoxFixedStateChanged += HandleEBoxStateChanged;
            if (additionalEBoxes != null)
            {
                foreach (var eb in additionalEBoxes)
                {
                    if (eb != null) eb.OnEBoxFixedStateChanged += HandleEBoxStateChanged;
                }
            }
        }

        private void UnsubscribeEBoxEvents()
        {
            if (eBox1 != null) eBox1.OnEBoxFixedStateChanged -= HandleEBoxStateChanged;
            if (eBox2 != null) eBox2.OnEBoxFixedStateChanged -= HandleEBoxStateChanged;
            if (additionalEBoxes != null)
            {
                foreach (var eb in additionalEBoxes)
                {
                    if (eb != null) eb.OnEBoxFixedStateChanged -= HandleEBoxStateChanged;
                }
            }
        }

        private void HandleEBoxStateChanged(EBoxInteraction box, bool isFixed)
        {
            int boxIndex = (box == eBox1) ? 1 : (box == eBox2 ? 2 : 0);

            if (Object != null && Object.IsValid)
            {
                if (HasStateAuthority)
                {
                    if (boxIndex == 1) NetworkedEBox1Fixed = isFixed;
                    else if (boxIndex == 2) NetworkedEBox2Fixed = isFixed;

                    if (_randomizingEBoxStates) return;

                    EvaluatePowerFromGrid();
                }
                else
                {
                    if (_randomizingEBoxStates) return;

                    RPC_NotifyEBoxStateChanged(boxIndex, isFixed);
                }
            }
            else
            {
                if (_randomizingEBoxStates) return;

                EvaluatePowerFromGrid();
            }
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_NotifyEBoxStateChanged(int boxIndex, bool isFixed)
        {
            if (boxIndex == 1)
            {
                NetworkedEBox1Fixed = isFixed;
                if (eBox1 != null) eBox1.SetFixedState(isFixed);
            }
            else if (boxIndex == 2)
            {
                NetworkedEBox2Fixed = isFixed;
                if (eBox2 != null) eBox2.SetFixedState(isFixed);
            }

            EvaluatePowerFromGrid();
        }

        private void EvaluatePowerFromGrid()
        {
            if (PowerGridManager.Instance != null)
            {
                EvaluatePower(PowerGridManager.Instance.IsMainPowerOnline, PowerGridManager.Instance.IsTechRoomPowerAvailable);
            }
            else
            {
                EvaluatePower(true, true);
            }
        }

        private ChangeDetector _changeDetector;

        public override void Spawned()
        {
            _changeDetector = GetChangeDetector(ChangeDetector.Source.SimulationState);

            if (HasStateAuthority)
            {
                if (randomizeEBoxesOnStart && eBox1 != null && eBox2 != null)
                {
                    RandomizeEBoxStates();
                }
                else
                {
                    if (eBox1 != null) NetworkedEBox1Fixed = eBox1.IsFixed;
                    if (eBox2 != null) NetworkedEBox2Fixed = eBox2.IsFixed;
                }
            }
            else
            {
                if (eBox1 != null)
                {
                    eBox1.SetFixedState((bool)NetworkedEBox1Fixed);
                    eBox1.SetSabotaged(!(bool)NetworkedEBox1Fixed);
                }
                if (eBox2 != null)
                {
                    eBox2.SetFixedState((bool)NetworkedEBox2Fixed);
                    eBox2.SetSabotaged(!(bool)NetworkedEBox2Fixed);
                }
            }

            EvaluatePowerFromGrid();
            if (HasStateAuthority)
            {
                _initialDoorStateApplied = true;
                if (!IsRoomPowered)
                {
                    InitializeRoomDoorsClosed();
                }
            }
        }

        public override void Render()
        {
            if (_changeDetector == null) return;

            foreach (var change in _changeDetector.DetectChanges(this))
            {
                switch (change)
                {
                    case nameof(NetworkedIsRoomPowered):
                        ApplyEffects(IsRoomPowered);
                        break;
                    case nameof(NetworkedEBox1Fixed):
                        if (eBox1 != null && eBox1.IsFixed != (bool)NetworkedEBox1Fixed)
                        {
                            eBox1.SetFixedState(NetworkedEBox1Fixed);
                            eBox1.SetSabotaged(!(bool)NetworkedEBox1Fixed);
                        }
                        break;
                    case nameof(NetworkedEBox2Fixed):
                        if (eBox2 != null && eBox2.IsFixed != (bool)NetworkedEBox2Fixed)
                        {
                            eBox2.SetFixedState(NetworkedEBox2Fixed);
                            eBox2.SetSabotaged(!(bool)NetworkedEBox2Fixed);
                        }
                        break;
                    case nameof(NetworkedIsPasswordUnlocked):
                        if ((bool)NetworkedIsPasswordUnlocked && !_localIsPasswordUnlocked)
                        {
                            ExecuteUnlockAndOpenAllDoors();
                        }
                        break;
                }
            }
        }

        /// <summary>
        /// Ngẫu nhiên hóa trạng thái hỏng của 2 E-Box khi bắt đầu ván/Hồi:
        /// - 20%: E-Box 1 hỏng, E-Box 2 sống
        /// - 20%: E-Box 1 sống, E-Box 2 hỏng
        /// - 60%: Cả 2 E-Box đều hỏng
        /// </summary>
        public void RandomizeEBoxStates()
        {
            if (eBox1 == null || eBox2 == null) return;

            int roll = Random.Range(0, 100);
            bool fixed1 = roll >= 20 && roll < 40;
            bool fixed2 = roll < 20;

            if (Object != null && Object.IsValid && HasStateAuthority)
            {
                NetworkedEBox1Fixed = fixed1;
                NetworkedEBox2Fixed = fixed2;
            }

            _randomizingEBoxStates = true;
            try
            {
                if (eBox1 != null)
                {
                    eBox1.SetFixedState(fixed1);
                    eBox1.SetSabotaged(!fixed1);
                }
                if (eBox2 != null)
                {
                    eBox2.SetFixedState(fixed2);
                    eBox2.SetSabotaged(!fixed2);
                }
            }
            finally
            {
                _randomizingEBoxStates = false;
            }

            string outcomeName = roll < 20
                ? "E-Box 1 HỎNG, E-Box 2 SỐNG (20%)"
                : roll < 40
                    ? "E-Box 1 SỐNG, E-Box 2 HỎNG (20%)"
                    : "CẢ 2 E-BOX ĐỀU HỎNG (60%)";
            Debug.Log($"<color=#FFD700>[RoomPowerZone:{roomDisplayName}] Random E-Box: {outcomeName}</color>");

            EvaluatePowerFromGrid();
        }

        private void Update()
        {
            // Hiệu ứng đèn khi mất điện
            if (!IsRoomPowered && roomLights != null && roomLights.Count > 0)
            {
                UpdateUnpoweredLights();
            }
        }

        /// <summary>
        /// Đánh giá lại trạng thái có điện của phòng này
        /// </summary>
        public void EvaluatePower(bool mainPowerOnline, bool techRoomPowerAvailable)
        {
            // Trong Hồi 2 trở đi, nguồn điện chính kế thừa từ Hồi 1 đã hoàn thành
            if (TaskManager.Instance != null && TaskManager.Instance.CurrentAct >= MatchAct.Act2_Labs)
            {
                mainPowerOnline = true;
                if (PowerGridManager.Instance == null || PowerGridManager.Instance.SecondaryRegulator == null || !PowerGridManager.Instance.SecondaryRegulator.gameObject.activeInHierarchy)
                {
                    techRoomPowerAvailable = true;
                }
            }

            bool secPower = techRoomPowerAvailable;
            // Nếu không cấu hình máy điều áp thứ cấp riêng trong Scene thì điện thứ cấp có sẵn khi nguồn chính có
            if (PowerGridManager.Instance == null || PowerGridManager.Instance.SecondaryRegulator == null)
            {
                secPower = mainPowerOnline;
            }

            // Nguồn cấp cho phòng: Nếu phòng yêu cầu máy biến áp/điều áp thứ cấp (Tech Room) thì cần secPower, ngược lại chỉ cần mainPower
            bool sourceAvailable = requiresSecondaryRegulator ? secPower : mainPowerOnline;

            // Kiểm tra 2 E-Box: Nếu chưa gán E-Box nào thì fallback theo nguồn cấp
            bool eBoxGood = IsAnyEBoxFixed;

            bool newPowerState = sourceAvailable && eBoxGood;
            if (!_initialDoorStateApplied && Object != null && Object.IsValid && HasStateAuthority)
            {
                _initialDoorStateApplied = true;
                if (!newPowerState)
                {
                    InitializeRoomDoorsClosed();
                }
            }

            bool stateChanged = (newPowerState != IsRoomPowered);
            IsRoomPowered = newPowerState;

            ApplyEffects(IsRoomPowered);

            if (stateChanged)
            {
                Debug.Log($"[RoomPowerZone:{roomDisplayName}] Điện phòng: {(IsRoomPowered ? "<color=#00FFA3>CÓ ĐIỆN</color>" : "<color=#FF5555>MẤT ĐIỆN</color>")}");
            }
        }

        private void InitializeRoomDoorsClosed()
        {
            if ((roomDoors == null || roomDoors.Count == 0) && roomDoor == null) return;

            if (roomDoors != null)
            {
                foreach (var door in roomDoors)
                {
                    if (door != null) door.InitializeClosedState();
                }
            }

            if (roomDoor != null && (roomDoors == null || !roomDoors.Contains(roomDoor)))
            {
                roomDoor.InitializeClosedState();
            }
        }

        private void ApplyEffects(bool powered)
        {
            // 1. Áp dụng lên đèn phòng
            ApplyLightsState(powered);

            // 2. Áp dụng lên các cửa phòng (hỗ trợ nhiều cửa)
            if (roomDoors != null)
            {
                foreach (var d in roomDoors)
                {
                    if (d != null) d.SetPowerState(powered);
                }
            }
            if (roomDoor != null && (roomDoors == null || !roomDoors.Contains(roomDoor)))
            {
                roomDoor.SetPowerState(powered);
            }

            // 3. Áp dụng lên bảng mật khẩu
            if (passwordBoard != null)
            {
                passwordBoard.SetPowered(powered);
            }

            // 4. Áp dụng lên máy móc trong phòng
            if (labEquipment != null)
            {
                labEquipment.SetActive(powered);
            }
        }

        private void ApplyLightsState(bool powered)
        {
            if (roomLights == null || _originalIntensities == null || _originalColors == null) return;

            if (powered)
            {
                // Khôi phục đèn sáng bình thường
                for (int i = 0; i < roomLights.Count; i++)
                {
                    if (roomLights[i] != null && i < _originalIntensities.Length)
                    {
                        roomLights[i].enabled = true;
                        roomLights[i].intensity = _originalIntensities[i];
                        roomLights[i].color = _originalColors[i];
                    }
                }
            }
            else
            {
                if (whenUnpowered == OutageEffect.TurnOff)
                {
                    for (int i = 0; i < roomLights.Count; i++)
                    {
                        if (roomLights[i] != null) roomLights[i].intensity = 0f;
                    }
                }
            }
        }

        private void UpdateUnpoweredLights()
        {
            if (_originalIntensities == null) return;

            switch (whenUnpowered)
            {
                case OutageEffect.Flicker:
                    float noise = Mathf.PerlinNoise(Time.time * flickerSpeed, _flickerOffset);
                    for (int i = 0; i < roomLights.Count; i++)
                    {
                        if (roomLights[i] != null && i < _originalIntensities.Length)
                        {
                            roomLights[i].intensity = _originalIntensities[i] * Mathf.Lerp(0.05f, 0.6f, noise);
                        }
                    }
                    break;

                case OutageEffect.EmergencyRed:
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 4f);
                    for (int i = 0; i < roomLights.Count; i++)
                    {
                        if (roomLights[i] != null && i < _originalIntensities.Length)
                        {
                            roomLights[i].color = emergencyColor;
                            roomLights[i].intensity = Mathf.Lerp(0.2f, _originalIntensities[i] * 0.7f, pulse);
                        }
                    }
                    break;
            }
        }

        /// <summary>
        /// Mở đồng loạt tất cả các cánh cửa thuộc phòng này khi mật khẩu được xác thực chính xác
        /// </summary>
        public void UnlockAndOpenAllRoomDoors()
        {
            if (!IsRoomPowered)
            {
                Debug.LogWarning($"[RoomPowerZone:{roomDisplayName}] Phòng chưa có điện, không thể mở khóa các cửa!");
                return;
            }

            IsPasswordUnlocked = true;

            if (Object != null && Object.IsValid)
            {
                if (HasStateAuthority)
                {
                    ExecuteUnlockAndOpenAllDoors();
                }
                else
                {
                    RPC_RequestUnlockAndOpenAllDoors();
                }
            }
            else
            {
                ExecuteUnlockAndOpenAllDoors();
            }
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_RequestUnlockAndOpenAllDoors()
        {
            if (!IsRoomPowered) return;
            NetworkedIsPasswordUnlocked = true;
            ExecuteUnlockAndOpenAllDoors();
        }

        private void ExecuteUnlockAndOpenAllDoors()
        {
            _localIsPasswordUnlocked = true;

            if (roomDoors != null)
            {
                foreach (var d in roomDoors)
                {
                    if (d != null)
                    {
                        d.ForceUnlockAndOpen();
                    }
                }
            }

            if (roomDoor != null && (roomDoors == null || !roomDoors.Contains(roomDoor)))
            {
                roomDoor.ForceUnlockAndOpen();
            }

            Debug.Log($"<color=#00FFA3>[RoomPowerZone:{roomDisplayName}] ĐÃ MỞ ĐỒNG LOẠT TẤT CẢ CỬA THUỘC PHÒNG ({roomDoors?.Count ?? 0} cửa)!</color>");
        }

        /// <summary>
        /// Duyệt và cập nhật cho tất cả các phòng
        /// </summary>
        public static void EvaluateAllRooms(bool mainPower, bool techPower)
        {
            for (int i = AllRooms.Count - 1; i >= 0; i--)
            {
                if (AllRooms[i] == null)
                {
                    AllRooms.RemoveAt(i);
                    RegistryVersion++;
                    continue;
                }
                AllRooms[i].EvaluatePower(mainPower, techPower);
            }
        }
    }
}
