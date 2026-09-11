using Fusion;
using UnityEngine;

namespace Outbreak.Interaction
{
    public class FuelGeneratorInteractable : NetworkInteractableObject
    {
        [Header("Fuel Settings")]
        [SerializeField] private string requiredItemId = "item_energy";
        [SerializeField] private int maxFuelNeeded = 3;

        [Header("Visual & Audio Feedback")]
        [SerializeField] private GameObject activeVFX;
        [SerializeField] private AudioSource runningAudio;
        [SerializeField] private AudioSource insertFuelAudio;

        [Networked] public int NetworkedCurrentFuel { get; set; }
        [Networked] public NetworkBool NetworkedIsRepaired { get; set; }

        private int localCurrentFuel = 0;
        private bool localIsRepaired = false;

        public int CurrentFuel
        {
            get => (Object != null && Object.IsValid) ? (int)NetworkedCurrentFuel : localCurrentFuel;
            set
            {
                if (Object != null && Object.IsValid)
                {
                    if (Runner != null && Runner.IsServer)
                        NetworkedCurrentFuel = value;
                }
                else
                {
                    localCurrentFuel = value;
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

        private void Awake()
        {
            interactionType = InteractType.Instant;
            promptMessage = "Nạp Năng Lượng";
        }

        public override string GetInteractionPrompt(PlayerController player)
        {
            if (IsRepaired)
                return "Máy Phát Điện Đã Hoạt Động (100%)";

            if (player == null || player.Inventory == null)
                return "Cần Năng Lượng";

            // Kiểm tra xem người chơi có vật phẩm không
            if (player.Inventory.HasItem(requiredItemId, out int _))
            {
                return $"[E] Nạp Năng Lượng ({CurrentFuel}/{maxFuelNeeded})";
            }
            else
            {
                return $"Thiếu vật phẩm: Năng Lượng ({CurrentFuel}/{maxFuelNeeded})";
            }
        }

        public override bool CanInteract(PlayerController player)
        {
            if (IsRepaired) return false;
            if (player == null) return false;

            // Kiểm tra khoảng cách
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

        public override void OnInteract(PlayerController player)
        {
            if (IsRepaired) return;
            if (player == null || player.Inventory == null) return;

            // Kiểm tra xem người chơi có đủ vật phẩm không
            if (player.Inventory.HasItem(requiredItemId, out int itemIndex))
            {
                // Gọi tiêu hao vật phẩm từ phía client, vì InventoryManager xử lý HasStateAuthority hoặc RPC nội bộ
                // Nhưng InventoryManager.ConsumeItem yêu cầu StateAuthority, nên PlayerController (client) phải gửi RPC nếu muốn trừ
                // Tạm thời ConsumeItem trong InventoryManager đang check HasStateAuthority.
                // Để đảm bảo trừ đúng, ta có thể gọi ConsumeItem, nhưng do Inventory thường thuộc về Player (client input auth), server state auth
                // Cần 1 RPC từ Client lên Server để trừ item và thêm fuel.
                
                RPC_SubmitFuel(player.Object.Id);
            }
        }

        [Rpc(RpcSources.InputAuthority | RpcSources.StateAuthority, RpcTargets.StateAuthority)]
        public void RPC_SubmitFuel(NetworkId playerId)
        {
            if (NetworkedIsRepaired) return;

            // Tìm player
            var playerObj = Runner.FindObject(playerId);
            if (playerObj == null) return;

            var pController = playerObj.GetComponent<PlayerController>();
            if (pController == null || pController.Inventory == null) return;

            // Server kiểm tra lại lần nữa xem player có vật phẩm không
            if (pController.Inventory.HasItem(requiredItemId, out int itemIndex))
            {
                // Trừ vật phẩm
                pController.Inventory.ConsumeItem(itemIndex, 1);

                // Thêm nhiên liệu
                NetworkedCurrentFuel++;

                // Bật âm thanh nạp (RPC ra các client khác)
                RPC_PlayInsertFuelSound();

                Debug.Log($"[FuelGenerator] Đã nạp 1 {requiredItemId}. Hiện tại: {NetworkedCurrentFuel}/{maxFuelNeeded}");

                if (NetworkedCurrentFuel >= maxFuelNeeded)
                {
                    NetworkedIsRepaired = true;

                    // Thông báo hoàn thành nhiệm vụ
                    if (Outbreak.Game.TaskManager.Instance != null)
                    {
                        // Giả sử task ID = 2 (tùy chỉnh lại tùy logic TaskManager của bạn)
                        Outbreak.Game.TaskManager.Instance.CompleteTask(2);
                    }

                    Outbreak.Game.NoiseManager.Instance?.MakeNoise(transform.position, 40f, Outbreak.Game.NoiseType.GeneratorComplete);
                    Debug.Log("[FuelGenerator] Máy phát điện đã nạp đủ và HOÀN THÀNH thành công!");
                }
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_PlayInsertFuelSound()
        {
            if (insertFuelAudio != null)
            {
                insertFuelAudio.Play();
            }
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
