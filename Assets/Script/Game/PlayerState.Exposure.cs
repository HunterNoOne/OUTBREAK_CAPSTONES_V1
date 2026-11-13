using Fusion;
using UnityEngine;

namespace OUTBREAK.Game
{
    public partial class PlayerState
    {
        public const float BleedDurationSeconds = 20f;
        [Networked, Capacity(5)] private NetworkArray<int> DiseaseExposureLevels { get; }
        [Networked] private TickTimer BleedTimer { get; set; }
        [Networked] public byte InfectionLevel { get; private set; }

        public float BleedDuration => BleedDurationSeconds;
        public float BleedRemaining => Runner != null && BleedTimer.IsRunning
            ? Mathf.Max(0f, BleedTimer.RemainingTime(Runner) ?? 0f) : 0f;

        public float HealingReceivedMultiplier => InfectionLevel switch
        {
            1 => 0.95f,
            2 => 0.90f,
            3 => 0.80f,
            >= 4 => 0.70f,
            _ => 1f
        };

        public float InteractionTimeMultiplier
        {
            get
            {
                float speed = 1f;
                if (HasTemporaryStatus(TemporaryStatusEffect.Paralysis))
                {
                    speed *= GetTemporaryLevel(TemporaryStatusEffect.Paralysis) switch
                    {
                        1 => 0.95f,
                        2 => 0.90f,
                        3 => 0.80f,
                        >= 4 => 0.70f,
                        _ => 1f
                    };
                }
                if (InfectionLevel >= 4)
                    speed *= 0.85f;
                speed = Mathf.Max(0.60f, speed);
                return speed <= 0.05f ? 1f : 1f / speed;
            }
        }

        public int GetDiseaseLevel(DiseaseType disease)
        {
            int index = (int)disease;
            if (index < 1 || index > 4) return 0;
            int level = DiseaseExposureLevels.Get(index);
            return level > 0 ? level : CurrentDisease == disease ? 1 : 0;
        }
        private void AddDiseaseExposure(DiseaseType disease)
        {
            int index = (int)disease;
            if (index < 1 || index > 4) return;
            DiseaseExposureLevels.Set(index, Mathf.Min(4, DiseaseExposureLevels.Get(index) + 1));
            if (disease == DiseaseType.Bleeding)
                BleedTimer = TickTimer.CreateFromSeconds(Runner, BleedDurationSeconds);
            RecordStatusHit(TemporaryStatusEffect.None);
        }
        private void ClearDiseaseExposure()
        {
            for (int i = 0; i < 5; i++) DiseaseExposureLevels.Set(i, 0);
            BleedTimer = default;
            InfectionLevel = 0;
            InfectionExposure = Mathf.Max(0f, InfectionExposure - 40f);
        }

        public void TickBleeding()
        {
            if (!HasStateAuthority || CurrentDisease != DiseaseType.Bleeding) return;
            if (BleedTimer.IsRunning && BleedTimer.Expired(Runner))
                StopBleeding();
        }

        public void StopBleeding()
        {
            if (!HasStateAuthority) return;
            DiseaseExposureLevels.Set((int)DiseaseType.Bleeding, 0);
            BleedTimer = default;
            if (CurrentDisease == DiseaseType.Bleeding)
                CurrentDisease = DiseaseType.None;
            ApplyDiseaseModifiers();
        }

        public void AddInfection()
        {
            if (!HasStateAuthority || IsInfected || IsIncapacitated) return;
            if (InfectionLevel >= 4) return;
            InfectionLevel = (byte)Mathf.Min(4, InfectionLevel + 1);
            RecordStatusHit(TemporaryStatusEffect.Incubation);
        }

        [Networked] public float InfectionExposure { get; private set; }
        [Networked] private TickTimer ExposureLeaveTimer { get; set; }
        [Networked] private TickTimer ExposureImmuneTimer { get; set; }

        public void TickInfectiousExposure()
        {
            if (!HasStateAuthority || IsInfected) return;
            bool inside = false;
            if (!IsIncapacitated)
            {
                foreach (InfectedAbilityController infected in FindObjectsByType<InfectedAbilityController>(FindObjectsSortMode.None))
                {
                    if (infected != null && infected.ContainsInfectiousTrail(transform.position))
                    {
                        inside = true;
                        break;
                    }
                }
            }
            ApplyTrailContact(inside, Runner.DeltaTime);
        }

        private void ApplyTrailContact(bool inside, float delta)
        {
            if (IsIncapacitated)
                inside = false;
            if (inside)
            {
                DamagePercentage += delta;
                float resistance = _stats != null ? _stats.Resistance : 100f;
                if (DamagePercentage >= resistance)
                    EnterIncapacitated();
                ExposureLeaveTimer = default;
                if (ExposureImmuneTimer.ExpiredOrNotRunning(Runner))
                {
                    InfectionExposure = Mathf.Min(100f, InfectionExposure + 20f * delta);
                    if (InfectionExposure >= 100f)
                    {
                        if (InfectionLevel >= 4)
                        {
                            InfectionExposure = 100f;
                        }
                        else
                        {
                            InfectionExposure = 0f;
                            AddInfection();
                            ExposureImmuneTimer = TickTimer.CreateFromSeconds(Runner, 5f);
                        }
                    }
                }
                return;
            }

            if (InfectionExposure <= 0.01f)
            {
                InfectionExposure = 0f;
                ExposureLeaveTimer = default;
                return;
            }
            if (!ExposureLeaveTimer.IsRunning)
                ExposureLeaveTimer = TickTimer.CreateFromSeconds(Runner, 3f);
            else if (ExposureLeaveTimer.Expired(Runner))
                InfectionExposure = Mathf.Max(0f, InfectionExposure - 10f * delta);
        }

        public void HealWithMedkit(float damageReduced = 40f)
        {
            if (!HasStateAuthority) return;
            float healed = Mathf.Max(0f, damageReduced) * HealingReceivedMultiplier;
            DamagePercentage = Mathf.Max(0f, DamagePercentage - healed);
            StopBleeding();
        }

        public void ReduceInfectionExposure(float amount = 40f)
        {
            if (!HasStateAuthority) return;
            InfectionExposure = Mathf.Max(0f, InfectionExposure - amount);
        }
    }
}
