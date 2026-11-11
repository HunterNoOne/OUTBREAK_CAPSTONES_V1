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
        
        private ChangeDetector _changeDetector;
        private float _coughTimer = 0f;

        public override void Spawned()
        {
            _changeDetector = GetChangeDetector(ChangeDetector.Source.SimulationState);
            // Cập nhật UI lần đầu khi vừa spawn
            NotifyUI();
        }

        public override void Render()
        {
            foreach (var change in _changeDetector.DetectChanges(this))
            {
                if (change == nameof(ActiveStatuses))
                {
                    NotifyUI();
                }
            }

            // Hiệu ứng chóng mặt (Fever) cho người chơi local (InputAuthority)
            if (HasInputAuthority)
            {
                Camera mainCam = Camera.main;
                if (mainCam != null)
                {
                    PlayerCamera pCam = GetComponent<PlayerCamera>();
                    if (HasStatusId("fever"))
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

        private void NotifyUI()
        {
            if (OnActiveStatusesChanged == null) return;
            
            List<StatusData> currentList = new List<StatusData>();
            for (int i = 0; i < ActiveStatuses.Length; i++)
            {
                string sId = ActiveStatuses[i].ToString();
                if (!string.IsNullOrEmpty(sId))
                {
                    var data = allStatuses.Find(x => x.statusId == sId);
                    if (data != null) currentList.Add(data);
                }
            }
            OnActiveStatusesChanged.Invoke(currentList);
        }

        public bool HasStatusId(string partialId)
        {
            string lowerPartial = partialId.ToLower();
            for (int i = 0; i < ActiveStatuses.Length; i++)
            {
                string sId = ActiveStatuses[i].ToString();
                if (!string.IsNullOrEmpty(sId) && sId.ToLower().Contains(lowerPartial))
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
                string sId = ActiveStatuses[i].ToString();
                if (!string.IsNullOrEmpty(sId))
                {
                    var data = allStatuses.Find(x => x.statusId == sId);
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
            var data = allStatuses.Find(x => x.statusId == sId);
            if (data != null && data.sfxClip != null)
            {
                var audioSource = GetComponent<AudioSource>();
                if (audioSource == null)
                {
                    audioSource = gameObject.AddComponent<AudioSource>();
                    audioSource.spatialBlend = 1f; // Âm thanh 3D (để người khác nghe thấy từ xa)
                    audioSource.maxDistance = 20f;
                }
                audioSource.PlayOneShot(data.sfxClip);
            }
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;

            // Lấy component PlayerState có sẵn của bạn để trừ máu/hồi máu
            var playerState = GetComponent<OUTBREAK.Game.PlayerState>();
            if (playerState == null) return;

            for (int i = 0; i < ActiveStatuses.Length; i++)
            {
                string sId = ActiveStatuses[i].ToString();
                if (string.IsNullOrEmpty(sId)) continue;

                // Tìm data của status này
                var data = allStatuses.Find(x => x.statusId == sId);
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
                    string idLower = data.statusId.ToLower();

                    if (idLower.Contains("coughing"))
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
                    else if (idLower.Contains("adrenaline"))
                    {
                        // Hồi thể lực liên tục (Stamina) để người chơi có thể chạy không ngừng
                        var stamina = GetComponent<PlayerStamina>();
                        if (stamina != null)
                        {
                            stamina.RestoreStamina(25f * Runner.DeltaTime); // Hồi 25 stamina mỗi giây
                        }
                    }
                    else if (idLower.Contains("immunity"))
                    {
                        // Tăng đề kháng: Từ từ giảm % lây nhiễm/sát thương (Kháng vi-rút)
                        playerState.DamagePercentage = Mathf.Max(0, playerState.DamagePercentage - 1f * Runner.DeltaTime);
                        
                        // Cũng có thể ép thanh Kích Động (Frenzy) giảm xuống
                        playerState.FrenzyMeter = Mathf.Max(0, playerState.FrenzyMeter - 5f * Runner.DeltaTime);
                    }
                    else if (idLower.Contains("fever"))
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
