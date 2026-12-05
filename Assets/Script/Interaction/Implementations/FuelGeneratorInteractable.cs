using System.Collections.Generic;
using Fusion;
using UnityEngine;
using Outbreak.Game;
using Outbreak.Minimap;
using OUTBREAK.Game;

namespace Outbreak.Interaction
{
    public class FuelGeneratorInteractable : NetworkInteractableObject, ITaskRequirementProvider
    {
        [Header("Fuel Settings")]
        [SerializeField] private string requiredItemId = "item_energy";
        [SerializeField] private int maxFuelNeeded = 3;
        [SerializeField] private float fuelDurationSeconds = 180f;

        [Header("Visual & Audio Feedback")]
        [SerializeField] private GameObject activeVFX;
        [SerializeField] private AudioSource runningAudio;
        [SerializeField] private AudioSource insertFuelAudio;
        [SerializeField] private SupplyCrateGuide supplyCrateGuide;

        [Networked] public int NetworkedTotalFuelAdded { get; set; }
        [Networked] public NetworkBool NetworkedQuestCompleted { get; set; }
        [Networked] public TickTimer NetworkedFuelTimer { get; set; }
        [Networked] public NetworkBool NetworkedIsBroken { get; set; }
        [Networked] public TickTimer NetworkedBrokenTimer { get; set; }
        [Networked] public TickTimer NetworkedSabotageCooldown { get; set; }

        public const float SabotageCooldownSeconds = 60f;
        public const float BrokenDurationSeconds = 120f;
        public const float RepairHoldSeconds = 10f;
        public const float PowerCutExp = 15f;

        public bool IsRunning => (Object != null && Object.IsValid && Runner != null) && !IsBroken && NetworkedFuelTimer.IsRunning && !NetworkedFuelTimer.Expired(Runner);

        public bool IsBroken => (Object != null && Object.IsValid) && (bool)NetworkedIsBroken;

        public bool QuestCompleted => (Object != null && Object.IsValid) && (bool)NetworkedQuestCompleted;

        public float SabotageCooldownRemaining => (Object != null && Object.IsValid && Runner != null && NetworkedSabotageCooldown.IsRunning)
            ? (NetworkedSabotageCooldown.RemainingTime(Runner) ?? 0f)
            : 0f;

        private bool _lastRunningState = false;
        private GameObject _brokenVfxInstance;

        public const float SabotageHoldSeconds = Outbreak.Infected.InfectedSabotage.Duration; // 2.7s (3 nhát chém)

        public override InteractType InteractionType
        {
            get
            {
                PlayerState local = PlayerState.FindLocalPlayer();
                if (local != null && local.IsInfected)
                {
                    // Infected giữ E để đập phá (giống E-Box)
                    return InteractType.Hold;
                }
                // Survivor / DCA: Nếu máy đang hỏng thì Giữ P trong 10s (Hold)
                if (IsBroken)
                {
                    return InteractType.Hold;
                }
                return InteractType.Instant;
            }
        }

        public override float HoldDuration
        {
            get
            {
                PlayerState local = PlayerState.FindLocalPlayer();
                if (local != null && local.IsInfected)
                    return SabotageHoldSeconds;
                return RepairHoldSeconds;
            }
        }

        public bool HasMissingRequiredItems(PlayerController player, out IReadOnlyList<string> missingItemIds)
        {
            missingItemIds = null;
            if (IsBroken || string.IsNullOrEmpty(requiredItemId))
                return false;

            bool needsFuel = !QuestCompleted || !IsRunning;
            if (!needsFuel)
                return false;

            if (player != null && player.Inventory != null && player.Inventory.HasItem(requiredItemId, out int _))
                return false;

            missingItemIds = new[] { requiredItemId };
            return true;
        }

        private void Awake()
        {
            interactionType = InteractType.Instant;
            promptMessage = "Add Fuel";
            if (supplyCrateGuide == null) supplyCrateGuide = GetComponent<SupplyCrateGuide>();
        }

