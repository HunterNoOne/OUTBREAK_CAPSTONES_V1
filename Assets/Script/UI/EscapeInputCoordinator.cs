using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Outbreak.UI
{
    public static class EscapeInputCoordinator
    {
        private static readonly HashSet<Object> _blockers = new HashSet<Object>();
        private static int _lastConsumedFrame = -1;

        public static bool IsPauseBlocked
        {
            get
            {
                _blockers.RemoveWhere(static owner => owner == null);
                return _lastConsumedFrame == Time.frameCount || _blockers.Count > 0;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _blockers.Clear();
            _lastConsumedFrame = -1;
        }

        public static void RegisterBlocker(Object owner)
        {
            if (owner == null)
                return;

            _blockers.Add(owner);
        }

        public static void UnregisterBlocker(Object owner)
        {
            if (ReferenceEquals(owner, null))
                return;

            if (_blockers.Remove(owner) && IsEscapePressedThisFrame())
            {
                ConsumeEscapeThisFrame();
            }
        }

        public static void ConsumeEscapeThisFrame()
        {
            _lastConsumedFrame = Time.frameCount;
        }

        private static bool IsEscapePressedThisFrame()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                return true;
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Escape))
                return true;
#endif
            return false;
        }
    }
}
