using System.Collections.Generic;
using UnityEngine;

namespace OUTBREAK.NPC
{
    /// <summary>
    /// Lộ trình tuần tra khép kín (Loop) dành riêng cho NPC_Robot.
    /// Hoàn toàn độc lập với các hệ thống tuần tra cũ.
    /// </summary>
    [SelectionBase]
    public class NPCRobotPath : MonoBehaviour
    {
        [Header("Thông tin Lộ trình")]
        [Tooltip("Tên định danh lộ trình hiển thị trên DCA Tablet (VD: Khu A - Hành lang 1)")]
        [SerializeField] private string pathName = "NPC_Robot_Path";

        [Tooltip("Danh sách các điểm tuần tra. Nếu để trống, sẽ tự động lấy tất cả Transform con.")]
        [SerializeField] private List<Transform> waypoints = new List<Transform>();

        [Tooltip("Tuần tra lặp vòng khép kín (đi hết điểm cuối sẽ quay lại điểm đầu)")]
        [SerializeField] private bool loop = true;

        [Header("Hiển thị Gizmo (Scene View)")]
        [SerializeField] private Color gizmoColor = new Color(0f, 0.85f, 1f, 0.9f); // Cyan phát sáng
        [SerializeField] private float gizmoSphereRadius = 0.35f;

        public string PathName => string.IsNullOrEmpty(pathName) ? gameObject.name : pathName;
        public bool Loop => loop;
        public int WaypointCount => GetWaypointList().Count;

        private void Awake()
        {
            CollectWaypointsIfEmpty();
        }

        private void OnValidate()
        {
            if (string.IsNullOrEmpty(pathName))
            {
                pathName = gameObject.name;
            }
        }

        /// <summary>
        /// Thu thập tất cả Transform con làm waypoints nếu danh sách đang trống.
        /// </summary>
        public void CollectWaypointsIfEmpty()
        {
            if (waypoints == null)
            {
                waypoints = new List<Transform>();
            }

            // Lọc các phần tử null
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

        /// <summary>
        /// Tìm chỉ số waypoint gần vị trí cho trước nhất.
        /// Dùng khi Robot tấn công xong cần tìm waypoint gần nhất của path cũ để quay lại.
        /// </summary>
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

        public int GetNextIndex(int currentIndex)
        {
            int count = WaypointCount;
            if (count <= 1) return 0;

            int next = currentIndex + 1;
            if (next >= count)
            {
                return loop ? 0 : count - 1;
            }
            return next;
        }

        private void OnDrawGizmos()
        {
            DrawPathGizmos(false);
        }

        private void OnDrawGizmosSelected()
        {
            DrawPathGizmos(true);
        }

        private void DrawPathGizmos(bool selected)
        {
            CollectWaypointsIfEmpty();
            if (waypoints == null || waypoints.Count == 0) return;

            Gizmos.color = selected ? Color.white : gizmoColor;

            for (int i = 0; i < waypoints.Count; i++)
            {
                if (waypoints[i] == null) continue;
                Vector3 currentPos = waypoints[i].position;

                Gizmos.DrawSphere(currentPos, gizmoSphereRadius);

                // Nối đường tới điểm tiếp theo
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
