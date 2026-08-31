using Fusion;
using Outbreak.Interaction.QTE;
using UnityEngine;

namespace Outbreak.Interaction
{
    public class GeneratorInteractable : NetworkInteractableObject
    {
        [Header("Generator Multi-Stage Settings")]
        [SerializeField] private float totalRepairTime = 20.0f; // Tổng thời gian sửa (ví dụ 20s)
        [SerializeField] private int totalStages = 3; // 3 Giai đoạn: 0-33%, 33-66%, 66-100%

        [Header("QTE Settings")]
        [SerializeField] private float minQTEInterval = 4.0f;
        [SerializeField] private float maxQTEInterval = 8.0f;
        [SerializeField] private float greatBonusPercent = 0.05f; // +5% khi hit Great
        [SerializeField] private float failPenaltyPercent = 0.08f; // -8% khi Fail

        [Header("Visual & Audio Feedback")]
        [SerializeField] private GameObject activeVFX;
        [SerializeField] private AudioSource runningAudio;
        [SerializeField] private GameObject explosionSparksVFX;
        [SerializeField] private AudioSource explosionAudio;

        [Networked] public float NetworkedRepairProgress { get; set; }
        [Networked] public NetworkBool NetworkedIsRepaired { get; set; }
        [Networked] public int NetworkedCurrentStage { get; set; }

        private float localRepairProgress = 0f;
        private bool localIsRepaired = false;
        private int localCurrentStage = 0;

        // QTE & Cooldown Timers
        private float nextQTETimer = 0f;
        private float failCooldownTimer = 0f; // Thời gian bị khóa sau khi chập điện
        private bool isQTEActive = false;

        public float RepairProgress
        {
            get => (Object != null && Object.IsValid) ? (float)NetworkedRepairProgress : localRepairProgress;
            set
            {
                if (Object != null && Object.IsValid)
                {
                    if (Runner != null && Runner.IsServer)
                        NetworkedRepairProgress = value;
                }
                else
                {
                    localRepairProgress = value;
                }
            }
        }

        public bool IsRepaired
        {
            get => (Object != null && Object.IsValid) ? (bool)NetworkedIsRepaired : localIsRepaired;
            set
            {
                if (Object != null && Object.IsValid)
                {
                    if (Runner != null && Runner.IsServer)
                        NetworkedIsRepaired = value;
                }
                else
                {
                    localIsRepaired = value;
                }
            }
        }

        public int CurrentStage
        {
            get => (Object != null && Object.IsValid) ? (int)NetworkedCurrentStage : localCurrentStage;
            set
            {
                if (Object != null && Object.IsValid)
                {
                    if (Runner != null && Runner.IsServer)
                        NetworkedCurrentStage = value;
                }
                else
                {
                    localCurrentStage = value;
                }
            }
        }

        private void Awake()
        {
            interactionType = InteractType.Hold;
            holdDuration = totalRepairTime;
            promptMessage = "Sửa Máy Phát Điện";
            ScheduleNextQTE();
        }

        private void ScheduleNextQTE()
        {
            nextQTETimer = UnityEngine.Random.Range(minQTEInterval, maxQTEInterval);
        }

        public override string GetInteractionPrompt(PlayerController player)
        {
            if (IsRepaired)
                return "Máy Phát Điện Đã Hoạt Động (100%)";

            if (failCooldownTimer > 0f)
                return $"Máy đang chập điện! ({failCooldownTimer:F1}s)";

            int percent = Mathf.RoundToInt((RepairProgress / totalRepairTime) * 100f);
            int stage = Mathf.Min(CurrentStage + 1, totalStages);
            return $"Giữ [E] Sửa Giai Đoạn {stage}/{totalStages} ({percent}%)";
        }

        public override bool CanInteract(PlayerController player)
        {
            if (IsRepaired) return false;
            if (failCooldownTimer > 0f) return false;
            return base.CanInteract(player);
        }

