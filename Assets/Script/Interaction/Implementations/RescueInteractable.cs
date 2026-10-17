using Fusion;
using UnityEngine;
using Outbreak.Interaction;
using OUTBREAK.Game;
using Outbreak.Inventory;

namespace Outbreak.Interaction.Implementations
{
    /// <summary>
    /// Được gắn vào Player prefab.
    /// Cho phép Survivor khác giữ phím E để:
    /// 1. Tiêm Vaccine hồi sinh đồng đội đang Gục ngã (Incapacitated) [Nhanh & Giải độc sạch].
    /// 2. Sơ cứu dã ngoại khi đồng đội Gục ngã nhưng không có Vaccine [Chậm hơn].
    /// 3. Tiêm Vaccine giải độc cho đồng đội bị lây nhiễm (Weakness, Paralysis, Bleeding...).
    /// </summary>
    public class RescueInteractable : NetworkInteractableObject
    {
        [Header("Rescue & Vaccine Settings")]
        [SerializeField] private float percentToReduceOnVaccineRevive = 70f;
        [SerializeField] private float percentToReduceOnBasicRevive   = 30f;
        [SerializeField] private float percentToReduceOnCure          = 25f;

        [SerializeField] private float vaccineReviveHoldDuration      = 2.0f;
        [SerializeField] private float basicReviveHoldDuration        = 5.0f;
        [SerializeField] private float cureHoldDuration               = 1.5f;

        [Networked] public NetworkBool IsBeingRescued { get; set; }
        [Networked] private PlayerRef _activeRescuer { get; set; }

        private PlayerState _targetState;

        private void Awake()
        {
            interactionType        = InteractType.Hold;
            holdDuration           = 2.0f;
            promptMessage          = "Cứu đồng đội";
            maxInteractionDistance = 2.8f;

            _targetState = GetComponent<PlayerState>();
        }

        public override float HoldDuration
        {
            get
            {
                var localPlayer = GetLocalPlayerController();
                var inv = localPlayer != null ? localPlayer.GetComponent<InventoryManager>() : null;
                bool hasVaccine = HasVaccineItem(inv, out _);

                if (_targetState != null && _targetState.Object != null && _targetState.Object.IsValid && _targetState.IsIncapacitated)
                {
                    return hasVaccine ? vaccineReviveHoldDuration : basicReviveHoldDuration;
                }
                return cureHoldDuration;
            }
        }

