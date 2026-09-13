using Fusion;
using UnityEngine;
using Outbreak.Interaction;
using OUTBREAK.Game;

namespace Outbreak.Interaction.Implementations
{
    /// <summary>
    /// Được gắn vào Player prefab.
    /// Cho phép Survivor khác giữ phím E để cứu người đang bị Gục ngã.
    /// </summary>
    public class RescueInteractable : NetworkInteractableObject
    {
        [Header("Rescue Settings")]
        [SerializeField] private float percentToReduceOnRevive = 50f;

        /// <summary>Có người đang giữ E cứu hay không — chặn 1 người thứ 2 tham gia cứu cùng lúc.</summary>
        [Networked] public NetworkBool IsBeingRescued { get; private set; }
        [Networked] private PlayerRef _activeRescuer { get; set; }

        private PlayerState _targetState;

        private void Awake()
        {
            // Mặc định là Hold, cần giữ 3 giây để cứu
            interactionType  = InteractType.Hold;
            holdDuration     = 3f;
            promptMessage    = "Cứu đồng đội";
            maxInteractionDistance = 2.5f;

            _targetState = GetComponent<PlayerState>();
        }

        private void OnEnable()
        {
            if (_targetState != null)
                _targetState.OnIncapacitatedChanged += HandleTargetIncapacitatedChanged;
        }

        private void OnDisable()
        {
            if (_targetState != null)
                _targetState.OnIncapacitatedChanged -= HandleTargetIncapacitatedChanged;
        }

        /// <summary>
        /// Tự mở khóa slot cứu bất cứ khi nào nạn nhân hết trạng thái gục — dù là được cứu
        /// thành công, biến đổi thành Infected, hay do người cứu rớt mạng giữa chừng không kịp
        /// gọi RPC_StopRescuing. Tránh trường hợp IsBeingRescued bị kẹt true vĩnh viễn.
        /// </summary>
        private void HandleTargetIncapacitatedChanged(bool isIncapacitated)
        {
            if (isIncapacitated) return;
            if (!HasStateAuthority) return;

            IsBeingRescued = false;
            _activeRescuer = default;
        }

  
        public override bool CanInteract(PlayerController interactor)
        {
            if (!base.CanInteract(interactor)) return false;
            if (_targetState == null) return false;
            if (!_targetState.IsIncapacitated) return false;

            // Không tự cứu mình
            if (interactor.gameObject == this.gameObject) return false;

            // Chỉ Survivor mới được cứu (DCA và Infected không cứu)
            PlayerState interactorState = interactor.GetComponent<PlayerState>();
            if (interactorState == null) return false;
            if (!interactorState.IsSurvivor) return false;

            // Đã có người khác đang cứu → chặn người thứ 2 tham gia (tránh double-rescue)
            PlayerRef interactorRef = interactor.Object != null ? interactor.Object.InputAuthority : default;
            if (IsBeingRescued && _activeRescuer != interactorRef) return false;

            return true;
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
            if (_targetState != null && _targetState.IsIncapacitated)
            {
                float timeLeft = _targetState.IncapacitationTimer;
                return $"Giữ [E] Cứu đồng đội ({timeLeft:F0}s còn lại)";
            }
            return "";
        }

        public override void OnInteract(PlayerController interactor)
        {
            // OnInteract() chỉ được gọi từ PlayerInteractionDetector.RPC_TriggerInteractNetwork,
            // và RPC đó đã chạy trên StateAuthority (Host) rồi → sửa state trực tiếp ở đây,
            // không cần thêm 1 lớp RPC nữa (RPC lồng RPC yêu cầu InputAuthority của người bị gục
            // trong khi caller thực tế là Host, nên trước đây Revive() không bao giờ thật sự chạy).
            if (_targetState == null || !_targetState.IsIncapacitated) return;

            PlayerRef rescuer = interactor != null && interactor.Object != null
                ? interactor.Object.InputAuthority
                : default;

            Debug.Log($"[RescueInteractable] Player {rescuer} đang cứu {Object.InputAuthority}!");
            _targetState.Revive(percentToReduceOnRevive);
        }
    }
}
