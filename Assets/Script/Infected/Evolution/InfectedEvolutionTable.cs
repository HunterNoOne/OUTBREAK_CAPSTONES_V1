namespace OUTBREAK.Game
{
    public enum InfectedSkillId : byte
    {
        None = 0,
        Fever = 1,
        Incubation = 2,
        Paralysis = 3
    }

    public enum InfectedEvolutionStage : byte
    {
        Dormant = 0,
        Awakened = 1,
        Adapted = 2,
        Mutated = 3,
        Apex = 4
    }

    public readonly struct InfectedEvolutionStep
    {
        public readonly InfectedEvolutionStage Stage;
        public readonly string Title;
        public readonly string Fantasy;
        public readonly float PointsToEnter;
        public readonly float MinMatchMinutes;
        public readonly float WalkSpeed;
        public readonly float SprintSpeed;
        public readonly float DamageMultiplier;
        public readonly float AttackCooldownMultiplier;
        public readonly float ScentRadius;
        public readonly float StaminaScale;

        public InfectedEvolutionStep(
            InfectedEvolutionStage stage, string title, string fantasy,
            float pointsToEnter, float minMatchMinutes,
            float walkSpeed, float sprintSpeed,
            float damageMultiplier, float attackCooldownMultiplier,
            float scentRadius, float staminaScale)
        {
            Stage = stage;
            Title = title;
            Fantasy = fantasy;
            PointsToEnter = pointsToEnter;
            MinMatchMinutes = minMatchMinutes;
            WalkSpeed = walkSpeed;
            SprintSpeed = sprintSpeed;
            DamageMultiplier = damageMultiplier;
            AttackCooldownMultiplier = attackCooldownMultiplier;
            ScentRadius = scentRadius;
            StaminaScale = staminaScale;
        }
    }

    public static class InfectedEvolutionTable
    {
        public const float HoldSeconds = 4f;
        public const float BitePoints = 8f;
        public const float ConvertedMinPoints = 40f;
        public const float ConvertedMaxPoints = 150f;

        public static float BleedChance(InfectedEvolutionStage stage)
        {
            return stage switch
            {
                InfectedEvolutionStage.Adapted => 0.30f,
                InfectedEvolutionStage.Mutated => 0.38f,
                InfectedEvolutionStage.Apex => 0.48f,
                _ => 0.20f
            };
        }

        public static readonly InfectedEvolutionStep[] Steps =
        {
            new InfectedEvolutionStep(InfectedEvolutionStage.Dormant, "DORMANT", "The creature is awakening", 0f, 0f, 3.6f, 5.8f, 0.7f, 1.3f, 18f, 0.55f),
            new InfectedEvolutionStep(InfectedEvolutionStage.Awakened, "AWAKENED", "Track trails, bite, and retreat", 0f, 0f, 3.6f, 5.8f, 0.7f, 1.3f, 18f, 0.55f),
            new InfectedEvolutionStep(InfectedEvolutionStage.Adapted, "ADAPTED", "Choose your hunting style", 60f, 0f, 4.6f, 7.4f, 0.85f, 1.12f, 26f, 0.75f),
            new InfectedEvolutionStep(InfectedEvolutionStage.Mutated, "MUTATED", "Control the mid-match pace", 150f, 7f, 5.6f, 9f, 1f, 1f, 32f, 0.95f),
            new InfectedEvolutionStep(InfectedEvolutionStage.Apex, "APEX", "Endgame apex threat", 260f, 13f, 6.4f, 10.5f, 1.12f, 0.92f, 40f, 1.1f)
        };

        public static InfectedEvolutionStep Get(InfectedEvolutionStage stage)
        {
            int index = (int)stage;
            if (index < 0 || index >= Steps.Length)
                return Steps[1];
            return Steps[index];
        }

        public static bool TryGetNext(InfectedEvolutionStage stage, out InfectedEvolutionStep next)
        {
            int index = (int)stage + 1;
            if (index <= 0 || index >= Steps.Length)
            {
                next = default;
                return false;
            }
            next = Steps[index];
            return true;
        }
    }
}
