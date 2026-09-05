using Fusion;
using UnityEngine;
using Outbreak.Game;

namespace Outbreak.Interaction
{
    public class EscapeDoorInteractable : NetworkInteractableObject
    {
        [Header("Animation Settings")]
        [SerializeField] private Animator animator;
        [SerializeField] private string openParamName = "IsOpen";

        [Networked] public NetworkBool NetworkedIsOpen { get; set; }

        private bool localIsOpen = false;

        public bool IsOpen
        {
            get => (Object != null && Object.IsValid) ? (bool)NetworkedIsOpen : localIsOpen;
            set
            {
                if (Object != null && Object.IsValid)
                {
                    if (Runner != null && Runner.IsServer)
                        NetworkedIsOpen = value;
                }
                else
                {
                    localIsOpen = value;
                }
            }
        }

        private void Awake()
        {
            interactionType = InteractType.Instant;
            promptMessage = "Mở Cửa Thoát Hiểm";
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }
        }

        public override string GetInteractionPrompt(PlayerController player)
        {
            if (EscapeManager.Instance == null) return "Lỗi: Không tìm thấy EscapeManager";

            if (!EscapeManager.Instance.IsEscapeAvailable)
            {
                int remaining = EscapeManager.Instance.RequiredGenerators - EscapeManager.Instance.RepairedGenerators;
                return $"Cửa Khóa. Cần sửa thêm {remaining} máy phát điện!";
            }

            return IsOpen ? "Đã Thoát Ra!" : "[E] Mở Cửa Thoát Hiểm";
        }

        public override bool CanInteract(PlayerController player)
        {
            if (IsOpen) return false;
            // Nếu Manager chưa sẵn sàng escape, vẫn cho phép target interact để hiển thị Prompt "Cửa Khóa"
            // nên ta không return false ở đây, trừ khi muốn ẩn hẳn prompt.
            // Nhưng thiết kế thông thường là cho hiện "Cửa Khóa" khi lại gần, vậy return true.
            return base.CanInteract(player);
        }

        public override void OnInteract(PlayerController player)
        {
            if (IsOpen) return;
            
            if (EscapeManager.Instance != null && EscapeManager.Instance.IsEscapeAvailable)
            {
                IsOpen = true;
                Debug.Log("[EscapeDoor] Người chơi đã mở Cửa Thoát Hiểm!");

                // Cập nhật lại prompt lập tức
                if (InteractionUI.Instance != null && player != null)
                {
                    InteractionUI.Instance.ShowPrompt(GetInteractionPrompt(player), false, 0f);
                }
            }
        }

        public override void Render()
        {
            if (animator != null)
            {
                animator.SetBool(openParamName, IsOpen);
            }
        }
    }
}
