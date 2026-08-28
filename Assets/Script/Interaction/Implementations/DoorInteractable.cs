using Fusion;
using UnityEngine;

namespace Outbreak.Interaction
{
    public class DoorInteractable : NetworkInteractableObject
    {
        [Header("Door Settings")]
        [SerializeField] private Transform doorHinge;
        [SerializeField] private Vector3 openEulerAngles = new Vector3(0f, 90f, 0f);
        [SerializeField] private Vector3 closedEulerAngles = Vector3.zero;
        [SerializeField] private float smoothSpeed = 8f;

        [Networked] public NetworkBool NetworkedIsOpen { get; set; }
        [Networked] public NetworkBool NetworkedIsLocked { get; set; }

        private bool localIsOpen = false;
        private bool localIsLocked = false;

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

        public bool IsLocked
        {
            get => (Object != null && Object.IsValid) ? (bool)NetworkedIsLocked : localIsLocked;
            set
            {
                if (Object != null && Object.IsValid)
                {
                    if (Runner != null && Runner.IsServer)
                        NetworkedIsLocked = value;
                }
                else
                {
                    localIsLocked = value;
                }
            }
        }

        private void Awake()
        {
            interactionType = InteractType.Instant;
            if (doorHinge == null) doorHinge = transform;
        }

        public override string GetInteractionPrompt(PlayerController player)
        {
            if (IsLocked)
                return "Cửa đã bị khóa!";

            return IsOpen ? "[E] Đóng Cửa" : "[E] Mở Cửa";
        }

        public override bool CanInteract(PlayerController player)
        {
            if (IsLocked) return false;
            return base.CanInteract(player);
        }

        public override void OnInteract(PlayerController player)
        {
            IsOpen = !IsOpen;
            Debug.Log($"[Door] Trạng thái cửa thay đổi: {(IsOpen ? "Mở" : "Đóng")}");
        }

        public override void Render()
        {
            Vector3 targetRot = IsOpen ? openEulerAngles : closedEulerAngles;
            float dt = Runner != null ? Runner.DeltaTime : Time.deltaTime;
            doorHinge.localRotation = Quaternion.Slerp(doorHinge.localRotation, Quaternion.Euler(targetRot), dt * smoothSpeed);
        }
    }
}
