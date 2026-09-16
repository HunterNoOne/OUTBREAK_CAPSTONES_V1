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
        [Networked] public int ActiveRepairersCount { get; set; }
        [Networked] private float NetworkedFailCooldownTimer { get; set; }

        private float localRepairProgress = 0f;
        private bool localIsRepaired = false;
        private int localCurrentStage = 0;

        // QTE & Cooldown Timers
        private float nextQTETimer = 0f;
        private bool isQTEActive = false;
        private float noiseTimer = 0f; // Thêm timer cho tiếng ồn khi sửa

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

            if (NetworkedFailCooldownTimer > 0f)
                return $"Máy đang chập điện! ({NetworkedFailCooldownTimer:F1}s)";

            int percent = Mathf.RoundToInt((RepairProgress / totalRepairTime) * 100f);
            int stage = Mathf.Min(CurrentStage + 1, totalStages);
            return $"Giữ [E] Sửa Giai Đoạn {stage}/{totalStages} ({percent}%)";
        }

        public override bool CanInteract(PlayerController player)
        {
            if (IsRepaired) return false;
            if (NetworkedFailCooldownTimer > 0f) return false;
            if (player == null) return false;

            // Tính khoảng cách tới bề mặt gần nhất thay vì tâm (tương tự DoorInteractable)
            Vector3 playerPos = player.transform.position;
            float minDist = Vector3.Distance(transform.position, playerPos);

            Collider[] colliders = GetComponentsInChildren<Collider>();
            foreach (var c in colliders)
            {
                if (c != null && c.enabled)
                {
                    Vector3 closest = c.ClosestPoint(playerPos);
                    minDist = Mathf.Min(minDist, Vector3.Distance(closest, playerPos));
                }
            }

            return minDist <= Mathf.Max(maxInteractionDistance, 3.5f);
        }

        private readonly System.Collections.Generic.HashSet<PlayerRef> _activeRepairers = new System.Collections.Generic.HashSet<PlayerRef>();

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_StartRepairing(PlayerRef player)
        {
            ActiveRepairersCount++;
            _activeRepairers.Add(player);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_StopRepairing(PlayerRef player)
        {
            ActiveRepairersCount = Mathf.Max(0, ActiveRepairersCount - 1);
            _activeRepairers.Remove(player);
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;

            if (NetworkedFailCooldownTimer > 0f)
            {
                NetworkedFailCooldownTimer -= Runner.DeltaTime;
                return; // Blocks repair while in cooldown
            }

            // Kiểm tra xem người sửa có trang bị Găng Tay Tiệt Trùng không
            bool anyRepairerHasGloves = false;
            System.Collections.Generic.List<OUTBREAK.Game.PlayerState> gloveEquipments = null;

            foreach (var pRef in _activeRepairers)
            {
                if (Runner.TryGetPlayerObject(pRef, out var pObj) && pObj != null)
                {
                    var ps = pObj.GetComponent<OUTBREAK.Game.PlayerState>();
                    if (ps != null && (bool)ps.HasGlovesEquipped)
                    {
                        anyRepairerHasGloves = true;
                        if (gloveEquipments == null) gloveEquipments = new System.Collections.Generic.List<OUTBREAK.Game.PlayerState>();
                        gloveEquipments.Add(ps);
                    }
                }
            }

            if (ActiveRepairersCount > 0 && !NetworkedIsRepaired)
            {
                // Nếu người sửa đeo găng tay tiệt trùng: Khử hoàn toàn tiếng ồn sửa máy (Silent Repair)
                if (!anyRepairerHasGloves)
                {
                    noiseTimer += Runner.DeltaTime;
                    if (noiseTimer >= 0.1f)
                    {
                        noiseTimer = 0f;
                        Outbreak.Game.NoiseManager.Instance?.MakeNoise(transform.position, 20f, Outbreak.Game.NoiseType.GeneratorRepairing);
                    }
                }
                else
                {
                    noiseTimer = 0f; // Yên lặng tuyệt đối khi đeo găng tay tiệt trùng
                }
            }
            else
            {
                noiseTimer = 0f;
            }

            if (ActiveRepairersCount > 0 && !NetworkedIsRepaired)
            {
                // Multi-repair speed logic
                float multiplier = 1f;
                if (ActiveRepairersCount == 2) multiplier = 1.5f;
                else if (ActiveRepairersCount >= 3) multiplier = 2.0f;

                // Tăng 30% tốc độ sửa khi có găng tay tiệt trùng
                if (anyRepairerHasGloves)
                {
                    multiplier *= 1.3f;
                }

                float stageThreshold = (float)(NetworkedCurrentStage + 1) / totalStages;

                NetworkedRepairProgress = Mathf.Min(NetworkedRepairProgress + (Runner.DeltaTime * multiplier), totalRepairTime);

                if (NetworkedRepairProgress >= stageThreshold * totalRepairTime && NetworkedCurrentStage < totalStages - 1)
                {
                    NetworkedCurrentStage++;
                    Debug.Log($"[Generator] Đã hoàn thành và chốt mốc Stage {NetworkedCurrentStage}/{totalStages}!");
                }

                if (NetworkedRepairProgress >= totalRepairTime && !NetworkedIsRepaired)
                {
                    NetworkedIsRepaired = true;
                    NetworkedCurrentStage = totalStages;

                    // Tiêu hao găng tay tiệt trùng sau khi hoàn thành 1 máy
                    if (gloveEquipments != null)
                    {
                        foreach (var eq in gloveEquipments)
                        {
                            eq.ConsumeGloves();
                        }
                    }

                    // Notify TaskManager if it exists
                    if (Outbreak.Game.TaskManager.Instance != null)
                    {
                        Outbreak.Game.TaskManager.Instance.CompleteTask(1);
                    }
                    
                    Outbreak.Game.NoiseManager.Instance?.MakeNoise(transform.position, 40f, Outbreak.Game.NoiseType.GeneratorComplete);
                    Debug.Log("[Generator] Máy phát điện đã đạt 100% và HOÀN THÀNH thành công!");
                }
            }
        }

        public override void OnHoldProgress(PlayerController player, float progress)
        {
            if (IsRepaired || NetworkedFailCooldownTimer > 0f) return;

            // Handle QTE locally while repairing
            if (!isQTEActive && QTEManager.Instance != null)
            {
                nextQTETimer -= Time.deltaTime;
                if (nextQTETimer <= 0f)
                {
                    TriggerQTE(player);
                }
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
            // QTE results send an RPC to adjust progress securely on server
            RPC_SubmitQTEResult(result);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_SubmitQTEResult(QTEResult result)
        {
            if (NetworkedIsRepaired) return;

            float stageFloorProgress = ((float)NetworkedCurrentStage / totalStages) * totalRepairTime;

            switch (result)
            {
                case QTEResult.Great:
                    NetworkedRepairProgress = Mathf.Min(NetworkedRepairProgress + (greatBonusPercent * totalRepairTime), totalRepairTime);
                    Debug.Log("[Generator QTE] GREAT! +5% tiến độ!");

                    if (NetworkedRepairProgress >= totalRepairTime && !NetworkedIsRepaired)
                    {
                        NetworkedIsRepaired = true;
                        NetworkedCurrentStage = totalStages;
                        if (Outbreak.Game.TaskManager.Instance != null)
                        {
                            Outbreak.Game.TaskManager.Instance.CompleteTask(1);
                        }
                        
                        Outbreak.Game.NoiseManager.Instance?.MakeNoise(transform.position, 40f, Outbreak.Game.NoiseType.GeneratorComplete);
                        Debug.Log("[Generator] Máy phát điện đã đạt 100% và HOÀN THÀNH thành công!");
                    }
                    break;

                case QTEResult.Good:
                    Debug.Log("[Generator QTE] GOOD! Tiếp tục sửa.");
                    break;

                case QTEResult.Fail:
                    NetworkedRepairProgress = Mathf.Max(NetworkedRepairProgress - (failPenaltyPercent * totalRepairTime), stageFloorProgress);
                    NetworkedFailCooldownTimer = 2.5f; // Khóa 2.5s
                    RPC_TriggerExplosionFeedback();
                    Outbreak.Game.NoiseManager.Instance?.MakeNoise(transform.position, 30f, Outbreak.Game.NoiseType.GeneratorFail);
                    Debug.LogWarning("[Generator QTE] FAIL! Máy nổ chập điện và phát tiếng động lớn!");
                    break;
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_TriggerExplosionFeedback()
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
        }

        public override void OnCancelInteract(PlayerController player)
        {
            if (isQTEActive && QTEManager.Instance != null)
            {
                QTEManager.Instance.CancelQTE();
                isQTEActive = false;
            }
        }

        public override void OnInteract(PlayerController player)
        {
            // Only handled by server now via FixedUpdateNetwork completing the repair.
        }

        public override void Render()
        {
            ApplyVisualAndAudioState();
        }

        private void Update()
        {
            if (Object == null || !Object.IsValid)
            {
                ApplyVisualAndAudioState();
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
