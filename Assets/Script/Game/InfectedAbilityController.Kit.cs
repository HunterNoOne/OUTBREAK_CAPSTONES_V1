using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace OUTBREAK.Game
{
    public sealed partial class InfectedAbilityController
    {
        [Networked] private TickTimer FeverReadyTimer { get; set; }
        [Networked] private TickTimer ContaminateReadyTimer { get; set; }
        [Networked] private TickTimer ContaminateCooldownTimer { get; set; }
        [Networked] private TickTimer ParalysisReadyTimer { get; set; }
        [Networked] public float OutbreakGauge { get; private set; }
        [Networked] private int GaugeFarmTarget { get; set; }
        [Networked] private byte GaugeFarmPoints { get; set; }

        private readonly List<ScentSample> _scentSamples = new();
        private const float ScentMoveThreshold = 0.45f;
        private const int GaugeFarmCap = 40;

        public bool FeverArmed => Ready(FeverReadyTimer);
        public bool ContaminateArmed => Ready(ContaminateReadyTimer);
        public bool ParalysisArmed => Ready(ParalysisReadyTimer);
        public float FeverReadyRemaining => Remaining(FeverReadyTimer);
        public float ContaminateReadyRemaining => Remaining(ContaminateReadyTimer);
        public float ParalysisReadyRemaining => Remaining(ParalysisReadyTimer);
        public float ContaminateCooldownRemaining => Remaining(ContaminateCooldownTimer);
        public float ContaminateCooldown => 22f;

        private bool Ready(TickTimer timer) => Runner != null && timer.IsRunning && !timer.Expired(Runner);

        private void ApplyKitIcons()
        {
            feverIcon = Resources.Load<Sprite>("UI/InfectedIcons/Skill1") ?? feverIcon;
            incubationIcon = Resources.Load<Sprite>("UI/InfectedIcons/Skill2Trail")
                ?? Resources.Load<Sprite>("UI/InfectedIcons/Skill2")
                ?? incubationIcon;
            paralysisIcon = Resources.Load<Sprite>("UI/InfectedIcons/Skill3") ?? paralysisIcon;
            outbreakIcon = Resources.Load<Sprite>("UI/InfectedIcons/UltimateSkill") ?? outbreakIcon;
        }

        private void ArmFever()
        {
            if (FeverCasting || !FeverCooldownTimer.ExpiredOrNotRunning(Runner) || FeverArmed)
                return;
            FeverReadyTimer = TickTimer.CreateFromSeconds(Runner, 5f);
            SelectedAbility = InfectedAbilitySelection.FeverShot;
        }
        private void ArmContaminate() => StartInfectiousTrail();
        private void ArmParalysis()
        {
            if (!ParalysisCooldownTimer.ExpiredOrNotRunning(Runner) || ParalysisArmed)
                return;
            ParalysisReadyTimer = TickTimer.CreateFromSeconds(Runner, 4f);
            SelectedAbility = InfectedAbilitySelection.ParalysisStrike;
            RPC_PlayAbilityAnimation(3);
        }

        private void ArmWindow(TickTimer cooldown, TickTimer ready, System.Action<TickTimer> assignReady, float window)
        {
            if (!cooldown.ExpiredOrNotRunning(Runner)) return;
            if (ready.IsRunning && !ready.Expired(Runner)) return;
            assignReady(TickTimer.CreateFromSeconds(Runner, window));
        }

        private void TickArmedStrikes()
        {
            if (FeverReadyTimer.IsRunning && FeverReadyTimer.Expired(Runner))
            {
                FeverReadyTimer = default;
                FeverCooldownTimer = TickTimer.CreateFromSeconds(Runner, feverCooldown);
                if (SelectedAbility == InfectedAbilitySelection.FeverShot)
                    SelectedAbility = InfectedAbilitySelection.None;
            }
            if (ParalysisReadyTimer.IsRunning && ParalysisReadyTimer.Expired(Runner))
                ConsumeParalysisCharge();
        }

        private void ConsumeParalysisCharge()
        {
            ParalysisReadyTimer = default;
            ParalysisCooldownTimer = TickTimer.CreateFromSeconds(Runner, paralysisCooldown);
            if (SelectedAbility == InfectedAbilitySelection.ParalysisStrike)
                SelectedAbility = InfectedAbilitySelection.None;
        }

        public float PrepareStrikeDamage(float clawDamage)
        {
            return ParalysisArmed ? clawDamage + paralysisBonusDamage : clawDamage;
        }

        public void ResolveStrike(PlayerState target)
        {
            if (!HasStateAuthority || target == null) return;
            AddGauge(target, 5);
            if (ParalysisArmed)
            {
                target.ApplyParalysisStrike();
                RPC_PlayParalysisImpact(target.transform.position + Vector3.up);
                ConsumeParalysisCharge();
                AddGauge(target, 5);
            }
        }

        public void NotifyTargetDowned(PlayerState target)
        {
            if (!HasStateAuthority || target == null) return;
            AddGauge(target, 20, ignoreFarmCap: true);
        }

        private void AddGauge(PlayerState target, int points, bool ignoreFarmCap = false)
        {
            if (points <= 0 || _state == null || _state.OutbreakForm == 0) return;
            int id = target.Object != null ? target.Object.InputAuthority.PlayerId : -1;
            if (!ignoreFarmCap)
            {
                if (GaugeFarmTarget != id)
                {
                    GaugeFarmTarget = id;
                    GaugeFarmPoints = 0;
                }
                int room = GaugeFarmCap - GaugeFarmPoints;
                if (room <= 0) return;
                points = Mathf.Min(points, room);
                GaugeFarmPoints = (byte)Mathf.Min(GaugeFarmCap, GaugeFarmPoints + points);
            }
            OutbreakGauge = Mathf.Min(100f, OutbreakGauge + points);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_RegisterContaminationPayoff()
        {
            if (_state == null || _state.OutbreakForm == 0) return;
            OutbreakGauge = Mathf.Min(100f, OutbreakGauge + 15f);
        }

        private float _outbreakCooldownBonus;

        private void TickOutbreakRecovery()
        {
            if (!IsOutbreakActive)
            {
                _outbreakCooldownBonus = 0f;
                return;
            }

            _outbreakCooldownBonus += Runner.DeltaTime * 0.2f;
            if (_outbreakCooldownBonus < 0.1f)
                return;

            float extra = _outbreakCooldownBonus;
            _outbreakCooldownBonus = 0f;
            FeverCooldownTimer = Shorten(FeverCooldownTimer, extra);
            ContaminateCooldownTimer = Shorten(ContaminateCooldownTimer, extra);
            ParalysisCooldownTimer = Shorten(ParalysisCooldownTimer, extra);
        }

        private TickTimer Shorten(TickTimer timer, float extraSeconds)
        {
            float left = Remaining(timer);
            if (left <= 0f) return timer;
            float next = left - extraSeconds;
            return next <= 0.05f ? default : TickTimer.CreateFromSeconds(Runner, next);
        }

        private void UpdatePassiveScent()
        {
            if (!HasInputAuthority || _state == null || !_state.IsInfected) return;
            float now = Time.time;
            foreach (PlayerState candidate in FindObjectsByType<PlayerState>(FindObjectsSortMode.None))
            {
                if (!IsScentTarget(candidate)) continue;
                Vector3 position = candidate.transform.position;
                Vector3 flat = position - transform.position;
                flat.y = 0f;
                if (flat.sqrMagnitude > scentRadius * scentRadius) continue;

                int index = _scentSamples.FindIndex(sample => sample.Id == candidate.Object.InputAuthority.PlayerId);
                if (index < 0)
                {
                    _scentSamples.Add(new ScentSample { Id = candidate.Object.InputAuthority.PlayerId, Position = position, NextTime = now + 0.6f });
                    continue;
                }

                ScentSample sample = _scentSamples[index];
                if (now < sample.NextTime)
                {
                    continue;
                }
                Vector3 step = position - sample.Position;
                step.y = 0f;
                float distance = step.magnitude;
                sample.Position = position;
                sample.NextTime = now + 0.6f;
                if (distance < ScentMoveThreshold || !candidate.IsGrounded)
                {
                    _scentSamples[index] = sample;
                    continue;
                }

                float clarity = distance < 1.9f ? 0.28f : distance < 3.7f ? 0.62f : 1f;
                if (FootprintPlacement.TryPlace(candidate.transform, step.normalized, sample.Left, out RaycastHit ground))
                {
                    _localTrails.RemoveAll(marker => marker == null);
                    _localTrails.Add(InfectedAbilityVisuals.CreateTrailMarker(ground, step, sample.Left, trailMarkerLifetime, clarity));
                    sample.Left = !sample.Left;
                }
                _scentSamples[index] = sample;
            }
        }

        private struct ScentSample
        {
            public int Id;
            public Vector3 Position;
            public float NextTime;
            public bool Left;
        }
    }
}