        public override string GetInteractionPrompt(PlayerController player)
        {
            PlayerInteractionDetector.TryResolveActor(player, out PlayerState state, out _, out bool stunned, out _);
            if (state == null) state = PlayerState.FindLocalPlayer();

            if (state != null && state.IsInfected)
            {
                // Nếu máy chưa nạp than hoặc đang hỏng thì không xuất hiện prompt
                if (stunned || state.IsIncapacitated)
                    return string.Empty;

                if (IsBroken)
                    return string.Empty;

                if (!IsSpawnedAndRunning())
                    return string.Empty;

                if (SabotageCooldownRemaining > 0f)
                    return $"\u23f3 Generator protected ({Mathf.CeilToInt(SabotageCooldownRemaining)}s)";

                return "Hold [E] Sabotage Generator (+15 EXP)";
            }

            // Survivor / DCA
            if (IsBroken)
            {
                float left = (Runner != null) ? (NetworkedBrokenTimer.RemainingTime(Runner) ?? 0f) : 0f;
                return $"Repair Generator ({FormatTime(left)})";
            }

            bool running = IsRunning;
            float remaining = (running && Runner != null) ? (NetworkedFuelTimer.RemainingTime(Runner) ?? 0f) : 0f;

            if (!QuestCompleted)
            {
                // Giai đoạn nạp quest
                int filled = (Object != null && Object.IsValid) ? Mathf.Min((int)NetworkedTotalFuelAdded, maxFuelNeeded) : 0;
                if (player?.Inventory?.HasItem(requiredItemId, out int _) == true)
                    return $"[E] Add Fuel ({filled}/{maxFuelNeeded})";
                if (supplyCrateGuide != null && supplyCrateGuide.HasCrates)
                    return $"[E] Missing Fuel — Locate Supply ({filled}/{maxFuelNeeded})";
                return $"Requires '{requiredItemId}' ({filled}/{maxFuelNeeded})";
            }
            else
            {
                // Giai đoạn duy trì
                if (running)
                {
                    string timeStr = FormatTime(remaining);
                    if (player?.Inventory?.HasItem(requiredItemId, out int _) == true)
                        return $"[E] Add Fuel ({timeStr} remaining)";
                    else
                        return $"Power Active — {timeStr} left";
                }
                else
                {
                    if (player?.Inventory?.HasItem(requiredItemId, out int _) == true)
                        return $"⚠ OUT OF POWER — [E] Add Fuel!";
                    if (supplyCrateGuide != null && supplyCrateGuide.HasCrates)
                        return $"⚠ OUT OF POWER — [E] Locate Supply!";
                    return $"⚠ OUT OF POWER — Requires '{requiredItemId}'!";
                }
            }
        }

        public override bool CanInteract(PlayerController player)
        {
            PlayerInteractionDetector.TryResolveActor(player, out PlayerState state, out _, out bool stunned, out _);
            if (state == null) state = PlayerState.FindLocalPlayer();

            if (state != null && state.IsInfected)
            {
                return !state.IsIncapacitated && !stunned && IsSpawnedAndRunning() && !IsBroken && SabotageCooldownRemaining <= 0f;
            }

            if (player == null)
            {
                if (IsBroken) return state != null ? (!state.IsIncapacitated && !stunned) : true;
                return false;
            }

            // Nếu máy đang hỏng: Survivor/DCA có thể tương tác giữ P 10s để sửa
            if (IsBroken)
            {
                return state != null ? (!state.IsIncapacitated && !stunned) : true;
            }

            if (player.Inventory == null) return false;

            // Luôn cho phép nạp nếu có item, kể cả sau quest (để duy trì điện)
            var taskObj = GetComponent<Outbreak.Game.GameTaskObject>();
            if (taskObj != null && !taskObj.IsTaskActive && !NetworkedQuestCompleted)
            {
                // Nếu đang ở Hồi 1 thì máy cấp điện luôn hợp lệ
                if (TaskManager.Instance != null && TaskManager.Instance.CurrentAct != MatchAct.Act1_Power)
                    return false;
            }

            if (!player.Inventory.HasItem(requiredItemId, out int _))
            {
                bool needsFuel = !NetworkedQuestCompleted || !IsRunning;
                return needsFuel && supplyCrateGuide != null && supplyCrateGuide.HasCrates;
            }
            // Không nạp khi đang còn nhiều thời gian (chỉ áp dụng sau khi quest hoàn thành)
            if (NetworkedQuestCompleted)
            {
                float remaining = NetworkedFuelTimer.IsRunning ? (NetworkedFuelTimer.RemainingTime(Runner) ?? 0f) : 0f;
                if (remaining > fuelDurationSeconds * 0.8f) return false; // Chỉ cho nạp khi còn dưới 80%
            }
            return true;
        }

