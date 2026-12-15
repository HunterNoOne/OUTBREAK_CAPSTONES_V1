
using Fusion;
using UnityEngine;
using OUTBREAK.Core;

namespace OUTBREAK.Game
{
    public partial class PlayerState
    {
        public void ConvertIntoInfected(bool force = false)
        {
            if (IsInfected) return;
            if (!force && !IsIncapacitated) return; // Phòng race-condition: vừa được cứu đúng lúc timer hết giờ

            Debug.Log($"[PlayerState.Role] {Object.InputAuthority} ({CurrentRole}) biến đổi thành Infected!");

            // Khi người chơi vai Survivor hoặc DCA (kể cả Unassigned khi test trực tiếp scene) bị quái hạ gục và biến đổi thành Infected:
            // Rớt toàn bộ vật phẩm trong túi và tháo trang bị xuống đất để đồng đội có thể nhặt lại.
            if (CurrentRole != PlayerRole.Infected)
            {
                Outbreak.Inventory.PlayerDropUtility.DropAllCarriedItems(this);
            }

            Outbreak.Game.MatchStatsTracker.Instance?.RecordConversion(Object.InputAuthority, _lastAttacker);
            _lastAttacker = PlayerRef.None;

            // Cập nhật Registry trên Host (không networked)
            PlayerRoleRegistry.SetRole(Object.InputAuthority, PlayerRole.Infected);

            CurrentRole         = PlayerRole.Infected;
            IsRepairingMachine  = false;
            SurvivorRepairXRayOutline.SetShown(gameObject, false);
            IsIncapacitated     = false;
            IncapacitationTimer = 0f;
            CurrentDisease      = DiseaseType.None;
            DamagePercentage    = 0f;
            InfectedHealth      = InfectedMaxHealth;
            FrenzyMeter         = 0f;
            ClearAllTemporaryStatuses();
            ClearDiseaseExposure();
            _lastAppliedTierDisease = DiseaseType.None;
            _lastAppliedTierIndex = -1; // Reset tracker tầng bệnh — Infected không mắc bệnh

            // Xóa tất cả modifier (bệnh, buff cũ...)
            _stats?.ClearAllModifiers();
            float pointSum = 0f;
            int infectedCount = 0;
            foreach (PlayerState other in FindObjectsByType<PlayerState>(FindObjectsSortMode.None))
            {
                if (other == null || other == this || !other.IsInfected)
                    continue;
                pointSum += other.EvolutionPoints;
                infectedCount++;
            }
            BeginConvertedInfected(infectedCount > 0 ? pointSum / infectedCount : 0f, 0);

            // Thông báo toàn phòng để xử lý hiệu ứng
            RPC_OnConverted(Object.InputAuthority);
        }

        // ─────────────────────────────────────────────────────────────────
        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_OnConverted(PlayerRef convertedPlayer)
        {
            if (Object != null && Object.HasInputAuthority
                && OUTBREAK.DCA.DCATabletScreenController.IsTabletOpen
                && OUTBREAK.DCA.DCATabletScreenController.Instance != null)
            {
                OUTBREAK.DCA.DCATabletScreenController.Instance.CloseTablet();
            }
            Debug.Log($"[PlayerState.Role] {convertedPlayer} đã biến thành Infected!");
        }

        public void CureInfected()
        {
            if (!IsInfected) return;
            Debug.Log($"[PlayerState.Role] {Object.InputAuthority} ({CurrentRole}) được thanh lọc trở lại thành Survivor!");
            PlayerRoleRegistry.SetRole(Object.InputAuthority, PlayerRole.Survivor);
            CurrentRole = PlayerRole.Survivor;
            IsIncapacitated = false;
            IncapacitationTimer = 0f;
            CurrentDisease = DiseaseType.None;
            DamagePercentage = 0f;
            FrenzyMeter = 0f;
            ClearAllTemporaryStatuses();
            ClearDiseaseExposure();
            _stats?.ClearAllModifiers();
            RPC_OnCured(Object.InputAuthority);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_OnCured(PlayerRef curedPlayer)
        {
            Debug.Log($"[PlayerState.Role] {curedPlayer} đã được cứu chữa thành Survivor!");
        }
    }
}
