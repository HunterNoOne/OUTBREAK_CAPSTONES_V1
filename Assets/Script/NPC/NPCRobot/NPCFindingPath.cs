using System.Collections.Generic;
using UnityEngine;

namespace OUTBREAK.NPC
{
    /// <summary>
    /// Đường trung gian (Connector / Transition Path) để NPC_Robot di chuyển
    /// khi nhận lệnh điều chuyển từ DCA Tablet sang một NPC_Robot_Path khác.
    /// Hoàn toàn độc lập với các hệ thống finding path cũ.
    /// </summary>
    [SelectionBase]
    public class NPCFindingPath : MonoBehaviour
    {
        [Header("Thông tin Tuyến Trung Gian")]
        [Tooltip("Tên tuyến trung gian")]
        [SerializeField] private string findingPathName = "NPC_Finding_Path";

        [Tooltip("Danh sách các điểm trung chuyển. Nếu để trống, sẽ tự động lấy tất cả Transform con.")]
        [SerializeField] private List<Transform> waypoints = new List<Transform>();

        [Tooltip("Lộ trình lặp vòng khép kín (điểm cuối nối lại điểm đầu)")]
        [SerializeField] private bool loop = true;

        [Header("Hiển thị Gizmo (Scene View)")]
        [SerializeField] private Color gizmoColor = new Color(1f, 0.65f, 0f, 0.95f); // Vàng cam nổi bật
        [SerializeField] private float gizmoSphereRadius = 0.35f;

        public string FindingPathName => string.IsNullOrEmpty(findingPathName) ? gameObject.name : findingPathName;
        public bool Loop => loop;
        public int WaypointCount => GetWaypointList().Count;

        private void Awake()
        {
            CollectWaypointsIfEmpty();
        }

        private void OnValidate()
        {
            if (string.IsNullOrEmpty(findingPathName))
            {
                findingPathName = gameObject.name;
            }
        }

        public void CollectWaypointsIfEmpty()
        {
            if (waypoints == null)
            {
                waypoints = new List<Transform>();
            }

            waypoints.RemoveAll(w => w == null);

            if (waypoints.Count == 0 && transform.childCount > 0)
            {
                for (int i = 0; i < transform.childCount; i++)
                {
                    Transform child = transform.GetChild(i);
                    if (child != null)
                    {
                        waypoints.Add(child);
                    }
                }
            }
        }

        public List<Transform> GetWaypointList()
        {
            CollectWaypointsIfEmpty();
            return waypoints;
        }

        public Vector3 GetWaypointPosition(int index)
        {
            var list = GetWaypointList();
            if (list == null || list.Count == 0) return transform.position;
            int clamped = Mathf.Clamp(index, 0, list.Count - 1);
            return list[clamped] != null ? list[clamped].position : transform.position;
        }

        public int GetClosestWaypointIndex(Vector3 position)
        {
            var list = GetWaypointList();
            if (list == null || list.Count == 0) return 0;

            int bestIndex = 0;
            float closestSqr = float.MaxValue;

            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == null) continue;
                float sqr = (list[i].position - position).sqrMagnitude;
                if (sqr < closestSqr)
                {
                    closestSqr = sqr;
                    bestIndex = i;
                }
            }
            return bestIndex;
        }

        public int GetNextIndex(int currentIndex, int direction = 1)
        {
            int count = WaypointCount;
            if (count <= 1) return 0;

            int next = currentIndex + direction;
            if (loop)
            {
                if (next >= count) return 0;
                if (next < 0) return count - 1;
                return next;
            }
            return Mathf.Clamp(next, 0, count - 1);
        }

        private void OnDrawGizmos()
        {
            DrawFindingPathGizmos(false);
        }

        private void OnDrawGizmosSelected()
        {
            DrawFindingPathGizmos(true);
        }

        private void DrawFindingPathGizmos(bool selected)
        {
            CollectWaypointsIfEmpty();
            if (waypoints == null || waypoints.Count == 0) return;

            Gizmos.color = selected ? Color.yellow : gizmoColor;

            for (int i = 0; i < waypoints.Count; i++)
            {
                if (waypoints[i] == null) continue;
                Vector3 currentPos = waypoints[i].position;

                Gizmos.DrawSphere(currentPos, gizmoSphereRadius);

                if (i < waypoints.Count - 1 && waypoints[i + 1] != null)
                {
                    Gizmos.DrawLine(currentPos, waypoints[i + 1].position);
                }
                else if (loop && waypoints.Count > 1 && waypoints[0] != null)
                {
                    Gizmos.DrawLine(currentPos, waypoints[0].position);
                }
            }
        }
    }
}
