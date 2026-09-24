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
            Idle,        // Chờ thiết bị kích hoạt
            Analyzing,   // Đang đếm ngược 30s
            DesksOpen    // Đã mở cửa, ai vào bàn người đó lấy quiz
        }

        [Networked] public ClassroomState CurrentState { get; set; }
        [Networked] public TickTimer StateTimer { get; set; }

        public Action<ClassroomState, float> OnStateUpdated;
        public Action OnEventStarted;
        public Action OnDesksOpened;

        // Configuration
        private const float ANALYSIS_DURATION = 30f;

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
                // Bắt đầu ở trạng thái Idle, không tự động chạy nữa
                CurrentState = ClassroomState.Idle;
            }
        }

        // Gọi bởi ClassroomConsoleInteractable (Server-side)
        public void StartAnalysis()
        {
            if (!Object.HasStateAuthority) return;
            if (CurrentState != ClassroomState.Idle) return;

            CurrentState = ClassroomState.Analyzing;
            StateTimer = TickTimer.CreateFromSeconds(Runner, ANALYSIS_DURATION);
            RPC_OnEventStarted();
        }

        public override void FixedUpdateNetwork()
        {
            // Only server handles state progression
            if (Object.HasStateAuthority)
            {
                if (CurrentState == ClassroomState.Analyzing && StateTimer.Expired(Runner))
                {
                    // Chuyển sang mở khóa bàn
                    CurrentState = ClassroomState.DesksOpen;
                    RPC_OnDesksOpened();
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
            Debug.Log("[ClassroomEvent] Đang phân tích tài liệu... Chờ 30s!");
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_OnDesksOpened()
        {
            OnDesksOpened?.Invoke();
            Debug.Log("[ClassroomEvent] Phân tích xong! Các bàn học đã mở!");
        }
    }
}
