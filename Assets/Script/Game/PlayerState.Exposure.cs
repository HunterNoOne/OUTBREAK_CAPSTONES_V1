using Fusion;
using UnityEngine;

namespace OUTBREAK.Game
{
    public partial class PlayerState
    {
        [Networked, Capacity(5)] private NetworkArray<int> DiseaseExposureLevels { get; }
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
            RecordStatusHit(TemporaryStatusEffect.None);
        }
        private void ClearDiseaseExposure()
        {
            for (int i = 0; i < 5; i++) DiseaseExposureLevels.Set(i, 0);
        }
        public void HealWithMedkit(float damageReduced = 40f)
        {
            if (!HasStateAuthority) return;
            DamagePercentage = Mathf.Max(0f, DamagePercentage - Mathf.Max(0f, damageReduced));
            DiseaseExposureLevels.Set((int)DiseaseType.Bleeding, 0);
            if (CurrentDisease == DiseaseType.Bleeding) CurrentDisease = DiseaseType.None;
            ApplyDiseaseModifiers();
        }
    }
}
