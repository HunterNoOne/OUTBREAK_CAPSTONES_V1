using System;
using UnityEngine;

namespace Outbreak.Minimap
{
    public sealed class TaskPinService
    {
        private static TaskPinService _instance;

        public static TaskPinService Instance => _instance ??= new TaskPinService();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _instance = null;
        }

        private TaskPinTarget _pinnedTarget;

        public event Action<TaskPinTarget> OnPinnedTaskChanged;

        public TaskPinTarget PinnedTarget
        {
            get
            {
                ValidateActivePin();
                return _pinnedTarget;
            }
        }

        public bool HasPinnedTarget => PinnedTarget != null;

        public void TogglePin(TaskPinTarget target)
        {
            ValidateActivePin();

            if (target == null || target.IsCompleted)
            {
                ClearPin();
                return;
            }

            if (_pinnedTarget != null && _pinnedTarget.IsSameTarget(target))
            {
                ClearPin();
                return;
            }

            _pinnedTarget = target;
            OnPinnedTaskChanged?.Invoke(_pinnedTarget);
        }

        public void ClearPin()
        {
            if (_pinnedTarget == null) return;
            _pinnedTarget = null;
            OnPinnedTaskChanged?.Invoke(null);
        }

        public bool IsRoomPinned(string roomId)
        {
            ValidateActivePin();
            return _pinnedTarget != null && _pinnedTarget.MatchesRoom(roomId);
        }

        public bool RefreshPinStatus()
        {
            return ValidateActivePin();
        }

        private bool ValidateActivePin()
        {
            if (_pinnedTarget == null) return false;

            if (_pinnedTarget.IsCompleted)
            {
                ClearPin();
                return false;
            }

            return true;
        }
    }
}