        private PlayerController GetLocalPlayerController()
        {
            if (Runner == null) return null;
            var localObj = Runner.GetPlayerObject(Runner.LocalPlayer);
            if (localObj != null) return localObj.GetComponent<PlayerController>();

            foreach (var p in FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
            {
                if (p.HasInputAuthority) return p;
            }
            return null;
        }

        public override bool CanInteract(PlayerController interactor)
        {
            if (!base.CanInteract(interactor)) return false;
            if (_targetState == null || _targetState.Object == null || !_targetState.Object.IsValid) return false;

            // Không tự tương tác với chính mình
            if (interactor.gameObject == this.gameObject) return false;

            // Chỉ Survivor mới được cứu / tiêm thuốc giải
            PlayerState interactorState = interactor.GetComponent<PlayerState>();
            if (interactorState == null || !interactorState.IsSurvivor) return false;

            // Mục tiêu phải là đồng đội Survivor (không cứu Infected/DCA)
            if (!_targetState.IsSurvivor) return false;

            // Mục tiêu phải đang Gục ngã HOẶC đang bị Bệnh
            bool isDown = _targetState.IsIncapacitated;
            bool isSick = _targetState.HasAnyCondition;
            bool isInjured = _targetState.DamagePercentage > 15f;

            // Nếu đang gục ngã: luôn tương tác được (có Vaccine thì tiêm nhanh, không có thì sơ cứu dã ngoại)
            if (isDown) return true;

            var inv = interactor.GetComponent<InventoryManager>();
            if (inv == null) return false;

            bool hasVaccine = HasVaccineItem(inv, out _);
            bool hasMedkit = inv.HasItem("item_medkit") || inv.HasItem("medkit") || inv.HasItem("Medkit");

            // Nếu đang bị bệnh (chưa gục): có Vaccine chữa được
            if (isSick && hasVaccine) return true;

            // Nếu bị thương / chảy máu: có Medkit băng bó được
            if (isInjured && hasMedkit) return true;

            return false;
        }

        /// <summary>
        /// Rescuer bắt đầu giữ E — khóa slot để không ai khác nhảy vào cứu cùng lúc.
        /// Dùng RpcSources.All (không phải InputAuthority): RescueInteractable nằm trên object
        /// của NẠN NHÂN, còn người gọi RPC này là người ĐI CỨU — họ không có InputAuthority trên
        /// object của nạn nhân nên RpcSources.InputAuthority sẽ bị Fusion chặn âm thầm (đây chính
        /// là lỗi cũ từng gặp ở RPC_RequestRevive, xem OnInteract() bên dưới).
        /// </summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_StartRescuing(PlayerRef rescuer)
        {
            if (_targetState == null || !_targetState.IsIncapacitated) return;
            if (IsBeingRescued && _activeRescuer != rescuer) return; // đã có người khác giữ slot

            IsBeingRescued = true;
            _activeRescuer = rescuer;
        }

        /// <summary>Rescuer nhả phím / bị huỷ giữa chừng — mở lại slot cho người khác.</summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_StopRescuing(PlayerRef rescuer)
        {
            if (_activeRescuer != rescuer) return; // không phải người đang giữ slot, bỏ qua

            IsBeingRescued = false;
            _activeRescuer = default;
        }

        public override string GetInteractionPrompt(PlayerController player)
        {
            if (_targetState == null || _targetState.Object == null || !_targetState.Object.IsValid) return "";

            // Detector vẫn hiện prompt "khoá" khi CanInteract = false → phải tự lọc người xem ở đây,
            // nếu không Infected lại gần Survivor bị thương/bị bệnh sẽ thấy gợi ý điều trị.
            if (player == null || player.gameObject == gameObject) return "";
            PlayerState viewerState = player.GetComponent<PlayerState>();
            if (viewerState == null || !viewerState.IsSurvivor || !_targetState.IsSurvivor) return "";

            var inv = player.GetComponent<InventoryManager>();
            bool hasVaccine = HasVaccineItem(inv, out _);
            bool hasMedkit = inv != null && (inv.HasItem("item_medkit") || inv.HasItem("medkit") || inv.HasItem("Medkit"));

            if (_targetState.IsIncapacitated)
            {
                float timeLeft = _targetState.IncapacitationTimer;
                if (hasVaccine)
                {
                    return $"Giữ [E] Tiêm Vaccine cứu sống ({timeLeft:F0}s) [Nhanh & Giải độc]";
                }
                else
                {
                    return $"Giữ [E] Sơ cứu dã ngoại ({timeLeft:F0}s) [Cần 5s - Không giải độc]";
                }
            }

            if (_targetState.HasAnyCondition)
            {
                string diseaseName = _targetState.CurrentDisease == DiseaseType.None ? "trạng thái bất lợi" : GetDiseaseVietnameseName(_targetState.CurrentDisease);
                if (hasVaccine)
                {
                    return $"Giữ [E] Tiêm Vaccine giải độc {diseaseName}";
                }
                else if (hasMedkit && _targetState.CurrentDisease == DiseaseType.Bleeding)
                {
                    return $"Giữ [E] Dùng Medkit băng bó cầm máu (Hồi 40% HP)";
                }
                else
                {
                    return $"Đồng đội đang chịu {diseaseName} [Cần Vaccine để chữa]";
                }
            }

            if (_targetState.DamagePercentage > 15f)
            {
                int hpLost = Mathf.RoundToInt(_targetState.DamagePercentage);
                if (hasMedkit)
                {
                    return $"Giữ [E] Dùng Medkit băng bó đồng đội (-{hpLost}% HP)";
                }
                else
                {
                    return $"Đồng đội bị thương (-{hpLost}% HP) [Cần Medkit]";
                }
            }

            return "";
        }

        private string GetDiseaseVietnameseName(DiseaseType disease)
        {
            return disease switch
            {
                DiseaseType.Weakness => "Suy Yếu",
                DiseaseType.Paralysis => "Tê Liệt",
                DiseaseType.Bleeding => "Chảy Máu",
                DiseaseType.Frenzy => "Cuồng Nộ",
                _ => disease.ToString()
            };
        }

        public override void OnInteract(PlayerController interactor)
        {
            if (interactor == null) return;
            if (Object != null && Object.IsValid && Runner != null)
            {
                RPC_RequestReviveOrCure(interactor.Object.InputAuthority);
            }
            else
            {
                ExecuteReviveOrCureInternal(interactor);
            }
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_RequestReviveOrCure(PlayerRef rescuerRef)
        {
            if (_targetState == null) return;

            PlayerController rescuerPlayer = FindPlayerByRef(rescuerRef);
            if (rescuerPlayer != null)
            {
                ExecuteReviveOrCureInternal(rescuerPlayer);
            }
        }

        public void ExecuteReviveOrCureInternal(PlayerController rescuerPlayer)
        {
            if (_targetState == null || rescuerPlayer == null) return;

            var rescuerInv = rescuerPlayer.GetComponent<InventoryManager>();
            bool hasVaccine = HasVaccineItem(rescuerInv, out string vId);
            bool hasMedkit = rescuerInv != null && (rescuerInv.HasItem("item_medkit") || rescuerInv.HasItem("medkit") || rescuerInv.HasItem("Medkit"));

            if (_targetState.IsIncapacitated)
            {
                if (hasVaccine)
                {
                    rescuerInv.RemoveItemById(vId, 1);
                    _targetState.Revive(percentToReduceOnVaccineRevive);
                    Debug.Log($"<color=#00FF88>[RescueInteractable] {rescuerPlayer.name} đã dùng Vaccine ({vId}) cứu sống và giải độc cho {_targetState.name}!</color>");
                }
                else
                {
                    _targetState.Revive(percentToReduceOnBasicRevive);
                    Debug.Log($"<color=#FFAA00>[RescueInteractable] {rescuerPlayer.name} sơ cứu thô sơ cho {_targetState.name} (không có Vaccine)!</color>");
                }
            }
            else if (_targetState.HasAnyCondition && hasVaccine)
            {
                rescuerInv.RemoveItemById(vId, 1);
                _targetState.CureDisease(percentToReduceOnCure);
                Debug.Log($"<color=#00FF88>[RescueInteractable] {rescuerPlayer.name} đã tiêm Vaccine ({vId}) giải độc cho {_targetState.name}!</color>");
            }
            else if (_targetState.DamagePercentage > 15f && hasMedkit)
            {
                string mId = rescuerInv.HasItem("item_medkit") ? "item_medkit" : "Medkit";
                rescuerInv.RemoveItemById(mId, 1);
                _targetState.HealWithMedkit(40f);
                Debug.Log($"<color=#00FF88>[RescueInteractable] {rescuerPlayer.name} đã dùng Medkit băng bó cho {_targetState.name}!</color>");
            }
        }

        private PlayerController FindPlayerByRef(PlayerRef pRef)
        {
            if (Runner == null) return null;
            var obj = Runner.GetPlayerObject(pRef);
            if (obj != null) return obj.GetComponent<PlayerController>();

            foreach (var p in FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
            {
                if (p.Object != null && p.Object.InputAuthority == pRef)
                    return p;
            }
            return null;
        }

        private bool HasVaccineItem(InventoryManager inv, out string vId)
        {
            vId = null;
            if (inv == null) return false;
            string[] candidates = { "item_vaccine", "item_vaccine_fever", "item_vaccine_ultra", "vaccine", "Vaccine" };
            foreach (var c in candidates)
            {
                if (inv.HasItem(c))
                {
                    vId = c;
                    return true;
                }
            }
            return false;
        }
    }
}
