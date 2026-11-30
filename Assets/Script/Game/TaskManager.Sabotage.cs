using System.Collections.Generic;
using Fusion;
using UnityEngine;
using OUTBREAK.Game;
using Outbreak.WireTask;

namespace Outbreak.Game
{
    public partial class TaskManager
    {
        public const float EBoxCutCooldown = 45f;
        public const float EBoxCutExp = 15f;

        private readonly HashSet<int> _boxesBeingWired = new HashSet<int>();
        private readonly HashSet<int> _sabotagedBoxes = new HashSet<int>();
        private readonly HashSet<int> _fixedBoxes = new HashSet<int>();
        private readonly Dictionary<int, float> _eboxCutReadyAt = new Dictionary<int, float>();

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
                RoomPowerZone.EvaluateAllRoomsFromGrid();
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

        public void PerformEBoxCut(int taskIndex, PlayerState state)
        {
            if (!HasStateAuthority) return;
            GameTaskObject task = TaskAtSortedIndex(taskIndex);
            if (task == null) return;

            if (task.IsCompleted)
                ReopenTask(task);

            _boxesBeingWired.Remove(taskIndex);
            _fixedBoxes.Remove(taskIndex);
            _completedTaskIndices.Remove(taskIndex);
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

            int sortedIndex = SortedTaskIndex(task);
            if (sortedIndex >= 0)
            {
                _completedTaskIndices.Remove(sortedIndex);
                _fixedBoxes.Remove(sortedIndex);
            }

            if (task.TaskIdInt > 0)
                _completedTaskIds.Remove(task.TaskIdInt);

            if (CompletedTasks > 0)
                CompletedTasks -= 1;

            task.Reopen();
            string roomId = GetRoomIdForTask(task);
            OnTaskReopened?.Invoke(task);
            OnLocalTaskReopened?.Invoke(task, roomId);

            if (Object != null && Object.IsValid && HasStateAuthority && sortedIndex >= 0)
                RPC_NotifyTaskReopened(sortedIndex);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_NotifyTaskReopened(int taskIndex)
        {
            if (HasStateAuthority) return;

            GameTaskObject task = TaskAtSortedIndex(taskIndex);
            if (task == null) return;

            _completedTaskIndices.Remove(taskIndex);
            _fixedBoxes.Remove(taskIndex);
            if (task.TaskIdInt > 0)
                _completedTaskIds.Remove(task.TaskIdInt);

            task.Reopen();
            string roomId = GetRoomIdForTask(task);
            OnTaskReopened?.Invoke(task);
            OnLocalTaskReopened?.Invoke(task, roomId);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_ApplyEBoxCut(int taskIndex)
        {
            _fixedBoxes.Remove(taskIndex);
            _completedTaskIndices.Remove(taskIndex);
            _sabotagedBoxes.Add(taskIndex);
            TaskAtSortedIndex(taskIndex)?.GetComponent<EBoxInteraction>()?.ApplyCutLocal();
            RoomPowerZone.EvaluateAllRoomsFromGrid();
            PowerZoneController.Instance?.PulseOutage(4f);
        }

        public void ClearEBoxSabotage(GameTaskObject task)
        {
            MarkEBoxRepaired(task);
        }

        public void MarkEBoxRepaired(GameTaskObject task)
        {
            EBoxInteraction box = task != null ? task.GetComponent<EBoxInteraction>() : null;
            if (box == null) return;

            int taskIndex = SortedTaskIndex(task);
            if (taskIndex >= 0)
            {
                _sabotagedBoxes.Remove(taskIndex);
                _fixedBoxes.Add(taskIndex);
            }

            box.SetSabotaged(false);
            box.SetFixedState(true);
            RoomPowerZone.EvaluateAllRoomsFromGrid();
        }

        public void SyncEBoxOperationalState(EBoxInteraction box, bool isFixed)
        {
            if (box == null) return;
            if (Object != null && Object.IsValid && !HasStateAuthority) return;

            GameTaskObject task = box.GetComponent<GameTaskObject>();
            int taskIndex = SortedTaskIndex(task);
            if (taskIndex < 0 && task != null)
            {
                taskIndex = _allTasks.IndexOf(task);
            }

            ApplyEBoxOperationalStateLocal(task, box, taskIndex, isFixed);

            if (Object != null && Object.IsValid && HasStateAuthority && taskIndex >= 0)
            {
                RPC_SyncEBoxFixedState(taskIndex, isFixed);
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_SyncEBoxFixedState(int taskIndex, NetworkBool isFixed)
        {
            if (HasStateAuthority) return;

            GameTaskObject task = TaskAtSortedIndex(taskIndex);
            if (task == null && taskIndex >= 0 && taskIndex < _allTasks.Count)
            {
                task = _allTasks[taskIndex];
            }

            EBoxInteraction box = task != null ? task.GetComponent<EBoxInteraction>() : null;
            ApplyEBoxOperationalStateLocal(task, box, taskIndex, isFixed);
        }

        internal void ApplyEBoxOperationalStateLocal(GameTaskObject task, EBoxInteraction box, int taskIndex, bool isFixed)
        {
            if (taskIndex >= 0)
            {
                if (isFixed)
                {
                    _fixedBoxes.Add(taskIndex);
                    _sabotagedBoxes.Remove(taskIndex);
                }
                else
                {
                    _fixedBoxes.Remove(taskIndex);
                    _sabotagedBoxes.Add(taskIndex);
                }
            }

            if (task != null && IsRoomInfrastructureTask(task))
            {
                if (isFixed)
                {
                    task.AcknowledgeCompleted();
                }
                else
                {
                    if (task.IsCompleted)
                        task.Reopen();
                    else
                        task.Activate();
                }
            }

            if (box != null)
            {
                box.SetSabotaged(!isFixed);
                box.SetFixedState(isFixed);
            }

            RoomPowerZone.EvaluateAllRoomsFromGrid();
        }

        internal void SyncAllRoomPowerZoneEBoxes()
        {
            if (RoomPowerZone.AllRooms == null) return;

            for (int i = 0; i < RoomPowerZone.AllRooms.Count; i++)
            {
                RoomPowerZone zone = RoomPowerZone.AllRooms[i];
                if (zone == null) continue;

                if (zone.EBox1 != null)
                    SyncEBoxOperationalState(zone.EBox1, zone.EBox1.IsFixed);

                if (zone.EBox2 != null)
                    SyncEBoxOperationalState(zone.EBox2, zone.EBox2.IsFixed);

                if (zone.AdditionalEBoxes != null)
                {
                    for (int j = 0; j < zone.AdditionalEBoxes.Count; j++)
                    {
                        EBoxInteraction extraBox = zone.AdditionalEBoxes[j];
                        if (extraBox != null)
                            SyncEBoxOperationalState(extraBox, extraBox.IsFixed);
                    }
                }
            }
        }

        private void SetBoxBeingWorked(int taskIndex, bool open)
        {
            if (open) _boxesBeingWired.Add(taskIndex);
            else _boxesBeingWired.Remove(taskIndex);
        }

        public float CutReadyAt(int taskIndex)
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