        public override void OnInteract(PlayerController player)
        {
            PlayerInteractionDetector.TryResolveActor(player, out PlayerState state, out NetworkObject actor, out bool stunned, out _);
            if (state == null) state = PlayerState.FindLocalPlayer();
            NetworkId callerId = actor != null ? actor.Id : (player != null && player.Object != null ? player.Object.Id : (state != null && state.Object != null ? state.Object.Id : default));

            if (state != null && state.IsInfected)
            {
                if (!state.IsIncapacitated && !stunned && IsSpawnedAndRunning() && !IsBroken && SabotageCooldownRemaining <= 0f)
                {
                    RPC_SabotageByInfected(callerId);
                }
                return;
            }

            if (IsBroken)
            {
                if (callerId.IsValid)
                {
                    RPC_RepairBySurvivor(callerId);
                }
                return;
            }

            if (player != null && player.Inventory != null && !player.Inventory.HasItem(requiredItemId, out int _))
            {
                if (supplyCrateGuide != null && supplyCrateGuide.HasCrates)
                {
                    if (Object != null && Object.IsValid && HasStateAuthority && player.Object != null && player.Object.IsValid)
                        RPC_ActivateSupplyGuide(player.Object.InputAuthority);
                    else
                        supplyCrateGuide.ActivateGuide(player, requiredItemId);
                }
                return;
            }

            if (player == null || player.Inventory == null) return;
            if (!player.Inventory.HasItem(requiredItemId, out int _)) return;

            RPC_SubmitFuel(player.Object.Id);
        }

        public void TriggerSabotage()
        {
            if (Object != null && Object.IsValid)
            {
                if (HasStateAuthority)
                {
                    NetworkedIsBroken = true;
                    NetworkedBrokenTimer = TickTimer.CreateFromSeconds(Runner, BrokenDurationSeconds);
                    NetworkedFuelTimer = TickTimer.None;
                }
                else
                {
                    RPC_SabotageByInfected(default);
                }
            }
            NoiseManager.Instance?.MakeNoise(transform.position, 40f, NoiseType.GeneratorFail);
            Debug.Log("[FuelGenerator] Đã kích hoạt phá hoại máy cấp điện! Máy hỏng trong 120s.");
        }

