using System.Collections.Generic;
using System.Linq;
using Fusion;
using OUTBREAK.Core;
using UnityEngine;

namespace OUTBREAK.Game
{
    /// <summary>
    /// Manages role-based spawn points in the active game scene.
    /// Finds all RoleSpawnPoint components and distributes players.
    /// Supports grouping all Survivors and DCA into a single randomly chosen spawn point.
    /// </summary>
    public class MapSpawnManager : MonoBehaviour
    {
        public static MapSpawnManager Instance { get; private set; }

        [Header("Shared Human Spawn Configuration")]
        [Tooltip("Khi bật, tất cả Survivor và DCA sẽ spawn chung tại một điểm được chọn ngẫu nhiên trong danh sách các điểm spawn")]
        [SerializeField] private bool _groupHumansAtSingleSpawnPoint = true;

        [Tooltip("Bao gồm cả điểm spawn DCA vào danh sách ngẫu nhiên để chọn")]
        [SerializeField] private bool _includeDCASpawnPointsInRandomPool = true;

        [Tooltip("Bán kính phân tán nhẹ xung quanh điểm spawn chung để người chơi không bị kẹt lồng vào nhau")]
        [SerializeField] private float _sharedSpawnSpreadRadius = 0.8f;

        private readonly Dictionary<PlayerRole, List<RoleSpawnPoint>> _spawnPointsByRole = new();
        private readonly Dictionary<PlayerRole, int> _spawnIndices = new();

        private RoleSpawnPoint _selectedSharedHumanSpawnPoint;
        private int _sharedHumanSpawnCount = 0;

        public RoleSpawnPoint SelectedSharedHumanSpawnPoint => _selectedSharedHumanSpawnPoint;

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
            _selectedSharedHumanSpawnPoint = null;
            _sharedHumanSpawnCount = 0;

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

            if (_groupHumansAtSingleSpawnPoint)
            {
                SelectRandomSharedHumanSpawnPoint();
            }

            Debug.Log($"[MapSpawnManager] Đã tìm thấy {points.Length} điểm spawn trong Scene ({string.Join(", ", _spawnPointsByRole.Select(kv => $"{kv.Key}: {kv.Value.Count}"))})");
        }

        public void SelectRandomSharedHumanSpawnPoint()
        {
            List<RoleSpawnPoint> candidates = new();

            if (_spawnPointsByRole.TryGetValue(PlayerRole.Survivor, out var surPoints) && surPoints.Count > 0)
            {
                candidates.AddRange(surPoints);
            }

            if (_includeDCASpawnPointsInRandomPool && _spawnPointsByRole.TryGetValue(PlayerRole.DCA, out var dcaPoints) && dcaPoints.Count > 0)
            {
                candidates.AddRange(dcaPoints);
            }

            // Fallback nếu không có Survivor nhưng có DCA hoặc ngược lại
            if (candidates.Count == 0 && _spawnPointsByRole.TryGetValue(PlayerRole.DCA, out var fallbackDca) && fallbackDca.Count > 0)
            {
                candidates.AddRange(fallbackDca);
            }

            if (candidates.Count > 0)
            {
                int randomIndex = Random.Range(0, candidates.Count);
                _selectedSharedHumanSpawnPoint = candidates[randomIndex];
                _sharedHumanSpawnCount = 0;
                Debug.Log($"[MapSpawnManager] Đã chọn ngẫu nhiên điểm spawn chung cho Survivor & DCA: {_selectedSharedHumanSpawnPoint.gameObject.name} ({_selectedSharedHumanSpawnPoint.TargetRole}) tại {_selectedSharedHumanSpawnPoint.Position} (trong tổng số {candidates.Count} điểm ứng viên)");
            }
            else
            {
                _selectedSharedHumanSpawnPoint = null;
                Debug.LogWarning("[MapSpawnManager] Không tìm thấy điểm spawn nào cho Survivor hoặc DCA để chọn ngẫu nhiên chung!");
            }
        }

        private Vector3 GetSpawnOffset(int index, Quaternion rotation, float radius)
        {
            if (index <= 0 || radius <= 0f) return Vector3.zero;

            // Phân bổ đều các người chơi xung quanh tâm spawn
            int layer = (index - 1) / 5;
            int slotInLayer = (index - 1) % 5;
            float currentRadius = radius * (1f + layer * 0.4f);
            float angle = (slotInLayer * (2f * Mathf.PI / 5f)) + (layer * 0.3f);

            Vector3 localOffset = new Vector3(Mathf.Cos(angle) * currentRadius, 0f, Mathf.Sin(angle) * currentRadius);
            return rotation * localOffset;
        }

        public (Vector3 position, Quaternion rotation) GetSpawnTransform(PlayerRole role, int playerIndexFallback = 0)
        {
            // 1. Nếu là Survivor hoặc DCA và đang bật nhóm spawn chung
            if (_groupHumansAtSingleSpawnPoint && (role == PlayerRole.Survivor || role == PlayerRole.DCA || role == PlayerRole.Unassigned))
            {
                if (_selectedSharedHumanSpawnPoint == null)
                {
                    SelectRandomSharedHumanSpawnPoint();
                }

                if (_selectedSharedHumanSpawnPoint != null)
                {
                    Vector3 offset = GetSpawnOffset(_sharedHumanSpawnCount, _selectedSharedHumanSpawnPoint.Rotation, _sharedSpawnSpreadRadius);
                    _sharedHumanSpawnCount++;
                    return (_selectedSharedHumanSpawnPoint.Position + offset, _selectedSharedHumanSpawnPoint.Rotation);
                }
            }

            // 2. Nếu là Infected hoặc khi tắt chế độ nhóm spawn chung:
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

            // 3. Fallback tìm theo GameObject trong Scene (legacy)
            GameObject legacyObj = GameObject.Find($"SpawnPoint_{role}")
                                ?? GameObject.Find($"SpawnArea_{role}")
                                ?? (role == PlayerRole.Survivor ? GameObject.Find("SpawnPoint_DCA") ?? GameObject.Find("SpawnArea_DCA") : null);
            if (legacyObj != null)
            {
                Vector3 pos = legacyObj.transform.position + Vector3.up * 1f;
                return (pos, legacyObj.transform.rotation);
            }

            // 4. Tọa độ mặc định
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
