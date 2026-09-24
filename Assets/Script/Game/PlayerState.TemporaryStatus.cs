using System;
using Fusion;
using UnityEngine;

namespace OUTBREAK.Game
{
    [Flags]
    public enum TemporaryStatusEffect : byte
    {
        None = 0, Fever = 1 << 0, Incubation = 1 << 1, Exhaustion = 1 << 2, Paralysis = 1 << 3
    }

    public partial class PlayerState
    {
        private static readonly TemporaryStatusEffect[] TimedEffects =
            { TemporaryStatusEffect.Fever, TemporaryStatusEffect.Incubation, TemporaryStatusEffect.Exhaustion, TemporaryStatusEffect.Paralysis };
        [SerializeField, Min(15f)] private float exposureMemorySeconds = 30f;
        [SerializeField, Min(1f)] private float paralysisContinuousLimit = 4.5f;
        [SerializeField, Min(0.1f)] private float paralysisRecoverySeconds = 1.5f;
        [Networked] public TemporaryStatusEffect TemporaryStatuses { get; private set; }
        [Networked, Capacity(4)] private NetworkArray<int> TemporaryExposureLevels { get; }
        [Networked, Capacity(4)] private NetworkArray<TickTimer> ExposureMemoryTimers { get; }
        [Networked, Capacity(4)] private NetworkArray<TickTimer> EffectTimers { get; }
        [Networked, Capacity(4)] private NetworkArray<TickTimer> ContinuousTimers { get; }
        [Networked, Capacity(4)] private NetworkArray<float> EffectDurations { get; }
        [Networked] private TickTimer ParalysisRecoveryTimer { get; set; }
        [Networked] private float PendingExhaustionDuration { get; set; }
        [Networked] public int StatusHitSequence { get; private set; }
        [Networked] public TemporaryStatusEffect LastStatusHit { get; private set; }
        public float ExposureMemorySeconds => exposureMemorySeconds;
        public bool HasAnyCondition => CurrentDisease != DiseaseType.None || TemporaryStatuses != TemporaryStatusEffect.None || HasResidualExposure;
        public bool HasResidualExposure
        {
            get { foreach (var effect in TimedEffects) if (GetTemporaryLevel(effect) > 0) return true; return false; }
        }

        public float TemporaryMoveSpeedMultiplier => HasTemporaryStatus(TemporaryStatusEffect.Paralysis)
            ? Mathf.Max(0.5f, 0.7f - 0.05f * GetTemporaryLevel(TemporaryStatusEffect.Paralysis)) : 1f;

        public bool HasTemporaryStatus(TemporaryStatusEffect status) => (TemporaryStatuses & status) != 0;
        private static int EffectIndex(TemporaryStatusEffect status) => status switch
        {
            TemporaryStatusEffect.Fever => 0, TemporaryStatusEffect.Incubation => 1,
            TemporaryStatusEffect.Exhaustion => 2, TemporaryStatusEffect.Paralysis => 3, _ => -1
        };
        private float TimerRemaining(TickTimer timer) => Runner != null && timer.IsRunning ? Mathf.Max(0f, timer.RemainingTime(Runner) ?? 0f) : 0f;
        public int GetTemporaryLevel(TemporaryStatusEffect status)
        {
            int index = EffectIndex(status);
            return index >= 0 && Object != null && Object.IsValid && TimerRemaining(ExposureMemoryTimers.Get(index)) > 0f
                ? TemporaryExposureLevels.Get(index) : 0;
        }
        public float GetExposureRemaining(TemporaryStatusEffect status)
        {
            int index = EffectIndex(status);
            return index >= 0 ? TimerRemaining(ExposureMemoryTimers.Get(index)) : 0f;
        }
        public float GetTemporaryStatusRemaining(TemporaryStatusEffect status)
        {
            int index = EffectIndex(status);
            return index >= 0 && HasTemporaryStatus(status) ? TimerRemaining(EffectTimers.Get(index)) : 0f;
        }
        public float GetTemporaryStatusDuration(TemporaryStatusEffect status)
        {
            int index = EffectIndex(status);
            return index >= 0 ? EffectDurations.Get(index) : 0f;
        }
        private void RecordStatusHit(TemporaryStatusEffect status)
        {
            LastStatusHit = status;
            StatusHitSequence++;
        }
        private void AddExposure(TemporaryStatusEffect status)
        {
            int index = EffectIndex(status);
            TemporaryExposureLevels.Set(index, Mathf.Min(4, GetTemporaryLevel(status) + 1));
            ExposureMemoryTimers.Set(index, TickTimer.CreateFromSeconds(Runner, exposureMemorySeconds));
            RecordStatusHit(status);
        }

