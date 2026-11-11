using Fusion;
using UnityEngine;

namespace OUTBREAK.Game
{
    public partial class PlayerState
    {
        [Networked] public InfectedSkillId PrimarySkill { get; private set; }
        [Networked] public InfectedSkillId SecondarySkill { get; private set; }
        [Networked] public byte PrimaryBranch { get; private set; }
        [Networked] public byte SecondaryBranch { get; private set; }
        [Networked] public byte OutbreakForm { get; private set; }
        [Networked] public byte GenePoints { get; private set; }
        [Networked] public byte PendingPickStage { get; private set; }

        public bool OwnsSkill(InfectedSkillId skill)
        {
            if (!IsInfected || !HasMutationSkills || skill == InfectedSkillId.None)
                return false;
            return PrimarySkill == skill || SecondarySkill == skill;
        }

        public bool NeedsSkillPick => PendingPickStage != 0;

        public void RequestFeverUpgrade()
        {
            if (!HasInputAuthority && !HasStateAuthority)
                return;
            if (HasStateAuthority)
                TryOpenFeverBranchPick();
            else
                RPC_RequestFeverUpgrade();
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_RequestFeverUpgrade()
        {
            TryOpenFeverBranchPick();
        }

        public bool TryOpenFeverBranchPick()
        {
            if (!HasStateAuthority || !IsInfected || EvolutionStage < InfectedEvolutionStage.Mutated
                || PrimarySkill != InfectedSkillId.Fever || PrimaryBranch != 0 || !NeedsSkillPick)
                return false;
            PendingPickStage = (byte)InfectedEvolutionStage.Mutated;
            return true;
        }

        public void SubmitSkillPick(byte kind, byte value)
        {
            if (!HasInputAuthority && !HasStateAuthority)
                return;
            if (HasStateAuthority)
                ApplySkillPick(kind, value);
            else
                RPC_SubmitSkillPick(kind, value);
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_SubmitSkillPick(byte kind, byte value)
        {
            ApplySkillPick(kind, value);
        }

        internal void RefreshPendingPick()
        {
            if (!HasStateAuthority)
                return;
            GenePoints = EvolutionStage >= InfectedEvolutionStage.Adapted
                ? (byte)((int)EvolutionStage - 1)
                : (byte)0;
            if (EvolutionStage >= InfectedEvolutionStage.Adapted && PrimarySkill == InfectedSkillId.None)
                PendingPickStage = (byte)InfectedEvolutionStage.Adapted;
            else if (EvolutionStage >= InfectedEvolutionStage.Mutated && (PrimaryBranch == 0 || SecondarySkill == InfectedSkillId.None))
                PendingPickStage = (byte)InfectedEvolutionStage.Mutated;
            else if (EvolutionStage >= InfectedEvolutionStage.Apex && (SecondaryBranch == 0 || OutbreakForm == 0))
                PendingPickStage = (byte)InfectedEvolutionStage.Apex;
            else
                PendingPickStage = 0;
        }

        private void ApplySkillPick(byte kind, byte value)
        {
            if (!HasStateAuthority || PendingPickStage == 0)
                return;

            InfectedEvolutionStage stage = (InfectedEvolutionStage)PendingPickStage;
            bool replacedFever = false;
            if (kind == 1 && stage == InfectedEvolutionStage.Adapted && value >= 1 && value <= 3)
                PrimarySkill = (InfectedSkillId)value;
            else if (kind == 3 && stage == InfectedEvolutionStage.Mutated && (value == 1 || value == 2))
            {
                PrimaryBranch = value;
                replacedFever = PrimarySkill == InfectedSkillId.Fever;
            }
            else if (kind == 2 && stage == InfectedEvolutionStage.Mutated && IsRemainingSkill(value))
                SecondarySkill = (InfectedSkillId)value;
            else if (kind == 4 && stage == InfectedEvolutionStage.Apex && (value == 1 || value == 2))
                SecondaryBranch = value;
            else if (kind == 5 && stage == InfectedEvolutionStage.Apex && (value == 1 || value == 2))
                OutbreakForm = value;
            else
                return;

            RefreshPendingPick();
            InfectedAbilityController abilities = GetComponent<InfectedAbilityController>();
            abilities?.ApplyLoadout(this);
            if (replacedFever)
                abilities?.BeginReplacedFeverCooldown();
        }

        private bool IsRemainingSkill(byte value)
        {
            if (value < 1 || value > 3 || PrimarySkill == InfectedSkillId.None)
                return false;
            return (InfectedSkillId)value != PrimarySkill;
        }

    }
}
