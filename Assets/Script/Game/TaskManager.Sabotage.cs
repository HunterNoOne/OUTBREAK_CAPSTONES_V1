using System.Collections.Generic;
using Fusion;
using UnityEngine;
using OUTBREAK.Game;
using Outbreak.WireTask;

namespace Outbreak.Game
{
    /// <summary>
    /// Quản lý phân hệ Phá hoại E-Box (Infected Sabotage) & Đấu dây điện cứu hộ (Wire Task).
    /// Tách biệt từ TaskManager theo nguyên lý Single Responsibility Principle (SRP).
    /// </summary>
    public partial class TaskManager
    {
        public const float EBoxCutCooldown = 60f;
        public const float EBoxCutExp = 15f;

        private readonly HashSet<int> _boxesBeingWired = new HashSet<int>();
        private readonly HashSet<int> _sabotagedBoxes = new HashSet<int>();
        private readonly Dictionary<int, float> _eboxCutReadyAt = new Dictionary<int, float>();

        // ── Wire Session Synchronization ───────────────────────────────────

        public void NotifyWireSession(GameTaskObject task, bool open)
        {
            int idx = SortedTaskIndex(task);
            if (idx < 0) return;
            if (Object == null || !Object.IsValid)
            {
                SetBoxBeingWorked(idx, open);
                return;
            }

            RPC_SetWireSession(idx, open);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_SetWireSession(int taskIndex, NetworkBool open, RpcInfo info = default)
        {
            if (TaskAtSortedIndex(taskIndex) == null) return;
            if (open && !IsSurvivorNearBox(taskIndex, info)) return;
            SetBoxBeingWorked(taskIndex, open);
            RPC_BroadcastWireSession(taskIndex, open);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_BroadcastWireSession(int taskIndex, NetworkBool open)
        {
            TaskAtSortedIndex(taskIndex)?.GetComponent<EBoxInteraction>()?.SetBeingWorked(open);
        }

        // ── Infected Sabotage (E-Box Cut) ───────────────────────────────────

        public void RequestEBoxCut(GameTaskObject task, NetworkObject actor)
        {
            if (task == null || actor == null || !actor.IsValid) return;
            int idx = SortedTaskIndex(task);
            if (idx < 0) return;
            if (Object == null || !Object.IsValid)
            {
                if (task.IsCompleted)
                    task.Reopen();
                task.GetComponent<EBoxInteraction>()?.ApplyCutLocal();
                return;
            }

            RPC_RequestEBoxCut(idx, actor.Id);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestEBoxCut(int taskIndex, NetworkId playerId, RpcInfo info = default)
        {
            GameTaskObject task = TaskAtSortedIndex(taskIndex);
            if (task == null) return;
            if (Runner == null || !Runner.TryFindObject(playerId, out NetworkObject obj)) return;
            if (obj.InputAuthority != info.Source && !(info.Source == PlayerRef.None && Runner.IsServer)) return;
            if (!CanInfectedCutEBox(taskIndex, obj)) return;

            PerformEBoxCut(taskIndex, obj.GetComponent<PlayerState>());
        }

        /// <summary>Host: Infected có được phá E-Box này không. Dùng lúc bắt đầu và trong suốt lúc đập.</summary>
        public bool CanInfectedCutEBox(int taskIndex, NetworkObject obj)
        {
            if (!HasStateAuthority || obj == null || !obj.IsValid) return false;
            GameTaskObject task = TaskAtSortedIndex(taskIndex);
            if (task == null) return false;

            PlayerController player = obj.GetComponent<PlayerController>();
            Outbreak.Infected.InfectedController infected = obj.GetComponent<Outbreak.Infected.InfectedController>();
            PlayerState state = obj.GetComponent<PlayerState>();
            EBoxInteraction box = task.GetComponent<EBoxInteraction>();
            bool stunned = player != null ? player.IsStunned : infected != null && infected.IsStunned;
            if (state == null || box == null) return false;
            if (!state.IsInfected || state.IsIncapacitated || stunned) return false;
            if (!Outbreak.Infected.InfectedSabotage.IsWithinReach(obj.transform, box, 0.75f)) return false;
            if (Time.time < CutReadyAt(taskIndex)) return false;
            if (_sabotagedBoxes.Contains(taskIndex)) return false;

            return task.IsTaskActive || task.IsCompleted || _boxesBeingWired.Contains(taskIndex);
        }

        /// <summary>Host: giật dây thành công — mở lại task, cộng EP, gây ồn và mất điện ngắn.</summary>
        public void PerformEBoxCut(int taskIndex, PlayerState state)
        {
            if (!HasStateAuthority) return;
            GameTaskObject task = TaskAtSortedIndex(taskIndex);
            if (task == null) return;

            if (task.IsCompleted)
                ReopenTask(task);

            _boxesBeingWired.Remove(taskIndex);
            _sabotagedBoxes.Add(taskIndex);
            _eboxCutReadyAt[taskIndex] = Time.time + EBoxCutCooldown;
            state?.AddEvolutionPoints(EBoxCutExp);
            NoiseManager.Instance?.MakeNoise(task.transform.position, 40f, NoiseType.GeneratorFail);
            RPC_ApplyEBoxCut(taskIndex);
        }

        private void ReopenTask(GameTaskObject task)
        {
            if (task == null || !task.IsCompleted) return;

            int registeredIndex = _allTasks.IndexOf(task);
            if (registeredIndex >= 0)
                _completedTaskIndices.Remove(registeredIndex);

            if (CompletedTasks > 0)
                CompletedTasks -= 1;

            task.Reopen();
            string roomId = GetRoomIdForTask(task);
            OnTaskReopened?.Invoke(task);
            OnLocalTaskReopened?.Invoke(task, roomId);

            int sortedIndex = SortedTaskIndex(task);
            if (Object != null && Object.IsValid && HasStateAuthority && sortedIndex >= 0)
                RPC_NotifyTaskReopened(sortedIndex);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_NotifyTaskReopened(int taskIndex)
        {
            if (HasStateAuthority) return;

            GameTaskObject task = TaskAtSortedIndex(taskIndex);
            if (task == null) return;
            task.Reopen();
            string roomId = GetRoomIdForTask(task);
            OnTaskReopened?.Invoke(task);
            OnLocalTaskReopened?.Invoke(task, roomId);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_ApplyEBoxCut(int taskIndex)
        {
            TaskAtSortedIndex(taskIndex)?.GetComponent<EBoxInteraction>()?.ApplyCutLocal();
            PowerZoneController.Instance?.PulseOutage(4f);
        }

        public void ClearEBoxSabotage(GameTaskObject task)
        {
            EBoxInteraction box = task != null ? task.GetComponent<EBoxInteraction>() : null;
            if (box == null) return;
            _sabotagedBoxes.Remove(SortedTaskIndex(task));
            box.SetSabotaged(false);
        }

        private void SetBoxBeingWorked(int taskIndex, bool open)
        {
            if (open) _boxesBeingWired.Add(taskIndex);
            else _boxesBeingWired.Remove(taskIndex);
        }

        private float CutReadyAt(int taskIndex)
        {
            return _eboxCutReadyAt.TryGetValue(taskIndex, out float readyAt) ? readyAt : 0f;
        }

        private bool IsSurvivorNearBox(int taskIndex, RpcInfo info)
        {
            GameTaskObject task = TaskAtSortedIndex(taskIndex);
            if (task == null) return false;
            foreach (PlayerState player in FindObjectsByType<PlayerState>(FindObjectsSortMode.None))
            {
                if (player.Object == null || !player.Object.IsValid || player.Object.InputAuthority != info.Source)
                    continue;
                if (!player.IsSurvivor && !player.IsDCA) return false;
                return Vector3.Distance(player.transform.position, task.transform.position) <= 4f;
            }

            return false;
        }
    }
}
