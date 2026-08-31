using System.Collections.Generic;
using System.Linq;
using Fusion;
using OUTBREAK.Core;
using UnityEngine;

namespace OUTBREAK.Game
{
    /// <summary>
    /// Manages role-based spawn points in the active game scene.
    /// Finds all RoleSpawnPoint components and distributes players to unique locations.
    /// </summary>
    public class MapSpawnManager : MonoBehaviour
    {
        public static MapSpawnManager Instance { get; private set; }

        private readonly Dictionary<PlayerRole, List<RoleSpawnPoint>> _spawnPointsByRole = new();
        private readonly Dictionary<PlayerRole, int> _spawnIndices = new();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            CollectSpawnPoints();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void CollectSpawnPoints()
        {
            _spawnPointsByRole.Clear();
            _spawnIndices.Clear();

            RoleSpawnPoint[] points = FindObjectsByType<RoleSpawnPoint>(FindObjectsSortMode.None);

            foreach (var point in points.OrderBy(p => p.Priority))
            {
                if (!_spawnPointsByRole.ContainsKey(point.TargetRole))
                {
                    _spawnPointsByRole[point.TargetRole] = new List<RoleSpawnPoint>();
                    _spawnIndices[point.TargetRole] = 0;
                }
                _spawnPointsByRole[point.TargetRole].Add(point);
            }

            Debug.Log($"[MapSpawnManager] Đã tìm thấy {points.Length} điểm spawn trong Scene ({string.Join(", ", _spawnPointsByRole.Select(kv => $"{kv.Key}: {kv.Value.Count}"))})");
        }

        /// <summary>
        /// Snaps a position cleanly on top of any floor collider beneath it.
        /// CharacterController with height 2 and center 0 requires transform Y = floor_Y + 1.02f for feet to be on the floor.
        /// </summary>
        public static Vector3 SnapToGround(Vector3 sourcePos)
        {
            Vector3 rayOrigin = new Vector3(sourcePos.x, sourcePos.y + 10f, sourcePos.z);
            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 50f, ~0, QueryTriggerInteraction.Ignore))
            {
                return new Vector3(sourcePos.x, hit.point.y + 1.01f, sourcePos.z);
            }

            // Fallback: If no raycast hit, offset source by 1.05m
            return new Vector3(sourcePos.x, sourcePos.y + 1.05f, sourcePos.z);
        }

        /// <summary>
        /// Gets the spawn transform (position & rotation) for a given player role.
        /// Cycles through multiple spawn points if more than one exists for that role.
        /// </summary>
        public (Vector3 position, Quaternion rotation) GetSpawnTransform(PlayerRole role, int playerIndexFallback = 0)
        {
            if (_spawnPointsByRole.TryGetValue(role, out var points) && points.Count > 0)
            {
                int index = _spawnIndices[role] % points.Count;
                _spawnIndices[role]++;
                var pt = points[index];
                return (SnapToGround(pt.Position), pt.Rotation);
            }

            // Fallback: search by GameObject name pattern (SpawnPoint_DCA, SpawnArea_DCA, etc.)
            GameObject legacyObj = GameObject.Find($"SpawnPoint_{role}") ?? GameObject.Find($"SpawnArea_{role}");
            if (legacyObj != null)
            {
                return (SnapToGround(legacyObj.transform.position), legacyObj.transform.rotation);
            }

            // Default coordinate fallback
            Vector3 defaultCoord = role switch
            {
                PlayerRole.DCA      => new Vector3(0f, 0f, 40f),
                PlayerRole.Infected => new Vector3(-40f, 0f, -40f),
                _                   => new Vector3(40f + (playerIndexFallback * 2f), 0f, -40f)
            };

            Debug.LogWarning($"[MapSpawnManager] Không tìm thấy RoleSpawnPoint cho {role}. Sử dụng vị trí mặc định {defaultCoord}");
            return (SnapToGround(defaultCoord), Quaternion.identity);
        }
    }
}
