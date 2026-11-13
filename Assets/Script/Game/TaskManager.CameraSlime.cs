using Fusion;
using UnityEngine;
using OUTBREAK.Game;

namespace Outbreak.Game
{
    public partial class TaskManager
    {
        private const float CameraSlimeCooldownSeconds = 60f;
        private const float CameraSlimeImpactSeconds = 0.8f;

        [Networked] private int SlimedCameraMask { get; set; }
        [Networked] private TickTimer CameraSlimeCooldown { get; set; }
        [Networked] private TickTimer CameraSlimeImpact { get; set; }
        [Networked] private int PendingSlimeCamera { get; set; }

        public bool IsCameraSlimed(int index)
        {
            return Object != null && Object.IsValid && index >= 0 && index < 31
                && (SlimedCameraMask & (1 << index)) != 0;
        }

        public float CameraSlimeCooldownRemaining => Object != null && Object.IsValid && Runner != null
            ? CameraSlimeCooldown.RemainingTime(Runner) ?? 0f : 0f;

        public void RequestCameraSlime(int index, NetworkObject actor)
        {
            if (Object == null || !Object.IsValid || actor == null || !actor.IsValid) return;
            RPC_RequestCameraSlime(index, actor.Id);
        }

        public void RequestCameraClean(int index, NetworkObject actor)
        {
            if (Object == null || !Object.IsValid || actor == null || !actor.IsValid) return;
            RPC_RequestCameraClean(index, actor.Id);
        }

        private void TickCameraSlimeFixedUpdate()
        {
            if (!HasStateAuthority || !CameraSlimeImpact.IsRunning || !CameraSlimeImpact.Expired(Runner))
                return;

            SlimedCameraMask |= 1 << PendingSlimeCamera;
            CameraSlimeImpact = default;
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestCameraSlime(int index, NetworkId actorId, RpcInfo info = default)
        {
            if (!TryGetCameraActor(index, actorId, info, out NetworkObject actor, out PlayerState state,
                    out SecurityCameraPoint cameraPoint)) return;
            if (!state.IsInfected || state.IsIncapacitated || IsActorStunned(actor) || IsCameraSlimed(index)
                || CameraSlimeImpact.IsRunning || !CameraSlimeCooldown.ExpiredOrNotRunning(Runner)) return;
            // Chỉ camera đang chiếu lên TV sảnh và chưa hỏng
            if (!SecurityCameraManager.CanBeSlimed(index)) return;

            PendingSlimeCamera = index;
            CameraSlimeImpact = TickTimer.CreateFromSeconds(Runner, CameraSlimeImpactSeconds);
            CameraSlimeCooldown = TickTimer.CreateFromSeconds(Runner, CameraSlimeCooldownSeconds);
            RPC_PlayCameraSlimeThrow(actor.Id, index);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestCameraClean(int index, NetworkId actorId, RpcInfo info = default)
        {
            if (!TryGetCameraActor(index, actorId, info, out NetworkObject actor, out PlayerState state, out _)) return;
            if (!Outbreak.CameraRepairTask.CameraRepairInteraction.CanCleanSlime(state)
                || state.IsIncapacitated || IsActorStunned(actor) || !IsCameraSlimed(index)) return;
            SlimedCameraMask &= ~(1 << index);
        }

        private bool TryGetCameraActor(int index, NetworkId actorId, RpcInfo info,
            out NetworkObject actor, out PlayerState state, out SecurityCameraPoint cameraPoint)
        {
            actor = null;
            state = null;
            cameraPoint = SecurityCameraManager.Instance != null
                ? SecurityCameraManager.Instance.GetCameraPoint(index) : null;
            Transform physicalCamera = SecurityCameraManager.PhysicalCameraForIndex(index);
            if (!HasStateAuthority || cameraPoint == null || Runner == null
                || physicalCamera == null
                || !Runner.TryFindObject(actorId, out actor) || actor == null || !actor.IsValid)
                return false;
            if (actor.InputAuthority != info.Source && !(info.Source == PlayerRef.None && Runner.IsServer))
                return false;
            state = actor.GetComponent<PlayerState>();
            return state != null && state.IsNetworkReady
                && Outbreak.CameraRepairTask.CameraRepairInteraction.IsWithinSlimeRange(
                    actor.transform.position, physicalCamera);
        }

        private static bool IsActorStunned(NetworkObject actor)
        {
            PlayerController player = actor.GetComponent<PlayerController>();
            if (player != null) return player.IsStunned;
            Outbreak.Infected.InfectedController infected = actor.GetComponent<Outbreak.Infected.InfectedController>();
            return infected != null && infected.IsStunned;
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_PlayCameraSlimeThrow(NetworkId actorId, int index)
        {
            if (Runner == null || !Runner.TryFindObject(actorId, out NetworkObject actor)) return;
            if (SecurityCameraManager.Instance == null) return;
            actor.GetComponent<Outbreak.Infected.InfectedSabotage>()
                ?.PlayCameraSlimeThrow(SecurityCameraManager.SlimeImpactPoint(index));
        }
    }
}
