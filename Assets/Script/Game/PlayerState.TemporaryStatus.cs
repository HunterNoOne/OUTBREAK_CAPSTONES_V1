using System;
using Fusion;
using UnityEngine;

namespace OUTBREAK.Game
{
    [Flags]
    public enum TemporaryStatusEffect : byte
    {
        None = 0,
        Fever = 1 << 0,
        Incubation = 1 << 1,
        Exhaustion = 1 << 2,
        Paralysis = 1 << 3
    }

    public partial class PlayerState
    {
        [Networked] public TemporaryStatusEffect TemporaryStatuses { get; private set; }
        [Networked] private TickTimer FeverTimer { get; set; }
        [Networked] private TickTimer IncubationTimer { get; set; }
        [Networked] private TickTimer ExhaustionTimer { get; set; }
        [Networked] private TickTimer ParalysisTimer { get; set; }
        [Networked] private float PendingExhaustionDuration { get; set; }

        public float TemporaryMoveSpeedMultiplier =>
            HasTemporaryStatus(TemporaryStatusEffect.Paralysis) ? 0.65f : 1f;

        public bool HasTemporaryStatus(TemporaryStatusEffect status)
        {
            return (TemporaryStatuses & status) != 0;
        }

        public float GetTemporaryStatusRemaining(TemporaryStatusEffect status)
        {
            if (Runner == null || !HasTemporaryStatus(status)) return 0f;

            TickTimer timer = status switch
            {
                TemporaryStatusEffect.Fever => FeverTimer,
                TemporaryStatusEffect.Incubation => IncubationTimer,
                TemporaryStatusEffect.Exhaustion => ExhaustionTimer,
                TemporaryStatusEffect.Paralysis => ParalysisTimer,
                _ => default
            };

            return timer.RemainingTime(Runner) ?? 0f;
        }

        public void ApplyTemporaryStatus(TemporaryStatusEffect status, float duration)
        {
            if (!HasStateAuthority || IsInfected || IsIncapacitated || duration <= 0f) return;

            switch (status)
            {
                case TemporaryStatusEffect.Fever:
                    FeverTimer = TickTimer.CreateFromSeconds(Runner, duration);
                    break;
                case TemporaryStatusEffect.Exhaustion:
                    if (HasTemporaryStatus(TemporaryStatusEffect.Exhaustion)) return;
                    ExhaustionTimer = TickTimer.CreateFromSeconds(Runner, duration);
                    break;
                case TemporaryStatusEffect.Paralysis:
                    ParalysisTimer = TickTimer.CreateFromSeconds(Runner, duration);
                    break;
                default:
                    return;
            }

            TemporaryStatuses |= status;
        }

        public void ApplyIncubation(float incubationDuration, float exhaustionDuration)
        {
            if (!HasStateAuthority || IsInfected || IsIncapacitated) return;
            if (HasTemporaryStatus(TemporaryStatusEffect.Incubation | TemporaryStatusEffect.Exhaustion)) return;

            PendingExhaustionDuration = Mathf.Max(0f, exhaustionDuration);
            IncubationTimer = TickTimer.CreateFromSeconds(Runner, Mathf.Max(0.1f, incubationDuration));
            TemporaryStatuses |= TemporaryStatusEffect.Incubation;
        }

        public void ClearTemporaryStatus(TemporaryStatusEffect status)
        {
            if (!HasStateAuthority) return;

            TemporaryStatuses &= ~status;
            switch (status)
            {
                case TemporaryStatusEffect.Fever:
                    FeverTimer = default;
                    break;
                case TemporaryStatusEffect.Incubation:
                    IncubationTimer = default;
                    break;
                case TemporaryStatusEffect.Exhaustion:
                    ExhaustionTimer = default;
                    break;
                case TemporaryStatusEffect.Paralysis:
                    ParalysisTimer = default;
                    break;
            }
        }

        internal void ClearAllTemporaryStatuses()
        {
            if (!HasStateAuthority) return;

            TemporaryStatuses = TemporaryStatusEffect.None;
            FeverTimer = default;
            IncubationTimer = default;
            ExhaustionTimer = default;
            ParalysisTimer = default;
            PendingExhaustionDuration = 0f;
        }

        private void UpdateTemporaryStatuses()
        {
            if (HasTemporaryStatus(TemporaryStatusEffect.Fever) && FeverTimer.Expired(Runner))
                ClearTemporaryStatus(TemporaryStatusEffect.Fever);

            if (HasTemporaryStatus(TemporaryStatusEffect.Paralysis) && ParalysisTimer.Expired(Runner))
                ClearTemporaryStatus(TemporaryStatusEffect.Paralysis);

            if (HasTemporaryStatus(TemporaryStatusEffect.Exhaustion) && ExhaustionTimer.Expired(Runner))
                ClearTemporaryStatus(TemporaryStatusEffect.Exhaustion);

            if (HasTemporaryStatus(TemporaryStatusEffect.Incubation) && IncubationTimer.Expired(Runner))
            {
                float exhaustionDuration = PendingExhaustionDuration;
                ClearTemporaryStatus(TemporaryStatusEffect.Incubation);
                PendingExhaustionDuration = 0f;
                ApplyTemporaryStatus(TemporaryStatusEffect.Exhaustion, exhaustionDuration);
            }
        }
    }
}
