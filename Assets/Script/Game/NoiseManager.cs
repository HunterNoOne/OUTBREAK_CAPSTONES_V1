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
        DoorInteract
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
            if (!HasStateAuthority) return;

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
            if (Runner.LocalPlayer == PlayerRef.None) return;

            if (noiseEvent.SourcePlayer != default)
            {
                PlayerRole sourceRole = PlayerRoleRegistry.GetRole(noiseEvent.SourcePlayer);
                if (sourceRole == PlayerRole.Infected)
                {
                    return;
                }
            }

            PlayerRole localRole = PlayerRoleRegistry.GetRole(Runner.LocalPlayer);

            if (localRole == PlayerRole.Infected)
            {
                PlayerController localPlayer = null;
                var players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
                foreach (var p in players)
                {
                    if (p.Object != null && p.Object.HasInputAuthority)
                    {
                        localPlayer = p;
                        break;
                    }
                }

                if (localPlayer != null)
                {
                    float distance = Vector3.Distance(localPlayer.transform.position, noiseEvent.Position);
                    if (distance <= noiseEvent.Radius)
                    {
                        noiseEvent.Intensity = 1f - (distance / noiseEvent.Radius);
                        OnNoiseReceived?.Invoke(noiseEvent);
                        Debug.Log($"[NoiseManager] Local Infected nghe thấy tiếng ồn! (Cách {distance:F1}m, Loại: {noiseEvent.Type}, Cường độ: {noiseEvent.Intensity:F2})");
                    }
                }
            }
        }
    }
}
