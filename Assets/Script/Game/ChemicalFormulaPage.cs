using Outbreak.Interaction;
using Outbreak.Inventory;
using OUTBREAK.Game;
using UnityEngine;

namespace Outbreak.Game
{
    public sealed class ChemicalFormulaPage : MonoBehaviour, IInteractable
    {
        [SerializeField] private ChemicalMixingStation station;
        [SerializeField] private Texture2D pageTexture;

        public Texture2D PageTexture => pageTexture;

        public InteractType InteractionType => InteractType.Instant;
        public float HoldDuration => 0f;

        public string GetInteractionPrompt(PlayerController player)
        {
            if (PlayerHasFragment3OrComplete(player))
                return "[E] Đọc lại Phiếu 3/3 (đã có trong túi)";

            var taskObj = GetComponent<GameTaskObject>() ?? GetComponentInParent<GameTaskObject>() ?? GetComponentInChildren<GameTaskObject>();
            if (taskObj != null && taskObj.assignedAct != MatchAct.Lobby && taskObj.assignedAct != MatchAct.All)
            {
                if (TaskManager.Instance != null && TaskManager.Instance.CurrentAct < taskObj.assignedAct)
                    return $"[Khoá] Cần tiến vào {TaskManager.Instance.GetActTitle(taskObj.assignedAct)}";
            }

            return "[E] Nhặt Mảnh Phiếu Công Thức 3/3";
        }

        public bool CanInteract(PlayerController player)
        {
            if (station == null || player == null) return false;
            // Đã có trong túi → vẫn đọc lại; chưa nhặt mà station đã lấy hết → khóa.
            if (!PlayerHasFragment3OrComplete(player) && station.HasCollectedMissingPage)
                return false;

            if (!PlayerHasFragment3OrComplete(player))
            {
                var taskObj = GetComponent<GameTaskObject>() ?? GetComponentInParent<GameTaskObject>() ?? GetComponentInChildren<GameTaskObject>();
                if (taskObj != null && taskObj.assignedAct != MatchAct.Lobby && taskObj.assignedAct != MatchAct.All)
                {
                    if (TaskManager.Instance != null && TaskManager.Instance.CurrentAct < taskObj.assignedAct)
                        return false;
                }
            }

            PlayerState state = player.GetComponent<PlayerState>();
            if (state == null || !state.IsNetworkReady
                || (!state.IsSurvivor && !state.IsDCA) || state.IsIncapacitated)
                return false;

            Collider hitbox = GetComponent<Collider>();
            Vector3 nearest = hitbox != null ? hitbox.ClosestPoint(player.transform.position) : transform.position;
            return Vector3.Distance(player.transform.position, nearest) <= 4f;
        }

        public void OnInteract(PlayerController player)
        {
            if (!CanInteract(player) || !player.HasInputAuthority) return;
            station.RequestCollectFormulaFragment(player, 3);
            station.OpenFormulaLocal(player, 3, pageTexture, canCollectPage: false);

            var taskObj = GetComponent<GameTaskObject>() ?? GetComponentInParent<GameTaskObject>() ?? GetComponentInChildren<GameTaskObject>();
            if (taskObj != null && !taskObj.IsCompleted)
            {
                taskObj.ReportComplete();
            }
        }

        public void OnHoldProgress(PlayerController player, float progress) { }
        public void OnCancelInteract(PlayerController player) { }

        private void Update()
        {
            if (station == null) return;

            bool visible = !station.HasCollectedMissingPage;
            foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
                renderer.enabled = visible;

            Collider interactionCollider = GetComponent<Collider>();
            if (interactionCollider != null)
                interactionCollider.enabled = visible;

            if (!visible)
            {
                var taskObj = GetComponent<GameTaskObject>() ?? GetComponentInParent<GameTaskObject>() ?? GetComponentInChildren<GameTaskObject>();
                if (taskObj != null && !taskObj.IsCompleted)
                {
                    taskObj.ReportComplete();
                }
            }
        }

        private static bool PlayerHasFragment3OrComplete(PlayerController player)
        {
            InventoryManager inventory = player != null ? player.Inventory : null;
            if (inventory == null) return false;
            return inventory.HasItem(Mg4FormulaItems.Frag3)
                   || inventory.HasItem(Mg4FormulaItems.Complete);
        }
    }
}
