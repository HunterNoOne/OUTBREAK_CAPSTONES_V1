using Fusion;
using UnityEngine;

namespace OUTBREAK.Game
{
    public partial class PlayerState
    {
        [Networked] public float EvolutionPoints { get; private set; }
        [Networked] public InfectedEvolutionStage EvolutionStage { get; private set; }
        [Networked] public float EvolutionHold { get; private set; }
        [Networked] private NetworkBool EvolutionReady { get; set; }

        private static float _matchStartTime = -1f;

        public bool HasMutationSkills => EvolutionStage >= InfectedEvolutionStage.Adapted;
        public float EvolutionMatchMinutes => MatchMinutes();

        public bool CanAdvanceEvolution(out InfectedEvolutionStep next)
        {
            if (!TryGetNext(out next))
                return false;
            return EvolutionPoints >= next.PointsToEnter && MatchMinutes() >= next.MinMatchMinutes;
        }

        public void AddEvolutionPoints(float amount)
        {
            if (!HasStateAuthority || !IsInfected || amount <= 0f)
                return;
            EvolutionPoints += amount;
        }

        internal void BeginOriginalInfected()
        {
            if (!HasStateAuthority || EvolutionReady)
                return;
            NoteMatchStart();
            EvolutionPoints = 0f;
            EvolutionHold = 0f;
            EvolutionStage = InfectedEvolutionStage.Awakened;
            EvolutionReady = true;
            ApplyEvolutionBody();
        }

        internal void BeginConvertedInfected(float averageInfectedPoints, int completedObjectives)
        {
            if (!HasStateAuthority)
                return;
            NoteMatchStart();
            float points = averageInfectedPoints * 0.6f + 15f * Mathf.Max(0, completedObjectives);
            EvolutionPoints = Mathf.Clamp(points, InfectedEvolutionTable.ConvertedMinPoints, InfectedEvolutionTable.ConvertedMaxPoints);
            EvolutionHold = 0f;
            EvolutionStage = StageForPoints(EvolutionPoints, allowApex: false);
            EvolutionReady = true;
            ApplyEvolutionBody();
            RefreshPendingPick();
        }

        internal void TickEvolution()
        {
            if (!HasStateAuthority || !IsInfected)
                return;
            if (!EvolutionReady)
                BeginOriginalInfected();
            if (NeedsSkillPick)
            {
                EvolutionHold = 0f;
                return;
            }

            bool stunned = GetComponent<Outbreak.Infected.InfectedController>() is Outbreak.Infected.InfectedController body && body.IsStunned;
            bool holding = !stunned && GetInput(out NetworkInputData input) && input.EvolveHold;
            if (!CanAdvanceEvolution(out InfectedEvolutionStep next) || !holding)
            {
                if (EvolutionHold > 0f)
                    EvolutionHold = 0f;
                return;
            }

            EvolutionHold += Runner.DeltaTime;
            if (EvolutionHold < InfectedEvolutionTable.HoldSeconds)
                return;

            EvolutionHold = 0f;
            EvolutionStage = next.Stage;
            ApplyEvolutionBody();
            RefreshPendingPick();
        }

        private bool TryGetNext(out InfectedEvolutionStep next)
        {
            return InfectedEvolutionTable.TryGetNext(EvolutionStage, out next);
        }

        private InfectedEvolutionStage StageForPoints(float points, bool allowApex)
        {
            InfectedEvolutionStage stage = InfectedEvolutionStage.Awakened;
            for (int i = (int)InfectedEvolutionStage.Adapted; i < InfectedEvolutionTable.Steps.Length; i++)
            {
                InfectedEvolutionStep step = InfectedEvolutionTable.Steps[i];
                if (!allowApex && step.Stage == InfectedEvolutionStage.Apex)
                    break;
                if (points >= step.PointsToEnter && MatchMinutes() >= step.MinMatchMinutes)
                    stage = step.Stage;
            }
            return stage;
        }

        private void ApplyEvolutionBody()
        {
            _stats?.SetEvolutionModifiers(0f, 0f);
            GetComponent<InfectedAbilityController>()?.ApplyLoadout(this);
        }

        private void NoteMatchStart()
        {
            if (_matchStartTime < 0f && Runner != null)
                _matchStartTime = Runner.SimulationTime;
        }

        private float MatchMinutes()
        {
            if (_matchStartTime < 0f || Runner == null)
                return 0f;
            return Mathf.Max(0f, Runner.SimulationTime - _matchStartTime) / 60f;
        }
    }
}
