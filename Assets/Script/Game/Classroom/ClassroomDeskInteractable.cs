using Fusion;
using UnityEngine;
using Outbreak.Interaction;

namespace Outbreak.Game.Classroom
{
    public class ClassroomDeskInteractable : NetworkBehaviour, IInteractable
    {
        [Networked]
        public PlayerRef OccupyingPlayer { get; set; }

        private ChangeDetector _changeDetector;

        public InteractType InteractionType => InteractType.Hold;
        public float HoldDuration => 1.0f; // 1 second to grab the seat

        // To snap the player precisely where they should sit/stand
        [SerializeField] private Transform sitPoint;

        public override void Spawned()
        {
            _changeDetector = GetChangeDetector(ChangeDetector.Source.SimulationState);
            if (ClassroomEventManager.Instance != null)
            {
                ClassroomEventManager.Instance.RegisterDesk(this);
            }
        }

        public override void Render()
        {
            foreach (var change in _changeDetector.DetectChanges(this))
            {
                switch (change)
                {
                    case nameof(OccupyingPlayer):
                        HandleOccupyingPlayerChanged();
                        break;
                }
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (ClassroomEventManager.Instance != null)
            {
                ClassroomEventManager.Instance.UnregisterDesk(this);
            }
        }

        public string GetInteractionPrompt(PlayerController player)
        {
            if (ClassroomEventManager.Instance == null || ClassroomEventManager.Instance.CurrentState != ClassroomEventManager.ClassroomState.DesksOpen)
                return ""; // Not active

            if (player.HasCompletedClassroomQuiz)
                return "Bạn đã hoàn thành bài kiểm tra";

            if (OccupyingPlayer != PlayerRef.None)
                return "Chỗ đã có người ngồi";

            return "Giữ phím để lấy bài kiểm tra";
        }

        public bool CanInteract(PlayerController player)
        {
            if (ClassroomEventManager.Instance == null || ClassroomEventManager.Instance.CurrentState != ClassroomEventManager.ClassroomState.DesksOpen)
                return false;

            if (player.HasCompletedClassroomQuiz)
                return false;

            // Cannot interact if someone is already here
            if (OccupyingPlayer != PlayerRef.None)
                return false;

            if (player.IsSeated) return false;

            return true;
        }

        public void OnInteract(PlayerController player)
        {
            // OnInteract is already invoked via RPC_TriggerInteractNetwork which runs on StateAuthority.
            if (OccupyingPlayer == PlayerRef.None && Object.HasStateAuthority)
            {
                OccupyingPlayer = player.Object.InputAuthority;
                Debug.Log($"[ClassroomDesk] {player.Object.InputAuthority} đã giành được ghế tại {gameObject.name}");
            }
        }


        private void HandleOccupyingPlayerChanged()
        {
            if (OccupyingPlayer != PlayerRef.None)
            {
                // Find the player object and lock them
                var players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
                foreach (var p in players)
                {
                    if (p.Object.InputAuthority == OccupyingPlayer)
                    {
                        // Lock the player to the desk
                        p.IsSeated = true;

                        // Optional: Teleport them strictly to the desk visual location.
                        if (sitPoint != null && p.Object.HasStateAuthority)
                        {
                            p.transform.position = sitPoint.position;
                            p.transform.rotation = sitPoint.rotation;
                        }

                        // Set reference to desk on player so they can leave it
                        p.CurrentDesk = this;

                        // If it's the local player, we need to handle their local input/UI
                        if (p.Object.InputAuthority == Runner.LocalPlayer)
                        {
                            Debug.Log("Bạn đã ngồi! Mở bài kiểm tra...");
                            
                            QuizUIController quizUI = QuizUIController.Instance;
                            if (quizUI == null) quizUI = FindFirstObjectByType<QuizUIController>(FindObjectsInactive.Include);
                            
                            if (quizUI != null)
                            {
                                quizUI.gameObject.SetActive(true);
                                quizUI.OpenQuiz(p, "");
                            }
                        }

                        break;
                    }
                }
            }
        }

        public void OnHoldProgress(PlayerController player, float progress)
        {
        }

        public void OnCancelInteract(PlayerController player)
        {
        }

        // Called to free up the seat when ESC is pressed
        public void ReleaseSeat(PlayerRef releasingPlayer)
        {
            if (!Object.HasStateAuthority) return;
            if (OccupyingPlayer == releasingPlayer)
            {
                OccupyingPlayer = PlayerRef.None;
                Debug.Log($"[ClassroomDesk] {releasingPlayer} đã rời ghế tại {gameObject.name}");
            }
        }
    }
}
