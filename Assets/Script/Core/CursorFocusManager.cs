using System.Collections.Generic;
using UnityEngine;

namespace OUTBREAK.Core
{
    /// <summary>
    /// Single source of truth (SRP) for modal UI cursor focus.
    /// Each modal calls Push(this) on open and Pop(this) on close.
    /// The cursor is unlocked while at least one modal is registered,
    /// and re-locked only when the last modal closes.
    /// </summary>
    public static class CursorFocusManager
    {
        private static readonly HashSet<object> _openModals = new HashSet<object>();

        public static bool IsAnyModalOpen => _openModals.Count > 0;

        public static void Push(object owner)
        {
            if (owner == null) return;
            _openModals.Add(owner);
            ApplyCursorState();
        }

        public static void Pop(object owner)
        {
            if (owner == null) return;
            _openModals.Remove(owner);
            ApplyCursorState();
        }

        public static void Clear()
        {
            _openModals.Clear();
            ApplyCursorState();
        }

        private static void ApplyCursorState()
        {
            bool free = IsAnyModalOpen;
            Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = free;
        }
    }
}
