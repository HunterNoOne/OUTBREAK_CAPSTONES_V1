using System;
using UnityEngine;

namespace OUTBREAK.Lobby.QuizBattle
{
    public enum QuizCardDifficulty
    {
        Easy = 0,
        Medium = 1,
        Hard = 2
    }

    public enum QuizUnitType
    {
        Nurse = 0,
        Soldier = 1,
        Outbreak = 2
    }

    public enum QuizStationState
    {
        Idle = 0,
        Menu = 1,
        WaitingPvp = 2,
        PlayingBot = 3,
        PlayingPvp = 4
    }

    public readonly struct QuizUnitDef
    {
        public readonly QuizUnitType Type;
        public readonly string Label;
        public readonly int Cost;
        public readonly float MaxHp;
        public readonly float Attack;
        public readonly float Range;       // normalized lane distance (0..1)
        public readonly float Speed;       // normalized lane units per second
        public readonly float AttackCooldown;
        public readonly bool IsHealer;

        public QuizUnitDef(
            QuizUnitType type, string label, int cost, float maxHp,
            float attack, float range, float speed, float attackCooldown, bool isHealer = false)
        {
            Type = type;
            Label = label;
            Cost = cost;
            MaxHp = maxHp;
            Attack = attack;
            Range = range;
            Speed = speed;
            AttackCooldown = attackCooldown;
            IsHealer = isHealer;
        }
    }

    [Serializable]
    public sealed class BattleUnitInstance
    {
        public int id;
        public QuizUnitType type;
        public bool isSelf;
        public int age;
        public float x; // -0.45 (Self Base) .. +0.45 (Opponent Base)
        public float hp;
        public float maxHp;
        public float attack;
        public float range;
        public float speed;
        public float attackCooldown;
        public float attackTimer;
        public float hitFlashTimer;
        public float poisonRemainingSeconds;
        public float poisonDps;
        public bool isHealer;
        public bool isEngaged;
    }

    [Serializable]
    public sealed class QuizBattlePlayerState
    {
        public int age = 1; // 1..3
        public int turretLevel; // 0..3
        public float hp = 200f;
        public float maxHp = 200f;
        public float bioPoints;
        public int xp;
        public int streak;
        public int correctCount;
        public int wrongCount;
        public float specialCooldown;
        public float turretTimer;

        public bool IsDefeated => hp <= 0f;
        public int BioPointsInt => Mathf.FloorToInt(bioPoints);

        public void Reset()
        {
            age = 1;
            turretLevel = 0;
            maxHp = QuizBattleRules.GetBaseMaxHp(1);
            hp = maxHp;
            bioPoints = 30f; // Enough to deploy 1 starter unit right away
            xp = 0;
            streak = 0;
            correctCount = 0;
            wrongCount = 0;
            specialCooldown = 0f;
            turretTimer = 0f;
        }
    }

    public static class QuizBattleRules
    {
        public const float MatchDurationSeconds = 180f;
        public const float BaseQuestionSeconds = 15f;
        public const float FastAnswerThresholdSeconds = 4f;
        public const float PassiveBpPerSecond = 1.5f;
        public const float BaseLeftX = -0.44f;
        public const float BaseRightX = 0.44f;
        public const float TurretRange = 0.30f;
        public const float SpecialCooldownSeconds = 45f;
        public const int KillBountyBp = 8;
        public const int KillBountyXp = 15;
        public const int MaxUnitsPerSide = 8;
        public const int MaxTrainingQueue = 5;

        public static float GetTrainDuration(QuizUnitType type) => type switch
        {
            QuizUnitType.Nurse => 1.6f,
            QuizUnitType.Soldier => 2.4f,
            _ => 3.2f
        };

        public static readonly QuizUnitDef[] Units =
        {
            new QuizUnitDef(QuizUnitType.Nurse, "NURSE", 25, 50f, 12f, 0.16f, 0.028f, 2.00f, isHealer: true),
            new QuizUnitDef(QuizUnitType.Soldier, "SOLDIER", 50, 190f, 18f, 0.07f, 0.024f, 1.45f),
            new QuizUnitDef(QuizUnitType.Outbreak, "OUTBREAK", 85, 95f, 36f, 0.08f, 0.036f, 1.25f)
        };

        public static QuizUnitDef GetUnit(QuizUnitType type) => Units[(int)type];

        public static string GetAgeName(int age) => age switch
        {
            2 => "LEVEL 2",
            3 => "LEVEL 3",
            _ => "LEVEL 1"
        };

        public static float GetBaseMaxHp(int age) => age switch
        {
            2 => 500f,
            3 => 750f,
            _ => 350f
        };

        public static float GetAgeStatMultiplier(int age) => age switch
        {
            2 => 1.45f,
            3 => 2.0f,
            _ => 1.0f
        };

        public static int GetEvolveXpCost(int currentAge) => currentAge switch
        {
            1 => 120,
            2 => 300,
            _ => int.MaxValue
        };

        public static int GetTurretUpgradeCost(int currentLevel) => currentLevel switch
        {
            0 => 50,
            1 => 90,
            2 => 140,
            _ => int.MaxValue
        };

        public static float GetTurretDamage(int level) => level switch
        {
            1 => 14f,
            2 => 24f,
            3 => 38f,
            _ => 0f
        };

        public static float GetSpecialDamage(int age) => 38f * GetAgeStatMultiplier(age);

        public static (int bp, int xp) GetQuizReward(QuizCardDifficulty diff, float elapsedSeconds, int newStreak)
        {
            int baseBp = diff switch { QuizCardDifficulty.Medium => 45, QuizCardDifficulty.Hard => 80, _ => 20 };
            int baseXp = diff switch { QuizCardDifficulty.Medium => 50, QuizCardDifficulty.Hard => 90, _ => 25 };
            int speedBp = elapsedSeconds <= FastAnswerThresholdSeconds ? Mathf.RoundToInt(baseBp * 0.4f) : 0;
            int streakBp = Mathf.Min(Mathf.Max(0, newStreak - 1) * 6, 24);
            return (baseBp + speedBp + streakBp, baseXp);
        }

        public static BattleUnitInstance CreateUnit(int id, QuizUnitType type, bool isSelf, int age)
        {
            var def = GetUnit(type);
            float mult = GetAgeStatMultiplier(age);
            return new BattleUnitInstance
            {
                id = id,
                type = type,
                isSelf = isSelf,
                age = age,
                x = isSelf ? BaseLeftX + 0.04f : BaseRightX - 0.04f,
                hp = def.MaxHp * mult,
                maxHp = def.MaxHp * mult,
                attack = def.Attack * mult,
                range = def.Range,
                speed = def.Speed,
                attackCooldown = def.AttackCooldown,
                attackTimer = 0.25f,
                isHealer = def.IsHealer
            };
        }

        public static (float accuracy, float minDelay, float maxDelay) GetBotProfile(int difficulty) => difficulty switch
        {
            0 => (0.50f, 8.0f, 13.0f),
            2 => (0.85f, 4.5f, 7.5f),
            _ => (0.68f, 6.0f, 10.0f)
        };
    }
}
