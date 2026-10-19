using System;
using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace Outbreak.Game
{
    /// <summary>
    /// Quản lý khóa độc quyền phiên chơi nhiệm vụ (Task Session Mutex) qua mạng.
    /// Tách biệt từ TaskManager theo nguyên lý Single Responsibility Principle (SRP).
    /// Đảm bảo tại một thời điểm chỉ có 1 người chơi được thao tác trên Minigame / Task.
    /// </summary>
    public partial class TaskManager
    {
        private readonly Dictionary<int, PlayerRef> _taskSessionHolders = new Dictionary<int, PlayerRef>();

        /// <summary>Sự kiện bắn ra khi trạng thái chiếm dụng của 1 task thay đổi (Task, Người đang giữ).</summary>
        public event Action<GameTaskObject, PlayerRef> OnTaskSessionChanged;

        /// <summary>
        /// Kiểm tra xem nhiệm vụ này có đang bị một người chơi KHÁC thao tác không.
        /// </summary>
        public bool IsTaskBeingWorkedByOther(GameTaskObject task, PlayerRef localPlayer)
        {
            if (task == null) return false;
            int idx = SortedTaskIndex(task);
            if (idx < 0) idx = _allTasks.IndexOf(task);
            if (idx < 0) return false;

            if (_taskSessionHolders.TryGetValue(idx, out PlayerRef holder))
            {
                return holder != PlayerRef.None && holder != localPlayer;
            }
            return false;
        }

        /// <summary>
        /// Thông báo bắt đầu hoặc kết thúc một phiên thao tác minigame trên task.
        /// </summary>
        public void NotifyTaskSession(GameTaskObject task, bool active)
        {
            if (task == null) return;
            int idx = SortedTaskIndex(task);
            if (idx < 0) idx = _allTasks.IndexOf(task);
            if (idx < 0) return;

            if (Object == null || !Object.IsValid)
            {
                // Chế độ Offline / Test scene
                SetLocalTaskSession(idx, active ? (Runner != null ? Runner.LocalPlayer : PlayerRef.None) : PlayerRef.None);
                return;
            }

            RPC_RequestSetTaskSession(idx, active);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestSetTaskSession(int taskIndex, NetworkBool active, RpcInfo info = default)
        {
            PlayerRef occupant = active ? info.Source : PlayerRef.None;

            if (active)
            {
                // Nếu đã có người khác chiếm giữ từ trước, từ chối
                if (_taskSessionHolders.TryGetValue(taskIndex, out PlayerRef current) &&
                    current != PlayerRef.None && current != occupant)
                {
                    return;
                }
            }

            SetLocalTaskSession(taskIndex, occupant);
            RPC_BroadcastTaskSession(taskIndex, occupant);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_BroadcastTaskSession(int taskIndex, PlayerRef occupant)
        {
            if (HasStateAuthority) return;
            SetLocalTaskSession(taskIndex, occupant);
        }

        private void SetLocalTaskSession(int taskIndex, PlayerRef occupant)
        {
            if (occupant == PlayerRef.None)
            {
                _taskSessionHolders.Remove(taskIndex);
            }
            else
            {
                _taskSessionHolders[taskIndex] = occupant;
            }

            GameTaskObject task = TaskAtSortedIndex(taskIndex);
            if (task == null && taskIndex >= 0 && taskIndex < _allTasks.Count)
                task = _allTasks[taskIndex];

            if (task != null)
            {
                OnTaskSessionChanged?.Invoke(task, occupant);
            }
        }

        /// <summary>
        /// Failsafe: Tự động giải phóng toàn bộ task mà người chơi đang giữ nếu họ thoát trận.
        /// </summary>
        public void ReleaseAllSessionsForPlayer(PlayerRef player)
        {
            if (!HasStateAuthority || player == PlayerRef.None) return;

            List<int> toRelease = new List<int>();
            foreach (var kvp in _taskSessionHolders)
            {
                if (kvp.Value == player)
                {
                    toRelease.Add(kvp.Key);
                }
            }

            foreach (int idx in toRelease)
            {
                _taskSessionHolders.Remove(idx);
                RPC_BroadcastTaskSession(idx, PlayerRef.None);
                Debug.LogWarning($"[TaskManager] Người chơi {player} đã thoát trận! Đã giải phóng phiên làm việc của Task index {idx}.");
            }
        }
    }
}
