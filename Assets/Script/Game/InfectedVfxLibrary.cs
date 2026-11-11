using UnityEngine;

namespace OUTBREAK.Game
{
    [CreateAssetMenu(menuName = "OUTBREAK/Infected VFX Library")]
    public sealed class InfectedVfxLibrary : ScriptableObject
    {
        public GameObject feverCast;
        public GameObject feverProjectile;
        public GameObject feverImpact;
        public GameObject trailCharge;
        public GameObject trailSegment;
        public GameObject paralysisScream;
        public GameObject paralysisHand;
        public GameObject paralysisImpact;
        public GameObject outbreakCharge;
        public GameObject outbreakBurst;
        public GameObject outbreakAura;
    }
}
