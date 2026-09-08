// ═══════════════════════════════════════════════════════════════════════════
// PlayerState.cs — Networked variables, Events, Helpers, Lifecycle
// ═══════════════════════════════════════════════════════════════════════════
using Fusion;
using UnityEngine;
using System;
using OUTBREAK.Core;

namespace OUTBREAK.Game
{
    public partial class PlayerState : NetworkBehaviour
    {
        // ── Networked Variables ──────────────────────────────────────────
        [Networked] public float        DamagePercentage  { get; set; }
        [Networked] public DiseaseType  CurrentDisease    { get; set; }
        [Networked] public NetworkBool  IsIncapacitated   { get; set; }
        [Networked] public float        IncapacitationTimer { get; set; }

        /// <summary>
        /// Role hiện tại trong trận — nguồn dữ liệu duy nhất (networked).
        /// Thay đổi khi Survivor bị biến thành Infected.
        /// Lắng nghe thay đổi qua event <see cref="OnRoleChanged"/>.
        /// </summary>
        [Networked] public PlayerRole CurrentRole { get; set; }

        // ── Events (kích hoạt trên local client, dùng cho HUD/UI) ───────
        public Action<float, DiseaseType> OnStatusUpdated;
        public Action<bool>               OnIncapacitatedChanged;
        public Action<PlayerRole>         OnRoleChanged;

        // ── Helpers ──────────────────────────────────────────────────────
        public bool IsInfected => CurrentRole == PlayerRole.Infected;
        public bool IsSurvivor => CurrentRole == PlayerRole.Survivor;
        public bool IsDCA      => CurrentRole == PlayerRole.DCA;

        // ── Config ───────────────────────────────────────────────────────
        [SerializeField] private float maxIncapacitationTime = 30f;
        [SerializeField] private float baseResistance        = 100f;

        // ── References (internal, shared across partial files) ───────────
        private ChangeDetector _changeDetector;
        internal PlayerStats   _stats;  // internal = accessible to other partial files

        // ── Lifecycle ────────────────────────────────────────────────────
        public override void Spawned()
        {
            _changeDetector = GetChangeDetector(ChangeDetector.Source.SimulationState);
            _stats          = GetComponent<PlayerStats>();

            if (HasStateAuthority)
            {
                CurrentRole = PlayerRoleRegistry.GetRole(Object.InputAuthority);
                Debug.Log($"[PlayerState] {Object.InputAuthority} spawned as {CurrentRole}");
            }
        }

        public override void Render()
        {
            foreach (var change in _changeDetector.DetectChanges(this))
            {
                switch (change)
                {
                    case nameof(DamagePercentage):
                    case nameof(CurrentDisease):
                        OnStatusUpdated?.Invoke(DamagePercentage, CurrentDisease);
                        break;
                    case nameof(IsIncapacitated):
                        OnIncapacitatedChanged?.Invoke(IsIncapacitated);
                        break;
                    case nameof(CurrentRole):
                        OnRoleChanged?.Invoke(CurrentRole);
                        break;
                }
            }
        }
    }
}
