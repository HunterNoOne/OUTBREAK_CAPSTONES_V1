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
        [Networked] public NetworkBool NetworkedIsRoomPowered { get; set; } = true;
        [Networked] public NetworkBool NetworkedEBox1Fixed { get; set; }
        [Networked] public NetworkBool NetworkedEBox2Fixed { get; set; }
        private bool _localIsRoomPowered = true;

        private float[] _originalIntensities;
        private Color[] _originalColors;
        private float _flickerOffset;

        public string RoomID => roomID;
        public string RoomDisplayName => roomDisplayName;
        public List<Light> RoomLights => roomLights;
        public List<BioAutoDoorController> RoomDoors => roomDoors;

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
            }

            _flickerOffset = Random.Range(0f, 100f);

            // Lưu trữ cường độ và màu sắc gốc của đèn phòng
            CacheLightSettings();

            // Đăng ký sự kiện từ 2 E-Box
            SubscribeEBoxEvents();
        }

        private void OnDestroy()
        {
            AllRooms.Remove(this);
            UnsubscribeEBoxEvents();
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
        }

        private void UnsubscribeEBoxEvents()
        {
            if (eBox1 != null) eBox1.OnEBoxFixedStateChanged -= HandleEBoxStateChanged;
            if (eBox2 != null) eBox2.OnEBoxFixedStateChanged -= HandleEBoxStateChanged;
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

                    EvaluatePowerFromGrid();
                }
                else
                {
                    RPC_NotifyEBoxStateChanged(boxIndex, isFixed);
                }
            }
            else
            {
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
                if (eBox1 != null) NetworkedEBox1Fixed = eBox1.IsFixed;
                if (eBox2 != null) NetworkedEBox2Fixed = eBox2.IsFixed;
            }
            else
            {
                if (eBox1 != null && (bool)NetworkedEBox1Fixed) eBox1.SetFixedState(true);
                if (eBox2 != null && (bool)NetworkedEBox2Fixed) eBox2.SetFixedState(true);
            }

            EvaluatePowerFromGrid();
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
                            eBox1.SetFixedState(NetworkedEBox1Fixed);
                        break;
                    case nameof(NetworkedEBox2Fixed):
                        if (eBox2 != null && eBox2.IsFixed != (bool)NetworkedEBox2Fixed)
                            eBox2.SetFixedState(NetworkedEBox2Fixed);
                        break;
                }
            }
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
            bool sourceAvailable = requiresSecondaryRegulator ? techRoomPowerAvailable : mainPowerOnline;

            // Kiểm tra 2 E-Box: Nếu chưa gán E-Box nào thì fallback theo nguồn cấp
            bool eBoxGood = true;
            if (eBox1 != null || eBox2 != null)
            {
                bool b1 = (eBox1 != null && eBox1.IsFixed) || (Object != null && Object.IsValid && (bool)NetworkedEBox1Fixed);
                bool b2 = (eBox2 != null && eBox2.IsFixed) || (Object != null && Object.IsValid && (bool)NetworkedEBox2Fixed);
                eBoxGood = b1 || b2; // Chỉ cần 1 trong 2 E-Box hoạt động tốt
            }

            bool newPowerState = sourceAvailable && eBoxGood;
            bool stateChanged = (newPowerState != IsRoomPowered);
            IsRoomPowered = newPowerState;

            ApplyEffects(IsRoomPowered);

            if (stateChanged)
            {
                Debug.Log($"[RoomPowerZone:{roomDisplayName}] Điện phòng: {(IsRoomPowered ? "<color=#00FFA3>CÓ ĐIỆN</color>" : "<color=#FF5555>MẤT ĐIỆN</color>")}");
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
        /// Duyệt và cập nhật cho tất cả các phòng
        /// </summary>
        public static void EvaluateAllRooms(bool mainPower, bool techPower)
        {
            for (int i = AllRooms.Count - 1; i >= 0; i--)
            {
                if (AllRooms[i] == null)
                {
                    AllRooms.RemoveAt(i);
                    continue;
                }
                AllRooms[i].EvaluatePower(mainPower, techPower);
            }
        }
    }
}
