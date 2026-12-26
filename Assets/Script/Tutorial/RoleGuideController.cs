using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using OUTBREAK.Core;

namespace Outbreak.Tutorial
{
    /// <summary>
    /// Coordinates role assignment, hotkey trigger (Infected / fallback), and first-match reminder (SRP & DIP).
    /// </summary>
    public class RoleGuideController : MonoBehaviour
    {
        public static RoleGuideController Instance { get; private set; }

        [Header("Guide Content Assets")]
        [SerializeField] private RoleGuideContentSO[] roleGuides;

        [Header("References")]
        [SerializeField] private RoleGuideUI guideUI;
        [SerializeField] private GameObject firstMatchReminderBadge;

        [Header("Input")]
        [SerializeField] private Key toggleHotkey = Key.H;
        [SerializeField] private Key secondaryHotkey = Key.F1;

        private readonly Dictionary<PlayerRole, RoleGuideContentSO> _contentMap = new Dictionary<PlayerRole, RoleGuideContentSO>();
        private IRoleGuidePersistence _persistence;
        private IRoleGuideView _view;
        private PlayerRole _activeRole = PlayerRole.Unassigned;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _persistence = new PlayerPrefsTutorialPersistence();
            _view = guideUI != null ? guideUI : RoleGuideUI.Instance;

            IndexGuideAssets();
            SetReminderVisible(false);
        }

        private void OnEnable()
        {
            if (guideUI != null)
                guideUI.OnDontShowAgainChanged += HandleDontShowAgainChanged;
        }

        private void OnDisable()
        {
            if (guideUI != null)
                guideUI.OnDontShowAgainChanged -= HandleDontShowAgainChanged;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private void Update()
        {
            // Superseded by TutorialBookUI (press H to open the Tutorial Book).
            if (TutorialBookUI.Instance != null) return;
            if (_activeRole == PlayerRole.Unassigned)
            {
                TryAutoDetectLocalRole();
                if (_activeRole == PlayerRole.Unassigned) return;
            }

            var kb = Keyboard.current;
            if (kb == null) return;

            if (IsKeyPressed(kb, toggleHotkey) || IsKeyPressed(kb, secondaryHotkey)
                || kb.hKey.wasPressedThisFrame || kb.f1Key.wasPressedThisFrame)
            {
                ToggleGuideForRole(_activeRole);
            }
            else if (kb.escapeKey.wasPressedThisFrame && _view != null && _view.IsOpen)
            {
                _view.Close();
            }
        }

        private static bool IsKeyPressed(Keyboard kb, Key key)
        {
            return key != Key.None && (int)key < (int)Key.IMESelected && kb[key].wasPressedThisFrame;
        }

        /// <summary>
        /// Call when the local player's role is assigned at match start.
        /// </summary>
        public void InitializeForRole(PlayerRole role)
        {
            _activeRole = role;
            bool seen = _persistence.HasSeen(role);
            SetReminderVisible(!seen);
        }

        private void TryAutoDetectLocalRole()
        {
            var states = FindObjectsByType<OUTBREAK.Game.PlayerState>(FindObjectsSortMode.None);
            foreach (var state in states)
            {
                if (state != null && state.Object != null && state.Object.HasInputAuthority && state.CurrentRole != PlayerRole.Unassigned)
                {
                    InitializeForRole(state.CurrentRole);
                    return;
                }
            }
        }

        public void ToggleGuideForRole(PlayerRole role)
        {
            if (!_contentMap.TryGetValue(role, out var content))
            {
                Debug.LogWarning($"[RoleGuideController] No RoleGuideContentSO found for role: {role}");
                return;
            }

            if (_view == null)
                _view = guideUI != null ? guideUI : RoleGuideUI.Instance;

            if (_view == null) return;

            bool seen = _persistence.HasSeen(role);
            _view.Toggle(content, seen);
            SetReminderVisible(false);
        }

        private void HandleDontShowAgainChanged(PlayerRole role, bool dontShow)
        {
            _persistence.SetSeen(role, dontShow);
            if (dontShow)
                SetReminderVisible(false);
        }

        private void SetReminderVisible(bool visible)
        {
            if (firstMatchReminderBadge != null)
                firstMatchReminderBadge.SetActive(visible);
        }

        private void IndexGuideAssets()
        {
            _contentMap.Clear();
            if (roleGuides == null) return;

            foreach (var asset in roleGuides)
            {
                if (asset != null && asset.role != PlayerRole.Unassigned)
                    _contentMap[asset.role] = asset;
            }
        }
    }
}
