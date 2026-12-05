using System;
using UnityEngine;

namespace Outbreak.Minimap
{
    public sealed class TaskPinTarget
    {
        public string RoomId { get; }
        public Transform TargetTransform { get; }
        public string DisplayName { get; }
        public ITaskRequirementProvider RequirementProvider { get; }
        public Func<bool> IsCompletedCheck { get; }

        public bool IsCompleted => IsCompletedCheck != null && IsCompletedCheck();

        public TaskPinTarget(
            string roomId,
            Transform targetTransform,
            string displayName,
            ITaskRequirementProvider requirementProvider = null,
            Func<bool> isCompletedCheck = null)
        {
            RoomId = roomId ?? string.Empty;
            TargetTransform = targetTransform;
            DisplayName = displayName ?? string.Empty;
            RequirementProvider = requirementProvider;
            IsCompletedCheck = isCompletedCheck;
        }

        public bool MatchesRoom(string roomId)
        {
            return !string.IsNullOrEmpty(RoomId)
                   && !string.IsNullOrEmpty(roomId)
                   && string.Equals(RoomId, roomId, StringComparison.OrdinalIgnoreCase);
        }

        public bool IsSameTarget(TaskPinTarget other)
        {
            if (other == null) return false;
            if (TargetTransform != null && other.TargetTransform != null)
                return TargetTransform == other.TargetTransform;
            if (!string.IsNullOrEmpty(RoomId) && !string.IsNullOrEmpty(other.RoomId))
                return string.Equals(RoomId, other.RoomId, StringComparison.OrdinalIgnoreCase);
            return ReferenceEquals(this, other);
        }
    }
}