        public void TriggerRepair()
        {
            if (Object != null && Object.IsValid)
            {
                if (HasStateAuthority)
                {
                    NetworkedIsBroken = false;
                    NetworkedBrokenTimer = TickTimer.None;
                    // Nạp sẵn 1 lượng than để máy nổ máy chạy lại ngay lập tức
                    NetworkedFuelTimer = TickTimer.CreateFromSeconds(Runner, fuelDurationSeconds);
                }
                else
                {
                    RPC_RepairBySurvivor(default);
                }
            }
            NoiseManager.Instance?.MakeNoise(transform.position, 35f, NoiseType.GeneratorComplete);
            Debug.Log("[FuelGenerator] Đã sửa máy cấp điện thành công và cấp điện trở lại!");
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_ActivateSupplyGuide([RpcTarget] PlayerRef target)
        {
            if (supplyCrateGuide == null) return;
            PlayerController localController = PlayerState.FindLocalPlayer(Runner)?.GetComponent<PlayerController>();
            supplyCrateGuide.ActivateGuide(localController, requiredItemId);
        }

        [Rpc(RpcSources.InputAuthority | RpcSources.StateAuthority, RpcTargets.StateAuthority)]
        public void RPC_SabotageByInfected(NetworkId infectedId)
        {
            if (!HasStateAuthority) return;
            if (!IsSpawnedAndRunning() || IsBroken || SabotageCooldownRemaining > 0f) return;

            NetworkedIsBroken = true;
            NetworkedBrokenTimer = TickTimer.CreateFromSeconds(Runner, BrokenDurationSeconds);
            NetworkedFuelTimer = TickTimer.None; // Xả hết nhiên liệu than

            if (Runner.TryFindObject(infectedId, out NetworkObject infObj))
            {
                var infState = infObj.GetComponent<PlayerState>();
                if (infState != null)
                {
                    infState.AddEvolutionPoints(PowerCutExp);
                }
            }

            NoiseManager.Instance?.MakeNoise(transform.position, 40f, NoiseType.GeneratorFail);
            Debug.Log("[FuelGenerator] Infected đã phá hoại máy cấp điện! Máy hỏng trong 120s.");
        }

        [Rpc(RpcSources.InputAuthority | RpcSources.StateAuthority, RpcTargets.StateAuthority)]
        public void RPC_RepairBySurvivor(NetworkId survivorId)
        {
            if (!HasStateAuthority) return;
            if (!IsBroken) return;

            NetworkedIsBroken = false;
            NetworkedBrokenTimer = TickTimer.None;
            NetworkedFuelTimer = TickTimer.None; // Sửa xong máy hết hỏng, cần nạp lại Than
            NetworkedSabotageCooldown = TickTimer.CreateFromSeconds(Runner, SabotageCooldownSeconds);

            NoiseManager.Instance?.MakeNoise(transform.position, 35f, NoiseType.GeneratorComplete);
            Debug.Log("[FuelGenerator] Survivor/DCA đã sửa xong máy cấp điện! Cần nạp than để phát điện trở lại.");
        }

        public override void FixedUpdateNetwork()
        {
            if (HasStateAuthority)
            {
                if (NetworkedIsBroken && NetworkedBrokenTimer.Expired(Runner))
                {
                    NetworkedIsBroken = false;
                    NetworkedBrokenTimer = TickTimer.None;
                    NetworkedFuelTimer = TickTimer.None;
                    NetworkedSabotageCooldown = TickTimer.CreateFromSeconds(Runner, SabotageCooldownSeconds);
                    Debug.Log("[FuelGenerator] Đã hết 120s hỏng hóc! Máy cấp điện kết thúc hỏng và chờ nạp lại Than.");
                }
            }
        }

        private bool IsSpawnedAndRunning()
        {
            return Object != null && Object.IsValid && IsRunning;
        }

        [Rpc(RpcSources.InputAuthority | RpcSources.StateAuthority, RpcTargets.StateAuthority)]
        public void RPC_SubmitFuel(NetworkId playerId)
        {
            if (IsBroken) return; // Không cho nạp khi máy đang hỏng

            var playerObj = Runner.FindObject(playerId);
            if (playerObj == null) return;

            var pController = playerObj.GetComponent<PlayerController>();
            if (pController == null || pController.Inventory == null) return;

            if (!pController.Inventory.HasItem(requiredItemId, out int itemIndex)) return;

            bool wasRunning = IsRunning;
            int fuelBefore = NetworkedTotalFuelAdded;

            // Trừ item
            pController.Inventory.ConsumeItem(itemIndex, 1);
            NetworkedTotalFuelAdded++;

            // Gia hạn timer (cộng thêm thời gian)
            float currentRemaining = NetworkedFuelTimer.IsRunning ? (NetworkedFuelTimer.RemainingTime(Runner) ?? 0f) : 0f;
            NetworkedFuelTimer = TickTimer.CreateFromSeconds(Runner, currentRemaining + fuelDurationSeconds);

            RPC_PlayInsertFuelSound();

            Debug.Log($"[FuelGenerator] Nạp thêm 1 {requiredItemId}. Tổng: {NetworkedTotalFuelAdded}. Điện còn: {currentRemaining + fuelDurationSeconds:F0}s");

            bool powerRestored = !wasRunning && fuelBefore > 0;

            // Hoàn thành quest lần đầu
            if (!NetworkedQuestCompleted && NetworkedTotalFuelAdded >= maxFuelNeeded)
            {
                NetworkedQuestCompleted = true;

                var taskObj = GetComponent<Outbreak.Game.GameTaskObject>();
                taskObj?.ReportComplete();

                Outbreak.Game.PowerGridManager.Instance?.EvaluateGrid();

                if (!powerRestored)
                    Outbreak.Game.NoiseManager.Instance?.MakeNoise(transform.position, 40f, Outbreak.Game.NoiseType.GeneratorComplete);
                Debug.Log("[FuelGenerator] ✅ Nhiệm vụ cấp điện hoàn thành! Điện được bật lần đầu.");
            }

            if (powerRestored)
                Outbreak.Game.NoiseManager.Instance?.MakeNoise(transform.position, 40f, Outbreak.Game.NoiseType.PowerRestored);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_PlayInsertFuelSound()
        {
            if (insertFuelAudio != null) insertFuelAudio.Play();
        }

        public override void Render()
        {
            SyncPowerState();
        }

        private void Update()
        {
            // Chỉ gọi SyncPowerState khi Object đã được Spawned (Valid)
            if (Object != null && Object.IsValid)
                SyncPowerState();
        }

        private void EnsureBrokenVfx()
        {
            if (_brokenVfxInstance != null) return;

            Transform existing = transform.Find("BrokenSparksVFX");
            if (existing != null)
            {
                _brokenVfxInstance = existing.gameObject;
                return;
            }

            _brokenVfxInstance = new GameObject("BrokenSparksVFX");
            _brokenVfxInstance.transform.SetParent(transform, false);
            _brokenVfxInstance.transform.localPosition = new Vector3(0f, 1.0f, 0f);

            var ps = _brokenVfxInstance.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.35f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.12f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.2f, 0.85f, 1f, 1f), new Color(1f, 0.95f, 0.4f, 1f));
            main.maxParticles = 50;

            var emission = ps.emission;
            emission.rateOverTime = 25f;
            emission.SetBursts(new[]
            {
                new ParticleSystem.Burst(0.15f, 10, 20),
                new ParticleSystem.Burst(0.7f, 15, 25)
            });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.9f, 0.5f, 0.9f);

