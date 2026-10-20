using System;
using System.Collections.Generic;
using Fusion;
using Outbreak.Inventory;
using Outbreak.Interaction;
using OUTBREAK.Game;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Outbreak.Game
{
    /// <summary>
    /// MG4 — xác thực RPC và khoảng cách tới bàn / picpod2.
    /// </summary>
    public partial class ChemicalMixingStation
    {
        private BoxCollider[] _stationColliders;
        private BoxCollider[] _podColliders;

        private void CacheDistanceColliders()
        {
            _stationColliders = GetComponents<BoxCollider>();
            CachePodColliders();
        }

        private void CachePodColliders()
        {
            _podColliders = thermalPod != null
                ? thermalPod.GetComponents<BoxCollider>()
                : Array.Empty<BoxCollider>();
        }

        private void EnsureDistanceColliders()
        {
            if (_stationColliders == null || _podColliders == null)
                CacheDistanceColliders();
        }

        private bool TrySurvivorAtStation(NetworkId id, RpcInfo info, out PlayerController player)
            => TrySurvivorNearLabOrPod(id, info, out player);

        private bool TrySurvivorNearLabOrPod(NetworkId id, RpcInfo info, out PlayerController player)
        {
            if (!TryPlayer(id, info, out player) || !InStationRange(player)) return false;
            if (_task != null && !_task.IsTaskActive) return false;
            PlayerState state = player.GetComponent<PlayerState>();
            return state != null && state.IsSurvivor;
        }

        private bool TryPlayer(NetworkId id, RpcInfo info, out PlayerController player)
        {
            player = null;
            if (Runner == null || !Runner.TryFindObject(id, out NetworkObject obj)) return false;
            if (obj.InputAuthority != info.Source && !(info.Source == PlayerRef.None && Runner.IsServer && obj.InputAuthority == Runner.LocalPlayer)) return false;
            player = obj.GetComponent<PlayerController>();
            PlayerState state = obj.GetComponent<PlayerState>();
            return player != null && state != null && state.IsNetworkReady && !state.IsIncapacitated && (state.IsSurvivor || state.IsDCA);
        }

        private bool InStationRange(PlayerController player) => GetStationDistance(player) <= interactionDistance + 0.5f;

        private float GetStationDistance(PlayerController player)
        {
            return player != null ? GetDistanceToPoint(player.transform.position) : float.MaxValue;
        }

        private float GetDistanceToPoint(Vector3 point)
        {
            EnsureDistanceColliders();
            float distance = Vector3.Distance(point, transform.position);
            for (int i = 0; i < _stationColliders.Length; i++)
            {
                BoxCollider collider = _stationColliders[i];
                if (collider != null && collider.enabled)
                    distance = Mathf.Min(distance, Vector3.Distance(point, collider.ClosestPoint(point)));
            }

            if (thermalPod != null)
            {
                distance = Mathf.Min(distance, Vector3.Distance(point, thermalPod.position));
                for (int i = 0; i < _podColliders.Length; i++)
                {
                    BoxCollider collider = _podColliders[i];
                    if (collider != null && collider.enabled)
                        distance = Mathf.Min(distance, Vector3.Distance(point, collider.ClosestPoint(point)));
                }
            }

            return distance;
        }

        private float GetUiInteractionDistance(PlayerController player)
        {
            if (player == null) return float.MaxValue;
            if (_openUiContext == VaccineSynthesisUiContext.ThermalPod && thermalPod != null)
            {
                EnsureDistanceColliders();
                float d = Vector3.Distance(player.transform.position, thermalPod.position);
                for (int i = 0; i < _podColliders.Length; i++)
                {
                    BoxCollider collider = _podColliders[i];
                    if (collider != null && collider.enabled)
                        d = Mathf.Min(d, Vector3.Distance(player.transform.position, collider.ClosestPoint(player.transform.position)));
                }
                return d;
            }

            return GetStationDistance(player);
        }
    }
}
