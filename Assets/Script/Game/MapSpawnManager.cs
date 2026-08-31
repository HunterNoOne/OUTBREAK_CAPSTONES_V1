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

        public (Vector3 position, Quaternion rotation) GetSpawnTransform(PlayerRole role, int playerIndexFallback = 0)
        {
            PlayerRole lookupRole = role;
            if (role == PlayerRole.Survivor && !_spawnPointsByRole.ContainsKey(PlayerRole.Survivor))
                lookupRole = PlayerRole.DCA;

            if (_spawnPointsByRole.TryGetValue(lookupRole, out var points) && points.Count > 0)
            {
                int index = _spawnIndices[lookupRole] % points.Count;
                _spawnIndices[lookupRole]++;
                var pt = points[index];
                return (pt.Position, pt.Rotation);
            }


            GameObject legacyObj = GameObject.Find($"SpawnPoint_{role}")
                                ?? GameObject.Find($"SpawnArea_{role}")
                                ?? (role == PlayerRole.Survivor ? GameObject.Find("SpawnPoint_DCA") ?? GameObject.Find("SpawnArea_DCA") : null);
            if (legacyObj != null)
            {
                Vector3 pos = legacyObj.transform.position + Vector3.up * 1f;
                return (pos, Quaternion.identity);
            }

            Vector3 defaultCoord = role switch
            {
                PlayerRole.Infected => new Vector3(-40f, 1.2f, -40f),
                _                   => new Vector3(0f, 1.2f, 40f)   // DCA & Survivor cùng vị trí
            };

            Debug.LogWarning($"[MapSpawnManager] Không tìm thấy RoleSpawnPoint cho {role}. Sử dụng vị trí mặc định {defaultCoord}");
            return (defaultCoord, Quaternion.identity);
        }
    }
}
