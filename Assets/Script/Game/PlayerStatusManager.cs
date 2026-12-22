using UnityEngine;
using Fusion;
using System.Collections.Generic;
using Outbreak.Game.Status;

namespace OUTBREAK.Game
{
    /// <summary>
    /// Lớp quản lý trạng thái, buff/debuff của người chơi
    /// </summary>
    public class PlayerStatusManager : NetworkBehaviour
    {
        // Danh sách các trạng thái đang có trên người
        [Networked, Capacity(16)]
        public NetworkArray<NetworkString<_32>> ActiveStatuses { get; }

        [Header("Status Database")]
        [Tooltip("Kéo thả tất cả các file StatusData bạn đã tạo vào đây để code có thể tra cứu")]
        public List<StatusData> allStatuses = new List<StatusData>();

        // Event để UI lắng nghe khi danh sách Buff/Debuff thay đổi
        public System.Action<List<StatusData>> OnActiveStatusesChanged;
        
        private static readonly NetworkString<_32> EmptyStatusId = default;

        private ChangeDetector _changeDetector;
        private float _coughTimer = 0f;
        private Camera _cachedMainCamera;
        private PlayerCamera _cachedPlayerCamera;
        private OUTBREAK.Game.PlayerState _cachedPlayerState;
        private PlayerStamina _cachedPlayerStamina;
        private AudioSource _cachedAudioSource;
        private bool _hasFever;
        private bool _hasCachedFever;
        private readonly Dictionary<string, StatusData> _statusLookup = new Dictionary<string, StatusData>();
        private int _statusLookupSourceCount = -1;
        private readonly List<StatusData> _notifyScratch = new List<StatusData>(8);

        private void Awake()
        {
            _cachedPlayerCamera = GetComponent<PlayerCamera>();
            _cachedPlayerState = GetComponent<OUTBREAK.Game.PlayerState>();
            _cachedPlayerStamina = GetComponent<PlayerStamina>();
            _cachedAudioSource = GetComponent<AudioSource>();
        }

        public override void Spawned()
        {
            _changeDetector = GetChangeDetector(ChangeDetector.Source.SimulationState);
            _hasFever = HasStatusId("fever");
            _hasCachedFever = true;
            // Cập nhật UI lần đầu khi vừa spawn
            NotifyUI();
        }

        public override void Render()
        {
            foreach (var change in _changeDetector.DetectChanges(this))
            {
                if (change == nameof(ActiveStatuses))
                {
                    _hasFever = HasStatusId("fever");
                    _hasCachedFever = true;
                    NotifyUI();
                }
            }

            // Hiệu ứng chóng mặt (Fever) cho người chơi local (InputAuthority)
            if (HasInputAuthority)
            {
                Camera mainCam = _cachedMainCamera != null && _cachedMainCamera.isActiveAndEnabled
                    ? _cachedMainCamera
                    : (_cachedMainCamera = Camera.main);
                if (mainCam != null)
                {
                    PlayerCamera pCam = _cachedPlayerCamera != null ? _cachedPlayerCamera : (_cachedPlayerCamera = GetComponent<PlayerCamera>());
                    if (!_hasCachedFever)
                    {
                        _hasFever = HasStatusId("fever");
                        _hasCachedFever = true;
                    }
                    if (_hasFever)
                    {
                        // Lắc nhẹ Camera (FOV hoặc Rotation) để tạo cảm giác chóng mặt
                        float wobbleFOV = Mathf.Sin(Time.time * 3f) * 2f;
                        if (pCam != null) pCam.AdditionalFOV = wobbleFOV;
                        else mainCam.fieldOfView = Mathf.Lerp(mainCam.fieldOfView, 60f + wobbleFOV, Time.deltaTime * 5f);
                    }
                    else
                    {
                        // Phục hồi lại bình thường
                        if (pCam != null) pCam.AdditionalFOV = 0f;
                        else if (mainCam.fieldOfView != 60f) mainCam.fieldOfView = Mathf.Lerp(mainCam.fieldOfView, 60f, Time.deltaTime * 5f);
                    }
                }
            }
        }