            var renderer = _brokenVfxInstance.GetComponent<ParticleSystemRenderer>();
            Shader s = Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
            if (s != null)
            {
                renderer.material = new Material(s);
            }

            var lightObj = new GameObject("SparkLight");
            lightObj.transform.SetParent(_brokenVfxInstance.transform, false);
            var light = lightObj.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.3f, 0.85f, 1f);
            light.range = 3.5f;
            light.intensity = 2.5f;

            _brokenVfxInstance.SetActive(false);
        }

        private void SyncPowerState()
        {
            // Guard: chỉ truy cập Networked property khi đã Spawned
            if (Object == null || !Object.IsValid) return;

            bool running = IsRunning;
            bool broken = IsBroken;

            // Broken Spark VFX
            EnsureBrokenVfx();
            if (_brokenVfxInstance != null)
            {
                if (_brokenVfxInstance.activeSelf != broken)
                {
                    _brokenVfxInstance.SetActive(broken);
                    var ps = _brokenVfxInstance.GetComponent<ParticleSystem>();
                    if (ps != null)
                    {
                        if (broken) ps.Play();
                        else ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    }
                }
            }

            // Normal active VFX & Audio
            if (activeVFX != null) activeVFX.SetActive(running && !broken);
            if (runningAudio != null)
            {
                if (running && !broken && !runningAudio.isPlaying) runningAudio.Play();
                else if ((!running || broken) && runningAudio.isPlaying) runningAudio.Stop();
            }

            // Cập nhật trạng thái cho PowerGridManager khi trạng thái cấp nhiên liệu thay đổi
            if (running != _lastRunningState)
            {
                _lastRunningState = running;
                if (PowerGridManager.Instance != null)
                {
                    PowerGridManager.Instance.IsMainGeneratorOnline = running;
                }
            }
        }

        private static string FormatTime(float seconds)
        {
            int m = Mathf.FloorToInt(seconds / 60);
            int s = Mathf.FloorToInt(seconds % 60);
            return m > 0 ? $"{m}m{s:D2}s" : $"{s}s";
        }
    }
}
