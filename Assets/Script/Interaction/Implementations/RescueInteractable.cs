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

            return true;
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
            // Gọi RPC lên StateAuthority (Host) để thực hiện Revive
            RPC_RequestRevive(interactor.Object.InputAuthority);
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_RequestRevive(PlayerRef rescuer)
        {
            if (_targetState == null || !_targetState.IsIncapacitated) return;

            Debug.Log($"[RescueInteractable] Player {rescuer} đang cứu {Object.InputAuthority}!");
            _targetState.Revive(percentToReduceOnRevive);
        }
    }
}
