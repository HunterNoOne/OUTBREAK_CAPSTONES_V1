using Fusion;
using OUTBREAK.Core;
using OUTBREAK.Game;
using UnityEngine;
using System;

namespace Outbreak.Game
{
    public enum NoiseType : byte
    {
        GeneratorRepairing,
        GeneratorComplete,
        GeneratorFail,
        DoorInteract,
        PowerRestored
    }

    public struct NoiseEvent : INetworkStruct
    {
        public Vector3 Position;
        public float Radius;
        public NoiseType Type;
        public PlayerRef SourcePlayer;
        public float Intensity;
    }

    public class NoiseManager : NetworkBehaviour
    {
        public static NoiseManager Instance { get; private set; }

        public static event Action<NoiseEvent> OnNoiseReceived;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void MakeNoise(Vector3 position, float radius, NoiseType type, PlayerRef sourcePlayer = default)
        {
            if (!HasStateAuthority || radius <= 0f) return;
            foreach (PlayerState player in FindObjectsByType<PlayerState>(FindObjectsSortMode.None))
            {
                if (player.Object != null && player.Object.IsValid && player.Runner == Runner
                    && player.Object.InputAuthority == sourcePlayer && player.IsInfected) return;
            }

            NoiseEvent noiseEvent = new NoiseEvent
            {
                Position = position,
                Radius = radius,
                Type = type,
                SourcePlayer = sourcePlayer
            };

            RPC_BroadcastNoise(noiseEvent);
            Debug.Log($"[NoiseManager] Server phát Noise: {type} tại {position} (Radius: {radius}, Source: {sourcePlayer})");
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_BroadcastNoise(NoiseEvent noiseEvent)
        {
            PlayerState localPlayer = PlayerState.FindLocalPlayer(Runner);
            if (localPlayer == null || !localPlayer.IsInfected || noiseEvent.Radius <= 0f) return;
            float distance = Vector3.Distance(localPlayer.transform.position, noiseEvent.Position);
            if (distance > noiseEvent.Radius) return;
            noiseEvent.Intensity = Mathf.Clamp01(1f - distance / noiseEvent.Radius);
            OnNoiseReceived?.Invoke(noiseEvent);
        }

        /// <summary>
        /// Gọi từ server/host để broadcast vị trí teleport của NPC tới tất cả client.
        /// NPC là plain MonoBehaviour (không có NetworkTransform) nên cần relay qua NetworkBehaviour này.
        /// <paramref name="npcPreviousPosition"/> là vị trí NPC trước khi teleport để client nhận diện đúng NPC.
        /// </summary>
        public void BroadcastNPCTeleport(Vector3 npcPreviousPosition, Vector3 targetPosition)
        {
            if (!HasStateAuthority) return;
            RPC_TeleportNPC(npcPreviousPosition, targetPosition);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_TeleportNPC(Vector3 npcPreviousPosition, Vector3 targetPosition)
        {
            // Tìm NPCCubeAttack gần nhất với vị trí cũ và dịch chuyển về detention point trên mọi client
            NPCCubeAttack[] allNPCs = FindObjectsByType<NPCCubeAttack>(FindObjectsSortMode.None);
            float bestSqr = 4f; // ngưỡng 2m để tránh nhầm NPC khác
            NPCCubeAttack bestNPC = null;
            foreach (NPCCubeAttack npc in allNPCs)
            {
                float sqr = (npc.transform.position - npcPreviousPosition).sqrMagnitude;
                if (sqr < bestSqr) { bestSqr = sqr; bestNPC = npc; }
            }
            if (bestNPC != null)
                bestNPC.transform.position = targetPosition;
        }
    }
}