        public void ApplyTemporaryStatus(TemporaryStatusEffect status, float duration)
        {
            if (!HasStateAuthority || IsInfected || IsIncapacitated || duration <= 0f) return;
            int index = EffectIndex(status);
            if (index < 0 || status == TemporaryStatusEffect.Incubation) return;
            if (HasTemporaryStatus(status) && EffectTimers.Get(index).Expired(Runner)) EndEffect(status);
            if (status == TemporaryStatusEffect.Paralysis && !ParalysisRecoveryTimer.ExpiredOrNotRunning(Runner)) return;
            float limit = status == TemporaryStatusEffect.Paralysis ? paralysisContinuousLimit : 12f;
            if (!HasTemporaryStatus(status)) ContinuousTimers.Set(index, TickTimer.CreateFromSeconds(Runner, limit));
            float remaining = Mathf.Min(duration, TimerRemaining(ContinuousTimers.Get(index)));
            if (remaining <= 0f) { EndEffect(status); return; }
            AddExposure(status);
            EffectTimers.Set(index, TickTimer.CreateFromSeconds(Runner, remaining));
            EffectDurations.Set(index, remaining);
            TemporaryStatuses |= status;
        }

        public void ApplyIncubation(float incubationDuration, float exhaustionDuration)
        {
            if (!HasStateAuthority || IsInfected || IsIncapacitated) return;
            AddExposure(TemporaryStatusEffect.Incubation);
            PendingExhaustionDuration = Mathf.Clamp(exhaustionDuration, 0.1f, 12f);
            if (HasTemporaryStatus(TemporaryStatusEffect.Incubation)) return;
            float duration = Mathf.Clamp(incubationDuration, 0.1f, 5f);
            EffectTimers.Set(1, TickTimer.CreateFromSeconds(Runner, duration));
            EffectDurations.Set(1, duration);
            TemporaryStatuses |= TemporaryStatusEffect.Incubation;
        }

        private void EndEffect(TemporaryStatusEffect status)
        {
            if (status == TemporaryStatusEffect.Paralysis && HasTemporaryStatus(status))
                ParalysisRecoveryTimer = TickTimer.CreateFromSeconds(Runner, paralysisRecoverySeconds);
            TemporaryStatuses &= ~status;
            int index = EffectIndex(status);
            EffectTimers.Set(index, default);
            ContinuousTimers.Set(index, default);
            EffectDurations.Set(index, 0f);
        }

        public void ClearTemporaryStatus(TemporaryStatusEffect status)
        {
            if (!HasStateAuthority) return;
            foreach (var effect in TimedEffects)
            {
                if ((status & effect) == 0) continue;
                EndEffect(effect);
                int index = EffectIndex(effect);
                TemporaryExposureLevels.Set(index, 0);
                ExposureMemoryTimers.Set(index, default);
            }
            if ((status & TemporaryStatusEffect.Incubation) != 0) PendingExhaustionDuration = 0f;
        }

        internal void ClearAllTemporaryStatuses()
        {
            if (!HasStateAuthority) return;
            TemporaryStatuses = TemporaryStatusEffect.None;
            for (int i = 0; i < 4; i++)
            {
                EffectTimers.Set(i, default);
                ContinuousTimers.Set(i, default);
                ExposureMemoryTimers.Set(i, default);
                TemporaryExposureLevels.Set(i, 0);
                EffectDurations.Set(i, 0f);
            }
            ParalysisRecoveryTimer = default;
            PendingExhaustionDuration = 0f;
        }

        private void UpdateTemporaryStatuses()
        {
            foreach (var effect in TimedEffects)
            {
                int index = EffectIndex(effect);
                if (HasTemporaryStatus(effect) && EffectTimers.Get(index).ExpiredOrNotRunning(Runner))
                {
                    EndEffect(effect);
                    if (effect == TemporaryStatusEffect.Incubation)
                    {
                        float duration = PendingExhaustionDuration;
                        PendingExhaustionDuration = 0f;
                        ApplyTemporaryStatus(TemporaryStatusEffect.Exhaustion, duration);
                    }
                }
                if (ExposureMemoryTimers.Get(index).Expired(Runner))
                {
                    TemporaryExposureLevels.Set(index, 0);
                    ExposureMemoryTimers.Set(index, default);
                }
            }
        }
    }
}
