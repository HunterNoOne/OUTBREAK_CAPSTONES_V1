using System;
using System.Collections.Generic;
using UnityEngine;
using OUTBREAK.Core;

namespace OUTBREAK.Game
{
    // ─────────────────────────────────────────────────────────────────────────

    public enum StatType
    {
        MoveSpeed,          // Tốc độ di chuyển
        Resistance,         // Ngưỡng gục ngã (càng cao càng khó gục)
        DamageMultiplier,   // Nhân sát thương đầu ra
        KnockbackReceived,  // Nhân lực đẩy nhận vào
        AttackRange,        // Tầm đánh
        AttackCooldown,     // Thời gian hồi chiêu (modifier âm = nhanh hơn)
    }


    [Serializable]
    public class StatModifier
    {
        public string   id;
        public StatType statType;
        public float    value;
        public float    duration;      // 0 = vĩnh viễn

        private float _remaining;

        public StatModifier(string id, StatType statType, float value, float duration = 0f)
        {
            this.id       = id;
            this.statType = statType;
            this.value    = value;
            this.duration = duration;
            _remaining    = duration;
        }

        /// <summary>Trả về true khi modifier hết hạn và cần xóa.</summary>
        public bool Tick(float deltaTime)
        {
            if (duration <= 0f) return false; // Vĩnh viễn
            _remaining -= deltaTime;
            return _remaining <= 0f;
        }

        public float RemainingTime => Mathf.Max(0f, _remaining);
    }


    public class PlayerStats : MonoBehaviour
    {
        [Header("Chỉ số Cơ bản")]
        public float baseMoveSpeed           = 8f;
        public float baseResistance          = 100f;
        public float baseDamageMultiplier    = 1f;
        public float baseKnockbackReceived   = 1f;
        public float baseAttackRange         = 2f;
        public float baseAttackCooldown      = 1f;

        [Header("Infected movement (spawned and converted)")]
        [Min(0f)] public float infectedWalkSpeed = 3.6f;
        [Min(0f)] public float infectedSprintSpeed = 5.8f;
        [Min(0f)] public float infectedSlowSpeed = 2.2f;

        public float GetInfectedMovementSpeed(bool sprint, bool slow)
        {
            return Compute(StatType.MoveSpeed,
                slow ? infectedSlowSpeed : sprint ? infectedSprintSpeed : infectedWalkSpeed);
        }

        [Header("Combat Profile theo Role")]
        [Tooltip("Kéo asset CombatProfile_Infected vào đây")]
        public CombatProfile infectedProfile;

        [Tooltip("Kéo asset CombatProfile_Survivor vào đây")]
        public CombatProfile survivorProfile;

        [Tooltip("Kéo asset CombatProfile_DCA vào đây")]
        public CombatProfile dcaProfile;

        // Danh sách modifier đang active (không hiển thị trong Inspector để tránh nhầm lẫn)
        private readonly List<StatModifier> _modifiers = new();

        /// <summary>Kích hoạt khi danh sách modifier thay đổi → HUD có thể lắng nghe để cập nhật.</summary>
        public event Action OnStatsChanged;

        // ── Chỉ số cuối sau khi áp modifier ──────────────────────────────
        public float MoveSpeed         => Compute(StatType.MoveSpeed,        baseMoveSpeed);
        public float Resistance        => Compute(StatType.Resistance,       baseResistance);
        public float DamageMultiplier  => Compute(StatType.DamageMultiplier, baseDamageMultiplier);
        public float KnockbackReceived => Compute(StatType.KnockbackReceived,baseKnockbackReceived);
        public float AttackRange       => Compute(StatType.AttackRange,      baseAttackRange);
        public float AttackCooldown    => Compute(StatType.AttackCooldown,   baseAttackCooldown);

        public float GetModifiedStat(StatType type, float baseValue)
        {
            return Compute(type, baseValue);
        }

        // ── Combat Profile ────────────────────────────────────────────────
        /// <summary>Trả về CombatProfile của role hiện tại, hoặc null nếu chưa setup.</summary>
        public CombatProfile GetCombatProfile(PlayerRole role)
        {
            return role switch
            {
                PlayerRole.Infected => infectedProfile,
                PlayerRole.Survivor => survivorProfile,
                PlayerRole.DCA      => dcaProfile,
                _                   => null
            };
        }

  
        public void AddModifier(StatModifier modifier)
        {
            RemoveModifier(modifier.id); // Tránh stack cùng loại
            _modifiers.Add(modifier);
            OnStatsChanged?.Invoke();
            Debug.Log($"[PlayerStats] +Modifier [{modifier.id}] {modifier.statType} {modifier.value:+0.##;-0.##;0}");
        }

        /// <summary>Gỡ modifier theo ID.</summary>
        public void RemoveModifier(string id)
        {
            int removed = _modifiers.RemoveAll(m => m.id == id);
            if (removed > 0)
            {
                OnStatsChanged?.Invoke();
                Debug.Log($"[PlayerStats] -Modifier [{id}] đã gỡ");
            }
        }

        /// <summary>Gỡ tất cả modifier đang có (ví dụ khi người chơi được cứu/hồi sinh).</summary>
        public void ClearAllModifiers()
        {
            if (_modifiers.Count == 0) return;
            _modifiers.Clear();
            OnStatsChanged?.Invoke();
        }

        /// <summary>Lấy danh sách modifier để hiển thị trên HUD (read-only).</summary>
        public IReadOnlyList<StatModifier> ActiveModifiers => _modifiers;

        public void SetInfectedPace(float walk, float sprint)
        {
            infectedWalkSpeed = Mathf.Max(0f, walk);
            infectedSprintSpeed = Mathf.Max(0f, sprint);
        }

        public void SetEvolutionModifiers(float damageDelta, float cooldownDelta)
        {
            AddModifier(new StatModifier("Infected_Evo_Damage", StatType.DamageMultiplier, damageDelta));
            AddModifier(new StatModifier("Infected_Evo_Cooldown", StatType.AttackCooldown, cooldownDelta));
        }

        // ── Internal ─────────────────────────────────────────────────────
        private void Update()
        {
            bool changed = false;
            for (int i = _modifiers.Count - 1; i >= 0; i--)
            {
                if (_modifiers[i].Tick(Time.deltaTime))
                {
                    Debug.Log($"[PlayerStats] Modifier [{_modifiers[i].id}] hết hạn");
                    _modifiers.RemoveAt(i);
                    changed = true;
                }
            }
            if (changed) OnStatsChanged?.Invoke();
        }

        private float Compute(StatType type, float baseValue)
        {
            float total = 1f;
            foreach (var mod in _modifiers)
            {
                if (mod.statType == type)
                    total += mod.value;
            }
            return baseValue * Mathf.Max(0f, total);
        }
    }
}
