using System;
using System.Collections.Generic;
using Fusion;
using UnityEngine;
using Outbreak.Game; // for QuizUIController, etc

namespace Outbreak.Game.Classroom
{
    public class ClassroomEventManager : NetworkBehaviour
    {
        public static ClassroomEventManager Instance { get; private set; }

        public enum ClassroomState
        {
            WaitingForMatchStart,
            Delaying,    // 10s delay before event
            Active,      // 30s event running
            Finished     // Event done
        }

        [Networked] public ClassroomState CurrentState { get; set; }
        [Networked] public TickTimer StateTimer { get; set; }
        
        [Networked] public NetworkBool IsLockedIn { get; set; } // Set to true when <= 5s left

        public Action<ClassroomState, float> OnStateUpdated;
        public Action OnEventStarted;
        public Action OnEventFinished;

        // Configuration
        private const float START_DELAY = 10f;
        private const float EVENT_DURATION = 30f;
        private const float LOCK_IN_TIME = 5f;

        // List of all registered desks
        private List<ClassroomDeskInteractable> _desks = new List<ClassroomDeskInteractable>();

        public void RegisterDesk(ClassroomDeskInteractable desk)
        {
            if (!_desks.Contains(desk))
                _desks.Add(desk);
        }

        public void UnregisterDesk(ClassroomDeskInteractable desk)
        {
            if (_desks.Contains(desk))
                _desks.Remove(desk);
        }

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
        }

        public override void Spawned()
        {
            if (Object.HasStateAuthority)
            {
                CurrentState = ClassroomState.WaitingForMatchStart;
                
                // For now, since there's no match manager, we just start the delay immediately upon spawn.
                // Alternatively, we can start it when a player joins. Let's just start the delay right away.
                StartDelay();
            }
        }

        // Called by StateAuthority to start the 10s wait
        public void StartDelay()
        {
            if (!Object.HasStateAuthority) return;
            CurrentState = ClassroomState.Delaying;
            StateTimer = TickTimer.CreateFromSeconds(Runner, START_DELAY);
            IsLockedIn = false;
        }

        public override void FixedUpdateNetwork()
        {
            // Only server handles state progression
            if (Object.HasStateAuthority)
            {
                if (CurrentState == ClassroomState.Delaying && StateTimer.Expired(Runner))
                {
                    // Start the active event
                    CurrentState = ClassroomState.Active;
                    StateTimer = TickTimer.CreateFromSeconds(Runner, EVENT_DURATION);
                    IsLockedIn = false;
                    RPC_OnEventStarted();
                }
                else if (CurrentState == ClassroomState.Active)
                {
                    float remaining = StateTimer.RemainingTime(Runner) ?? 0f;
                    
                    if (remaining <= LOCK_IN_TIME && !IsLockedIn)
                    {
                        IsLockedIn = true;
                        LockAllSeatedPlayers();
                    }

                    if (StateTimer.Expired(Runner))
                    {
                        CurrentState = ClassroomState.Finished;
                        FinishEvent();
                    }
                }
            }
        }

        public override void Render()
        {
            float remaining = StateTimer.IsRunning ? (StateTimer.RemainingTime(Runner) ?? 0f) : 0f;
            OnStateUpdated?.Invoke(CurrentState, remaining);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_OnEventStarted()
        {
            OnEventStarted?.Invoke();
            Debug.Log("[ClassroomEvent] SỰ KIỆN BẮT ĐẦU! CHẠY TỚI LỚP HỌC TRONG 30S!");
        }

        private void FinishEvent()
        {
            RPC_OnEventFinished();

            // Evaluate who gets the quiz
            foreach (var desk in _desks)
            {
                if (desk.OccupyingPlayer != PlayerRef.None)
                {
                    // Send RPC to that specific client to open Quiz
                    RPC_OpenQuizForPlayer(desk.OccupyingPlayer);
                }
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_OnEventFinished()
        {
            OnEventFinished?.Invoke();
            Debug.Log("[ClassroomEvent] Sự kiện kết thúc!");
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_OpenQuizForPlayer([RpcTarget] PlayerRef player)
        {
            // This runs on the specific client that got the seat
            Debug.Log("[ClassroomEvent] Bạn đã giành được chỗ! Mở bảng Quiz.");
            
            // Find local PlayerController
            PlayerController localPlayer = null;
            var players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            foreach (var p in players)
            {
                if (p.Object.InputAuthority == Runner.LocalPlayer)
                {
                    localPlayer = p;
                    break;
                }
            }

            if (localPlayer != null)
            {
                // Release their seat lock so they can move after quiz
                localPlayer.IsSeated = false;
                localPlayer.IsSeatLocked = false;
                
                if (QuizUIController.Instance != null)
                {
                    QuizUIController.Instance.OpenQuiz(localPlayer, ""); 
                }
                else
                {
                    Debug.LogError("[ClassroomEvent] QuizUIController.Instance is null!");
                }
            }
        }

        private void LockAllSeatedPlayers()
        {
            var players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            foreach (var p in players)
            {
                if (p.IsSeated)
                {
                    p.IsSeatLocked = true;
                }
            }
        }
    }
}
