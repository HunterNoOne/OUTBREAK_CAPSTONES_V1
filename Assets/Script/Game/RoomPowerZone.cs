using System.Collections.Generic;
using Fusion;
using UnityEngine;
using Outbreak.WireTask;
using Outbreak.PasswordDoor;
using OUTBREAK.DCA;

namespace Outbreak.Game
{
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
        [SerializeField] private BioAutoDoorController roomDoor;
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

        [Networked] public NetworkBool NetworkedIsRoomPowered { get; set; } = false;
        [Networked] public NetworkBool NetworkedEBox1Fixed { get; set; }
        [Networked] public NetworkBool NetworkedEBox2Fixed { get; set; }
        [Networked] public NetworkBool NetworkedIsPasswordUnlocked { get; set; }

        private bool _localIsRoomPowered = false;
        private bool _localIsPasswordUnlocked = false;
        private float[] _originalIntensities;
        private Color[] _originalColors;
        private float _flickerOffset;
        private bool _initialDoorStateApplied;
        private bool _randomizingEBoxStates;
        private bool _isEvaluatingPower;
        private bool _isUnlockingRoomDoors;
        private ChangeDetector _changeDetector;

        private bool IsNetworkObjectValid => Object != null && Object.IsValid;

        public bool IsPasswordUnlocked
        {
            get => IsNetworkObjectValid ? (bool)NetworkedIsPasswordUnlocked : _localIsPasswordUnlocked;
            set
            {
                _localIsPasswordUnlocked = value;
                if (IsNetworkObjectValid && HasStateAuthority)
                {
                    NetworkedIsPasswordUnlocked = value;
                }
            }
        }

        public string RoomID => roomID;
        public string RoomDisplayName => roomDisplayName;
        public List<Light> RoomLights => roomLights;
        public List<BioAutoDoorController> RoomDoors => roomDoors;
        public BioAutoDoorController RoomDoor => roomDoor;
        public DoorPasswordBoard PasswordBoard => passwordBoard;
        public bool HasEBoxes => eBox1 != null || eBox2 != null || (additionalEBoxes != null && additionalEBoxes.Count > 0);
        public bool RequiresSecondaryRegulator => requiresSecondaryRegulator;
        public EBoxInteraction EBox1 => eBox1;
        public EBoxInteraction EBox2 => eBox2;
        public List<EBoxInteraction> AdditionalEBoxes => additionalEBoxes;

        public bool IsAnyEBoxFixed
        {
            get
            {
                if (!HasEBoxes) return true;

                bool box1Fixed = IsEBoxOperational(eBox1) || (IsNetworkObjectValid && (bool)NetworkedEBox1Fixed);
                bool box2Fixed = IsEBoxOperational(eBox2) || (IsNetworkObjectValid && (bool)NetworkedEBox2Fixed);
                if (box1Fixed || box2Fixed) return true;

                if (additionalEBoxes != null)
                {
                    for (int i = 0; i < additionalEBoxes.Count; i++)
                    {
                        if (IsEBoxOperational(additionalEBoxes[i]))
                            return true;
                    }
                }

                return false;
            }
        }

        public bool IsRoomPowered
        {
            get => IsNetworkObjectValid ? (bool)NetworkedIsRoomPowered : _localIsRoomPowered;
            private set
            {
                _localIsRoomPowered = value;
                if (IsNetworkObjectValid && HasStateAuthority)
                {
                    NetworkedIsRoomPowered = value;
                }
            }
        }

        private static bool IsEBoxOperational(EBoxInteraction box)
        {
            if (box == null) return false;
            if (box.IsFixed) return true;
            if (box.IsSabotaged) return false;
            GameTaskObject taskObj = box.GetComponent<GameTaskObject>();
            return taskObj != null && taskObj.IsCompleted;
        }

