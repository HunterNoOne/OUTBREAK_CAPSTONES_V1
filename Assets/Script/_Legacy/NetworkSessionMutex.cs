using System;
using Fusion;
using UnityEngine;

namespace Outbreak.Game.Workflow
{
    /// <summary>
    /// Khóa độc quyền phiên tương tác mạng (Exclusive Session Mutex).
    /// Đảm bảo tại một thời điểm chỉ có DUY NHẤT một người chơi được phép mở và thao tác trên Minigame / Task,
    /// chống triệt để tình trạng hai client cùng mở đè giao diện hoặc race-condition hoàn thành.
    /// </summary>
    [DisallowMultipleComponent]
    public class NetworkSessionMutex : NetworkBehaviour
    {
        [Networked] public PlayerRef CurrentOccupant { get; private set; } = PlayerRef.None;
        [Networked] public NetworkBool IsLocked { get; private set; } = false;

        public event Action<PlayerRef> OnOccupantChanged;
        public event Action<bool> OnAcquireResultLocal;

        private ChangeDetector _changeDetector;

        public override void Spawned()
        {
            _changeDetector = GetChangeDetector(ChangeDetector.Source.SimulationState);
        }

        public override void Render()
        {
            if (_changeDetector == null) return;

            foreach (var change in _changeDetector.DetectChanges(this))
            {
                if (change == nameof(CurrentOccupant))
                {
                    OnOccupantChanged?.Invoke(CurrentOccupant);
                }
            }
        }

        /// <summary>
        /// Kiểm tra xem người chơi này có quyền chiếm khóa không.
        /// </summary>
        public bool CanAcquire(PlayerRef player)
        {
            if (!IsLocked || CurrentOccupant == PlayerRef.None) return true;
            return CurrentOccupant == player;
        }

        /// <summary>
        /// Kiểm tra xem vật thể này có đang bị một người chơi khác thao tác không.
        /// </summary>
        public bool IsOccupiedByOther(PlayerRef player)
        {
            return IsLocked && CurrentOccupant != PlayerRef.None && CurrentOccupant != player;
        }

        /// <summary>
        /// Yêu cầu chiếm khóa độc quyền. Host sẽ xác thực và phản hồi.
        /// </summary>
        public void RequestAcquire(PlayerRef requester, Action<bool> onResult = null)
        {
            if (Runner == null || !Object.IsValid)
            {
                // Chế độ Offline / Test scene
                CurrentOccupant = requester;
                IsLocked = true;
                onResult?.Invoke(true);
                return;
            }

            if (HasStateAuthority)
            {
                bool granted = InternalTryAcquire(requester);
                onResult?.Invoke(granted);
            }
            else
            {
                if (onResult != null)
                {
                    OnAcquireResultLocal = onResult;
                }
                RPC_RequestAcquire(requester);
            }
        }

        /// <summary>
        /// Yêu cầu giải phóng khóa độc quyền sau khi đóng minigame hoặc hoàn thành.
        /// </summary>
        public void Release(PlayerRef requester)
        {
            if (Runner == null || !Object.IsValid)
            {
                CurrentOccupant = PlayerRef.None;
                IsLocked = false;
                return;
            }

            if (HasStateAuthority)
            {
                InternalRelease(requester);
            }
            else
            {
                RPC_RequestRelease(requester);
            }
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestAcquire(PlayerRef requester, RpcInfo info = default)
        {
            bool granted = InternalTryAcquire(requester);
            RPC_RespondAcquire(requester, granted);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_RespondAcquire([RpcTarget] PlayerRef target, NetworkBool granted)
        {
            OnAcquireResultLocal?.Invoke(granted);
            OnAcquireResultLocal = null;
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestRelease(PlayerRef requester)
        {
            InternalRelease(requester);
        }

        private bool InternalTryAcquire(PlayerRef requester)
        {
            if (!IsLocked || CurrentOccupant == PlayerRef.None || CurrentOccupant == requester)
            {
                CurrentOccupant = requester;
                IsLocked = true;
                return true;
            }
            return false;
        }

        private void InternalRelease(PlayerRef requester)
        {
            if (CurrentOccupant == requester || requester == PlayerRef.None)
            {
                CurrentOccupant = PlayerRef.None;
                IsLocked = false;
            }
        }

        /// <summary>
        /// Failsafe: Host tự động giải phóng khóa nếu người chơi đang giữ thoát game.
        /// </summary>
        public void HandlePlayerLeft(PlayerRef leftPlayer)
        {
            if (!HasStateAuthority) return;
            if (CurrentOccupant == leftPlayer)
            {
                Debug.LogWarning($"[NetworkSessionMutex] Người chơi {leftPlayer} đã thoát khỏi phòng! Tự động giải phóng khóa cho {gameObject.name}.");
                InternalRelease(leftPlayer);
            }
        }
    }
}