        public override void OnHoldProgress(PlayerController player, float progress)
        {
            if (IsRepaired || failCooldownTimer > 0f) return;

            // Tiến độ tăng dựa trên frame time thực tế thay vì reset
            float stageThreshold = (float)(CurrentStage + 1) / totalStages;
            float currentNormalized = RepairProgress / totalRepairTime;

            // Xử lý QTE timer khi người chơi đang giữ nút sửa
            if (!isQTEActive && QTEManager.Instance != null)
            {
                nextQTETimer -= Time.deltaTime;
                if (nextQTETimer <= 0f)
                {
                    TriggerQTE(player);
                }
            }

            // Tiến độ tăng đều
            RepairProgress = Mathf.Min(RepairProgress + Time.deltaTime, totalRepairTime);

            // Kiểm tra mốc Stage Checkpoint
            if (RepairProgress >= stageThreshold * totalRepairTime && CurrentStage < totalStages - 1)
            {
                CurrentStage++;
                Debug.Log($"[Generator] Đã hoàn thành và chốt mốc Stage {CurrentStage}/{totalStages}!");
            }

            // Tự động hoàn thành máy phát điện khi đạt 100%
            if (RepairProgress >= totalRepairTime && !IsRepaired)
            {
                IsRepaired = true;
                CurrentStage = totalStages;
                if (isQTEActive && QTEManager.Instance != null)
                {
                    QTEManager.Instance.CancelQTE();
                    isQTEActive = false;
                }
                Debug.Log("[Generator] Máy phát điện đã đạt 100% và HOÀN THÀNH thành công!");
            }
        }

        private void TriggerQTE(PlayerController player)
        {
            isQTEActive = true;
            float difficulty = 1.0f + (CurrentStage * 0.4f); // Càng stage cao QTE càng khó

            QTEManager.Instance.StartSkillCheck(difficulty, (result) =>
            {
                isQTEActive = false;
                ScheduleNextQTE();
                HandleQTEResult(player, result);
            });
        }

        private void HandleQTEResult(PlayerController player, QTEResult result)
        {
            float stageFloorProgress = ((float)CurrentStage / totalStages) * totalRepairTime;

            switch (result)
            {
                case QTEResult.Great:
                    // Thưởng 5% tiến độ
                    RepairProgress = Mathf.Min(RepairProgress + (greatBonusPercent * totalRepairTime), totalRepairTime);
                    Debug.Log("[Generator QTE] GREAT! +5% tiến độ!");

                    if (RepairProgress >= totalRepairTime && !IsRepaired)
                    {
                        IsRepaired = true;
                        CurrentStage = totalStages;
                        Debug.Log("[Generator] Máy phát điện đã đạt 100% và HOÀN THÀNH thành công!");
                    }
                    break;

                case QTEResult.Good:
                    Debug.Log("[Generator QTE] GOOD! Tiếp tục sửa.");
                    break;

                case QTEResult.Fail:
                    // Phạt: Tụt 8% nhưng không tụt quá mốc Stage checkpoint đã đạt
                    RepairProgress = Mathf.Max(RepairProgress - (failPenaltyPercent * totalRepairTime), stageFloorProgress);
                    failCooldownTimer = 2.5f; // Khóa 2.5s
                    TriggerExplosionFeedback();
                    Debug.LogWarning("[Generator QTE] FAIL! Máy nổ chập điện và phát tiếng động lớn!");
                    break;
            }
        }

        private void TriggerExplosionFeedback()
        {
            if (explosionSparksVFX != null)
            {
                explosionSparksVFX.SetActive(false);
                explosionSparksVFX.SetActive(true);
            }

            if (explosionAudio != null)
            {
                explosionAudio.Play();
            }

            // TODO: Báo tiếng ồn (Noise Ping) cho quái vật / Infected gần đó
        }

        public override void OnCancelInteract(PlayerController player)
        {
            if (isQTEActive && QTEManager.Instance != null)
            {
                QTEManager.Instance.CancelQTE();
                isQTEActive = false;
            }
            // Không tụt về 0! Giữ nguyên tiến độ đã sửa
        }

        public override void OnInteract(PlayerController player)
        {
            if (RepairProgress >= totalRepairTime)
            {
                IsRepaired = true;
                CurrentStage = totalStages;
                Debug.Log("[Generator] Đã hoàn thành 100% tất cả các giai đoạn sửa chữa!");
            }
        }

        public override void Render()
        {
            ApplyVisualAndAudioState();
            UpdateCooldown();
        }

        private void Update()
        {
            if (Object == null || !Object.IsValid)
            {
                ApplyVisualAndAudioState();
            }
            UpdateCooldown();
        }

        private void UpdateCooldown()
        {
            if (failCooldownTimer > 0f)
            {
                failCooldownTimer -= Time.deltaTime;
            }
        }

        private void ApplyVisualAndAudioState()
        {
            if (activeVFX != null)
            {
                activeVFX.SetActive(IsRepaired);
            }

            if (runningAudio != null)
            {
                if (IsRepaired && !runningAudio.isPlaying)
                {
                    runningAudio.Play();
                }
                else if (!IsRepaired && runningAudio.isPlaying)
                {
                    runningAudio.Stop();
                }
            }
        }
    }
}