        private StatusData FindStatusData(string statusId)
        {
            if (string.IsNullOrEmpty(statusId) || allStatuses == null) return null;
            if (_statusLookupSourceCount != allStatuses.Count)
            {
                _statusLookup.Clear();
                for (int i = 0; i < allStatuses.Count; i++)
                {
                    var item = allStatuses[i];
                    if (item != null && !string.IsNullOrEmpty(item.statusId) && !_statusLookup.ContainsKey(item.statusId))
                        _statusLookup.Add(item.statusId, item);
                }
                _statusLookupSourceCount = allStatuses.Count;
            }
            return _statusLookup.TryGetValue(statusId, out var found) ? found : null;
        }

        private void NotifyUI()
        {
            if (OnActiveStatusesChanged == null) return;

            _notifyScratch.Clear();
            for (int i = 0; i < ActiveStatuses.Length; i++)
            {
                if (ActiveStatuses[i] == EmptyStatusId) continue;
                string sId = ActiveStatuses[i].ToString();
                if (!string.IsNullOrEmpty(sId))
                {
                    var data = FindStatusData(sId);
                    if (data != null) _notifyScratch.Add(data);
                }
            }
            OnActiveStatusesChanged.Invoke(_notifyScratch);
        }

        public bool HasStatusId(string partialId)
        {
            if (string.IsNullOrEmpty(partialId)) return false;
            for (int i = 0; i < ActiveStatuses.Length; i++)
            {
                if (ActiveStatuses[i] == EmptyStatusId) continue;
                string sId = ActiveStatuses[i].ToString();
                if (!string.IsNullOrEmpty(sId) && sId.IndexOf(partialId, System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        public void AddStatus(StatusData status)
        {
            if (!HasStateAuthority || status == null) return;
            
            // Logic thêm status vào NetworkArray
            for (int i = 0; i < ActiveStatuses.Length; i++)
            {
                if (ActiveStatuses[i] == status.statusId) return; // Đã có rồi
            }

            for (int i = 0; i < ActiveStatuses.Length; i++)
            {
                if (ActiveStatuses[i].ToString() == "")
                {
                    ActiveStatuses.Set(i, status.statusId);
                    Debug.Log($"[PlayerStatusManager] Bị dính trạng thái: {status.statusName}");
                    break;
                }
            }
        }

        public bool RemoveStatus(StatusData status)
        {
            if (!HasStateAuthority || status == null) return false;
            
            bool removed = false;
            for (int i = 0; i < ActiveStatuses.Length; i++)
            {
                if (ActiveStatuses[i] == status.statusId)
                {
                    ActiveStatuses.Set(i, "");
                    removed = true;
                    Debug.Log($"[PlayerStatusManager] Đã giải trừ trạng thái: {status.statusName}");
                    break;
                }
            }
            return removed;
        }

        public bool HasStatus(StatusData status)
        {
            if (status == null) return false;
            for (int i = 0; i < ActiveStatuses.Length; i++)
            {
                if (ActiveStatuses[i] == status.statusId) return true;
            }
            return false;
        }

        public void ClearNegativeStatuses()
        {
            if (!HasStateAuthority) return;
            for (int i = 0; i < ActiveStatuses.Length; i++)
            {
                if (ActiveStatuses[i] == EmptyStatusId) continue;
                string sId = ActiveStatuses[i].ToString();
                if (!string.IsNullOrEmpty(sId))
                {
                    var data = FindStatusData(sId);
                    if (data != null && data.type == StatusType.Debuff)
                    {
                        ActiveStatuses.Set(i, "");
                    }
                }
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        public void RPC_PlayStatusSound(NetworkString<_32> statusId)
        {
            string sId = statusId.ToString();
            var data = FindStatusData(sId);
            if (data != null && data.sfxClip != null)
            {
                if (_cachedAudioSource == null)
                    _cachedAudioSource = GetComponent<AudioSource>();
                if (_cachedAudioSource == null)
                {
                    _cachedAudioSource = gameObject.AddComponent<AudioSource>();
                    _cachedAudioSource.spatialBlend = 1f; // Âm thanh 3D (để người khác nghe thấy từ xa)
                    _cachedAudioSource.maxDistance = 20f;
                }
                _cachedAudioSource.PlayOneShot(data.sfxClip);
            }
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;

            // Lấy component PlayerState có sẵn của bạn để trừ máu/hồi máu
            var playerState = _cachedPlayerState != null ? _cachedPlayerState : (_cachedPlayerState = GetComponent<OUTBREAK.Game.PlayerState>());
            if (playerState == null) return;

            for (int i = 0; i < ActiveStatuses.Length; i++)
            {
                if (ActiveStatuses[i] == EmptyStatusId) continue;
                string sId = ActiveStatuses[i].ToString();
                if (string.IsNullOrEmpty(sId)) continue;

                // Tìm data của status này
                var data = FindStatusData(sId);
                if (data != null)
                {
                    // 1. Logic Tăng/Giảm Máu liên tục (Hoạt động dựa trên valuePerSecond)
                    if (data.valuePerSecond > 0)
                    {
                        if (data.type == StatusType.Debuff)
                        {
                            // Sốt, Chảy máu -> Tăng DamagePercentage (Trừ máu)
                            playerState.DamagePercentage += data.valuePerSecond * Runner.DeltaTime;
                        }
                        else if (data.type == StatusType.Buff)
                        {
                            // Hồi phục -> Giảm DamagePercentage (Hồi máu)
                            playerState.DamagePercentage = Mathf.Max(0, playerState.DamagePercentage - data.valuePerSecond * Runner.DeltaTime);
                        }
                    }

                    // 2. Logic đặc biệt hardcode cho 4 loại Status
                    if (data.statusId.IndexOf("coughing", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        _coughTimer -= Runner.DeltaTime;
                        if (_coughTimer <= 0)
                        {
                            // Random phát tiếng ho mỗi 5-10 giây
                            _coughTimer = UnityEngine.Random.Range(5f, 10f);
                            Debug.Log("[PlayerStatusManager] KHỤ KHỤ! (Nhân vật vừa phát ra tiếng ho, thu hút Zombie)");
                            
                            // Phát âm thanh tiếng ho cho tất cả mọi người cùng nghe
                            RPC_PlayStatusSound(data.statusId);
                            
                            // Tạo hiệu ứng tiếng ồn (Noise) nếu có
                            // var noiseHUD = FindFirstObjectByType<OUTBREAK.UI.InfectedNoiseHUD>();
                            // if (noiseHUD != null) noiseHUD.RegisterNoise(transform.position, 10f);
                        }
                    }
                    else if (data.statusId.IndexOf("adrenaline", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        // Hồi thể lực liên tục (Stamina) để người chơi có thể chạy không ngừng
                        var stamina = _cachedPlayerStamina != null ? _cachedPlayerStamina : (_cachedPlayerStamina = GetComponent<PlayerStamina>());
                        if (stamina != null)
                        {
                            stamina.RestoreStamina(25f * Runner.DeltaTime); // Hồi 25 stamina mỗi giây
                        }
                    }
                    else if (data.statusId.IndexOf("immunity", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        // Tăng đề kháng: Từ từ giảm % lây nhiễm/sát thương (Kháng vi-rút)
                        playerState.DamagePercentage = Mathf.Max(0, playerState.DamagePercentage - 1f * Runner.DeltaTime);
                        
                        // Cũng có thể ép thanh Kích Động (Frenzy) giảm xuống
                        playerState.FrenzyMeter = Mathf.Max(0, playerState.FrenzyMeter - 5f * Runner.DeltaTime);
                    }
                    else if (data.statusId.IndexOf("fever", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        // Bệnh sốt: Rút máu và tăng thanh Kích động (Frenzy)
                        // (Việc rút máu có thể đã chạy ở phần valuePerSecond phía trên, ở đây làm thêm hiệu ứng phụ)
                        playerState.FrenzyMeter = Mathf.Min(100f, playerState.FrenzyMeter + 2f * Runner.DeltaTime);
                    }

                    
                    // TODO: Logic Đếm ngược thời gian hết hạn của Status (duration) sẽ được xử lý thêm ở đây
                }
            }
        }
    }
}
