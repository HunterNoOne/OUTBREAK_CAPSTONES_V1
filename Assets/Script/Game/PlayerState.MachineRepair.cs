using Fusion;
using UnityEngine;

namespace OUTBREAK.Game
{
    public partial class PlayerState
    {
        /// <summary>
        /// Trạng thái đồng bộ mạng: người chơi này có đang thao tác sửa máy móc (minigame) hay không.
        /// Tự động replicate tới toàn bộ Host, Client và Server.
        /// </summary>
        [Networked] public NetworkBool IsRepairingMachine { get; set; }

        public System.Action<bool> OnRepairingMachineStateChanged;

        /// <summary>
        /// Cập nhật trạng thái sửa máy móc an toàn từ InputAuthority lên StateAuthority.
        /// </summary>
        public void SetRepairingMachine(bool repairing)
        {
            if (Object == null || !Object.IsValid) return;

            // Nếu người chơi đã là Infected hoặc đang bị hạ gục thì không thể sửa máy
            if (repairing && (IsInfected || (bool)IsIncapacitated))
            {
                repairing = false;
            }

            if (HasStateAuthority)
            {
                IsRepairingMachine = repairing;
            }
            else
            {
                RPC_SetRepairingMachine(repairing);
            }
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_SetRepairingMachine(NetworkBool repairing)
        {
            if (repairing && (IsInfected || (bool)IsIncapacitated))
            {
                IsRepairingMachine = false;
                return;
            }

            IsRepairingMachine = repairing;
        }
    }
}
