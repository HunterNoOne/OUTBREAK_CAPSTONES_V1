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
    }
}