        private bool IsAuthoritativeContext()
        {
            if (IsNetworkObjectValid)
                return HasStateAuthority;
            if (TaskManager.Instance != null && TaskManager.Instance.Object != null && TaskManager.Instance.Object.IsValid)
                return TaskManager.Instance.HasStateAuthority;
            if (PowerGridManager.Instance != null && PowerGridManager.Instance.Object != null && PowerGridManager.Instance.Object.IsValid)
                return PowerGridManager.Instance.HasStateAuthority;
            return true;
        }

        private void Awake()
        {
            if (!AllRooms.Contains(this))
            {
                AllRooms.Add(this);
                RegistryVersion++;
            }

            _flickerOffset = Random.Range(0f, 100f);

            ResolvePasswordBoardReference();
            BindPasswordBoardToRoomDoors();
            CacheLightSettings();
            SubscribeEBoxEvents();
            EvaluatePowerFromGrid();
        }

        private void Start()
        {
            if (!IsNetworkObjectValid && IsAuthoritativeContext())
            {
                if (randomizeEBoxesOnStart && eBox1 != null && eBox2 != null)
                {
                    RandomizeEBoxStates();
                }
            }

            EvaluatePowerFromGrid();
            if (IsAuthoritativeContext() && !IsRoomPowered)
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

        private void ResolvePasswordBoardReference()
        {
            if (passwordBoard != null) return;

            passwordBoard = GetComponentInChildren<DoorPasswordBoard>();
            if (passwordBoard == null && roomDoor != null)
            {
                passwordBoard = roomDoor.GetComponentInChildren<DoorPasswordBoard>();
            }
        }

        private void BindPasswordBoardToRoomDoors()
        {
            if (passwordBoard == null || roomDoors == null) return;

            foreach (var door in roomDoors)
            {
                if (door != null && door.PasswordBoard == null)
                {
                    door.SetPasswordBoard(passwordBoard);
                }
            }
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

            if (IsNetworkObjectValid)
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

        public void EvaluatePowerFromGrid()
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

        public static void EvaluateAllRoomsFromGrid()
        {
            if (PowerGridManager.Instance != null)
            {
                EvaluateAllRooms(PowerGridManager.Instance.IsMainPowerOnline, PowerGridManager.Instance.IsTechRoomPowerAvailable);
            }
            else
            {
                EvaluateAllRooms(true, true);
            }
        }

        public bool ComputeCurrentPowerState()
        {
            bool mainPower = PowerGridManager.Instance == null || PowerGridManager.Instance.IsMainPowerOnline;
            bool techPower = PowerGridManager.Instance == null || PowerGridManager.Instance.IsTechRoomPowerAvailable;
            return ComputeCurrentPowerState(mainPower, techPower);
        }

        public bool ComputeCurrentPowerState(bool mainPowerOnline, bool techRoomPowerAvailable)
        {
            if (PowerGridManager.Instance != null)
            {
                mainPowerOnline = PowerGridManager.Instance.IsMainPowerOnline;
                techRoomPowerAvailable = PowerGridManager.Instance.IsTechRoomPowerAvailable;
            }

            bool secondaryPower = techRoomPowerAvailable;
            if (PowerGridManager.Instance == null || PowerGridManager.Instance.SecondaryRegulator == null)
            {
                secondaryPower = mainPowerOnline;
            }

            bool sourceAvailable = requiresSecondaryRegulator ? secondaryPower : mainPowerOnline;
            return sourceAvailable && IsAnyEBoxFixed;
        }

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
                        EvaluatePowerFromGrid();
                        break;
                    case nameof(NetworkedEBox2Fixed):
                        if (eBox2 != null && eBox2.IsFixed != (bool)NetworkedEBox2Fixed)
                        {
                            eBox2.SetFixedState(NetworkedEBox2Fixed);
                            eBox2.SetSabotaged(!(bool)NetworkedEBox2Fixed);
                        }
                        EvaluatePowerFromGrid();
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

        public void RandomizeEBoxStates()
        {
            if (eBox1 == null || eBox2 == null) return;

            int roll = Random.Range(0, 100);
            bool fixed1 = roll >= 20 && roll < 40;
            bool fixed2 = roll < 20;

            if (IsNetworkObjectValid && HasStateAuthority)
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

            if (TaskManager.Instance != null)
            {
                TaskManager.Instance.SyncEBoxOperationalState(eBox1, fixed1);
                TaskManager.Instance.SyncEBoxOperationalState(eBox2, fixed2);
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
            if (!IsNetworkObjectValid || HasStateAuthority)
            {
                if (ComputeCurrentPowerState() != IsRoomPowered)
                {
                    EvaluatePowerFromGrid();
                }
            }

            if (!IsRoomPowered && roomLights != null && roomLights.Count > 0)
            {
                UpdateUnpoweredLights();
            }
        }

        public void EvaluatePower(bool mainPowerOnline, bool techRoomPowerAvailable)
        {
            if (_isEvaluatingPower) return;

            _isEvaluatingPower = true;
            try
            {
                bool newPowerState = ComputeCurrentPowerState(mainPowerOnline, techRoomPowerAvailable);

                if (!_initialDoorStateApplied && IsNetworkObjectValid && HasStateAuthority)
                {
                    _initialDoorStateApplied = true;
                    if (!newPowerState)
                    {
                        InitializeRoomDoorsClosed();
                    }
                }

                bool stateChanged = newPowerState != IsRoomPowered;
                IsRoomPowered = newPowerState;

                ApplyEffects(IsRoomPowered);

                if (stateChanged)
                {
                    Debug.Log($"[RoomPowerZone:{roomDisplayName}] Điện phòng: {(IsRoomPowered ? "<color=#00FFA3>CÓ ĐIỆN</color>" : "<color=#FF5555>MẤT ĐIỆN</color>")}");
                }
            }
            finally
            {
                _isEvaluatingPower = false;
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
            ApplyLightsState(powered);

            if (roomDoors != null)
            {
                foreach (var door in roomDoors)
                {
                    if (door != null) door.SetPowerState(powered);
                }
            }
            if (roomDoor != null && (roomDoors == null || !roomDoors.Contains(roomDoor)))
            {
                roomDoor.SetPowerState(powered);
            }

            if (passwordBoard != null)
            {
                passwordBoard.SetPowered(powered);
            }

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

        public void UnlockAndOpenAllRoomDoors()
        {
            if (_isUnlockingRoomDoors) return;

            _isUnlockingRoomDoors = true;
            try
            {
                EvaluatePowerFromGrid();
                if (!IsRoomPowered)
                {
                    Debug.LogWarning($"[RoomPowerZone:{roomDisplayName}] Phòng chưa có điện, không thể mở khóa các cửa!");
                    return;
                }

                IsPasswordUnlocked = true;

                if (IsNetworkObjectValid)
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
            finally
            {
                _isUnlockingRoomDoors = false;
            }
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_RequestUnlockAndOpenAllDoors()
        {
            EvaluatePowerFromGrid();
            if (!IsRoomPowered) return;
            NetworkedIsPasswordUnlocked = true;
            ExecuteUnlockAndOpenAllDoors();
        }

        private void ExecuteUnlockAndOpenAllDoors()
        {
            _localIsPasswordUnlocked = true;

            if (roomDoors != null)
            {
                foreach (var door in roomDoors)
                {
                    if (door != null)
                    {
                        door.ForceUnlockAndOpen();
                    }
                }
            }

            if (roomDoor != null && (roomDoors == null || !roomDoors.Contains(roomDoor)))
            {
                roomDoor.ForceUnlockAndOpen();
            }

            Debug.Log($"<color=#00FFA3>[RoomPowerZone:{roomDisplayName}] ĐÃ MỞ ĐỒNG LOẠT TẤT CẢ CỬA THUỘC PHÒNG ({roomDoors?.Count ?? 0} cửa)!</color>");
        }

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
