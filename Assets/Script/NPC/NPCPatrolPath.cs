using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tuyến đường tuần tra cho NPC trong Scene.
/// Gắn script này lên 1 GameObject trong scene và thêm các Transform con làm Waypoints.
/// Cung cấp Gizmos vẽ đường đi khép kín trực quan trong Scene View.
/// </summary>
[SelectionBase]
[AddComponentMenu("OUTBREAK/NPC/Patrol Path")]
public class NPCPatrolPath : MonoBehaviour
{
    [Header("Waypoints Configuration")]
    [Tooltip("Danh sách các điểm tuần tra. Nếu để trống, script sẽ tự động lấy tất cả các GameObject con làm điểm tuần tra.")]
    [SerializeField] private List<Transform> waypoints = new List<Transform>();

    [Tooltip("Lộ trình khép kín vòng quanh (Waypoint cuối nối về Waypoint đầu)")]
    [SerializeField] private bool isClosedLoop = true;

    [Header("Gizmos Visuals")]
    [SerializeField] private Color pathColor = new Color(0f, 0.9f, 1f, 0.85f);
    [SerializeField] private Color nodeColor = new Color(1f, 0.85f, 0.1f, 0.95f);
    [SerializeField] private float nodeRadius = 0.4f;

    private void Awake()
    {
        CollectChildWaypointsIfEmpty();
    }

    /// <summary>
    /// Thu thập danh sách vị trí Vector3 của các waypoint
    /// </summary>
    public List<Vector3> GetWaypoints()
    {
        CollectChildWaypointsIfEmpty();

        List<Vector3> points = new List<Vector3>();
        foreach (var wp in waypoints)
        {
            if (wp != null)
            {
                points.Add(wp.position);
            }
        }

        if (points.Count == 0)
        {
            points.Add(transform.position);
        }

        return points;
    }

    public int WaypointCount
    {
        get
        {
            CollectChildWaypointsIfEmpty();
            return waypoints != null ? waypoints.Count : 0;
        }
    }

    public Vector3 GetWaypointPosition(int index)
    {
        CollectChildWaypointsIfEmpty();
        if (waypoints == null || waypoints.Count == 0) return transform.position;
        int clampedIndex = Mathf.Clamp(index, 0, waypoints.Count - 1);
        return waypoints[clampedIndex] != null ? waypoints[clampedIndex].position : transform.position;
    }

    public void CollectChildWaypointsIfEmpty()
    {
        if (waypoints == null) waypoints = new List<Transform>();

        // Xóa phần tử null nếu có
        waypoints.RemoveAll(t => t == null);

        if (waypoints.Count == 0 && transform.childCount > 0)
        {
            foreach (Transform child in transform)
            {
                if (child != null && !waypoints.Contains(child))
                {
                    waypoints.Add(child);
                }
            }
        }
    }

    /// <summary>
    /// Tạo nhanh các điểm mốc hình chữ nhật quanh tâm
    /// </summary>
    public void GenerateRectanglePath(Vector3 center, float width, float length)
    {
        // Xóa con cũ nếu có
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            DestroyImmediate(transform.GetChild(i).gameObject);
        }
        waypoints.Clear();

        float hx = width * 0.5f;
        float hz = length * 0.5f;
        Vector3[] corners = new Vector3[]
        {
            center + new Vector3(-hx, 0, -hz),
            center + new Vector3( hx, 0, -hz),
            center + new Vector3( hx, 0,  hz),
            center + new Vector3(-hx, 0,  hz)
        };

        for (int i = 0; i < corners.Length; i++)
        {
            GameObject wp = new GameObject($"Waypoint_{i + 1}");
            wp.transform.parent = transform;
            wp.transform.position = corners[i];
            waypoints.Add(wp.transform);
        }
    }

    private void OnDrawGizmos()
    {
        CollectChildWaypointsIfEmpty();
        if (waypoints == null || waypoints.Count == 0) return;

        Gizmos.color = nodeColor;
        for (int i = 0; i < waypoints.Count; i++)
        {
            if (waypoints[i] != null)
            {
                Gizmos.DrawSphere(waypoints[i].position, nodeRadius);
#if UNITY_EDITOR
                UnityEditor.Handles.Label(waypoints[i].position + Vector3.up * 0.6f, $"WP {i + 1}");
#endif
            }
        }

        Gizmos.color = pathColor;
        int count = waypoints.Count;
        for (int i = 0; i < count; i++)
        {
            if (waypoints[i] == null) continue;

            int nextIndex = i + 1;
            if (nextIndex >= count)
            {
                if (isClosedLoop && count > 1)
                {
                    if (waypoints[0] != null)
                    {
                        Gizmos.DrawLine(waypoints[i].position, waypoints[0].position);
                    }
                }
            }
            else
            {
                if (waypoints[nextIndex] != null)
                {
                    Gizmos.DrawLine(waypoints[i].position, waypoints[nextIndex].position);
                }
            }
        }
    }
}
