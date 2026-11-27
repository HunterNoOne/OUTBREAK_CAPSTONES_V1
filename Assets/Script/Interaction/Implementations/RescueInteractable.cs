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
            promptMessage          = "Rescue teammate";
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

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;

            if (IsBeingRescued)
            {
                // 1. Nạn nhân không còn trong trạng thái cần cứu/hồi sinh
                if (_targetState == null || (!_targetState.IsIncapacitated && !_targetState.HasAnyCondition && _targetState.DamagePercentage <= 15f))
                {
                    IsBeingRescued = false;
                    _activeRescuer = default;
                    return;
                }

                // 2. Kiểm tra trạng thái người đi cứu
                PlayerController rescuer = FindPlayerByRef(_activeRescuer);
                if (rescuer == null || rescuer.Object == null || !rescuer.Object.IsValid)
                {
                    // Người cứu đã ngắt kết nối
                    IsBeingRescued = false;
                    _activeRescuer = default;
                    return;
                }

                PlayerState rescuerState = rescuer.GetComponent<PlayerState>();
                if (rescuerState != null && (rescuerState.IsIncapacitated || rescuerState.IsInfected))
                {
                    // Người cứu bị gục hoặc biến thành quái
                    IsBeingRescued = false;
                    _activeRescuer = default;
                    return;
                }

                // Người cứu đi quá xa khỏi nạn nhân
                float dist = Vector3.Distance(transform.position, rescuer.transform.position);
                if (dist > maxInteractionDistance + 1.2f)
                {
                    IsBeingRescued = false;
                    _activeRescuer = default;
                    return;
                }
            }
        }

        public override bool CanInteract(PlayerController interactor)
        {
            if (!base.CanInteract(interactor)) return false;
            if (_targetState == null || _targetState.Object == null || !_targetState.Object.IsValid) return false;

            // Không tự tương tác với chính mình
            if (interactor.gameObject == this.gameObject) return false;

            // Chỉ Survivor hoặc DCA Officer mới được cứu / tiêm thuốc giải
            PlayerState interactorState = interactor.GetComponent<PlayerState>();
            if (interactorState == null || (!interactorState.IsSurvivor && !interactorState.IsDCA)) return false;

            // Mục tiêu phải là đồng đội Survivor hoặc DCA (không cứu Infected)
            if (!_targetState.IsSurvivor && !_targetState.IsDCA) return false;

            // Chống nhiều người cùng giữ E: nếu đang có người khác giữ slot thì khóa
            if (IsBeingRescued && _activeRescuer != default && interactor.Object != null && _activeRescuer != interactor.Object.InputAuthority)
                return false;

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
        /// Dùng RpcSources.All: RescueInteractable nằm trên object của NẠN NHÂN,
        /// người đi cứu gọi RPC này từ client nên cần RpcSources.All để không bị Fusion chặn.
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

            // Lọc người xem: Không hiện prompt cho chính mình hoặc Infected
            if (player == null || player.gameObject == gameObject) return "";
            PlayerState viewerState = player.GetComponent<PlayerState>();
            if (viewerState == null || (!viewerState.IsSurvivor && !viewerState.IsDCA) || (!_targetState.IsSurvivor && !_targetState.IsDCA)) return "";

            // Nếu đang có người khác giữ slot cứu
            if (IsBeingRescued && _activeRescuer != default && player.Object != null && _activeRescuer != player.Object.InputAuthority)
            {
                return "Teammate is being revived...";
            }

            var inv = player.GetComponent<InventoryManager>();
            bool hasVaccine = HasVaccineItem(inv, out _);
            bool hasMedkit = inv != null && (inv.HasItem("item_medkit") || inv.HasItem("medkit") || inv.HasItem("Medkit"));

            if (_targetState.IsIncapacitated)
            {
                float timeLeft = _targetState.IncapacitationTimer;
                if (hasVaccine)
                {
                    return $"Hold [E] Inject Vaccine to revive ({timeLeft:F0}s) [Fast & Detox]";
                }
                else
                {
                    return $"Hold [E] Field first aid ({timeLeft:F0}s) [5s - No Detox]";
                }
            }

            if (_targetState.HasAnyCondition)
            {
                string diseaseName = _targetState.CurrentDisease == DiseaseType.None ? "debuff condition" : GetDiseaseVietnameseName(_targetState.CurrentDisease);
                if (hasVaccine)
                {
                    return $"Hold [E] Inject Vaccine to cure {diseaseName}";
                }
                else if (hasMedkit && _targetState.CurrentDisease == DiseaseType.Bleeding)
                {
                    return $"Hold [E] Use Medkit to stop bleeding (Heal 40% HP)";
                }
                else
                {
                    return $"Teammate suffering from {diseaseName} [Requires Vaccine]";
                }
            }

            if (_targetState.DamagePercentage > 15f)
            {
                int hpLost = Mathf.RoundToInt(_targetState.DamagePercentage);
                if (hasMedkit)
                {
                    return $"Hold [E] Use Medkit to bandage teammate (-{hpLost}% HP)";
                }
                else
                {
                    return $"Teammate injured (-{hpLost}% HP) [Requires Medkit]";
                }
            }

            return "";
        }

        private string GetDiseaseVietnameseName(DiseaseType disease)
        {
            return disease switch
            {
                DiseaseType.Weakness => "Weakness",
                DiseaseType.Paralysis => "Paralysis",
                DiseaseType.Bleeding => "Bleeding",
                DiseaseType.Frenzy => "Frenzy",
                _ => disease.ToString()
            };
        }

        public override void OnInteract(PlayerController interactor)
        {
            if (interactor == null) return;

            // Nếu đang đứng trên Host/StateAuthority: Thực thi trực tiếp
            if (HasStateAuthority)
            {
                ExecuteReviveOrCureInternal(interactor);
                if (interactor.Object != null && interactor.Object.IsValid)
                {
                    RPC_StopRescuing(interactor.Object.InputAuthority);
                }
            }
            else if (Object != null && Object.IsValid && Runner != null)
            {
                // Client gọi RPC lên Host để Host thực thi
                RPC_RequestReviveOrCure(interactor.Object.InputAuthority);
            }
            else
            {
                ExecuteReviveOrCureInternal(interactor);
            }
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestReviveOrCure(PlayerRef rescuerRef)
        {
            if (_targetState == null) return;

            PlayerController rescuerPlayer = FindPlayerByRef(rescuerRef);
            if (rescuerPlayer != null && CanInteract(rescuerPlayer))
            {
                ExecuteReviveOrCureInternal(rescuerPlayer);
            }
            RPC_StopRescuing(rescuerRef);
        }

        public void ExecuteReviveOrCureInternal(PlayerController rescuerPlayer)
        {
            if (_targetState == null || rescuerPlayer == null) return;

            PlayerRef rescuerRef = rescuerPlayer.Object != null && rescuerPlayer.Object.IsValid
                ? rescuerPlayer.Object.InputAuthority
                : PlayerRef.None;
            var rescuerInv = rescuerPlayer.GetComponent<InventoryManager>();
            bool hasVaccine = HasVaccineItem(rescuerInv, out string vId);
            bool hasMedkit = rescuerInv != null && (rescuerInv.HasItem("item_medkit") || rescuerInv.HasItem("medkit") || rescuerInv.HasItem("Medkit"));

            if (_targetState.IsIncapacitated)
            {
                if (hasVaccine)
                {
                    rescuerInv.RemoveItemById(vId, 1);
                    _targetState.Revive(percentToReduceOnVaccineRevive, rescuerRef);
                    Debug.Log($"<color=#00FF88>[RescueInteractable] {rescuerPlayer.name} đã dùng Vaccine ({vId}) cứu sống và giải độc cho {_targetState.name}!</color>");
                }
                else
                {
                    _targetState.Revive(percentToReduceOnBasicRevive, rescuerRef);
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
