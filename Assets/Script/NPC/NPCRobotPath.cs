using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tuyến đường tuần tra vòng tròn khép kín cho NPC_Robot.
/// NPC_Robot sẽ di chuyển tuần hoàn liên tục qua các waypoint của path này.
/// </summary>
[SelectionBase]
[AddComponentMenu("OUTBREAK/NPC/NPC Robot Path")]
public class NPCRobotPath : MonoBehaviour
{
    [Tooltip("Tên định danh của tuyến đường (nếu để trống sẽ dùng tên GameObject)")]
    [SerializeField] private string pathName;

    [Tooltip("Danh sách các waypoint trên tuyến đường. Nếu để trống, script sẽ tự nhận các Transform con.")]
    [SerializeField] private List<Transform> waypoints = new List<Transform>();

    [Tooltip("Màu Gizmo hiển thị trong Scene View.")]
    [SerializeField] private Color gizmoColor = new Color(0f, 0.9f, 1f, 0.9f); // Cyan

    public string PathName => string.IsNullOrEmpty(pathName) ? gameObject.name : pathName;

    public int WaypointCount
    {
        get
        {
            EnsureWaypoints();
            return waypoints.Count;
        }
    }

    public List<Transform> Waypoints
    {
        get
        {
            EnsureWaypoints();
            return waypoints;
        }
    }

    private void Awake()
    {
        EnsureWaypoints();
    }

    private void Start()
    {
        if (NPCRobotManager.Instance != null)
        {
            NPCRobotManager.Instance.RegisterPath(this);
        }
    }

    private void OnDestroy()
    {
        if (NPCRobotManager.Instance != null)
        {
            NPCRobotManager.Instance.UnregisterPath(this);
        }
    }

    /// <summary>
    /// Đảm bảo danh sách waypoint không bị rỗng bằng cách lấy các Transform con trực tiếp.
    /// </summary>
    public void EnsureWaypoints()
    {
        waypoints.RemoveAll(w => w == null);
        if (waypoints.Count > 0) return;

        foreach (Transform child in transform)
        {
            if (child != null && child != transform)
            {
                waypoints.Add(child);
            }
        }
    }

    /// <summary>
    /// Lấy vị trí thế giới của waypoint theo index.
    /// </summary>
    public Vector3 GetWaypointPosition(int index)
    {
        EnsureWaypoints();
        if (waypoints.Count == 0) return transform.position;
        int clamped = Mathf.Clamp(index, 0, waypoints.Count - 1);
        return waypoints[clamped] != null ? waypoints[clamped].position : transform.position;
    }

    /// <summary>
    /// Tìm index waypoint gần nhất với vị trí <paramref name="worldPos"/>.
    /// </summary>
    public int GetNearestWaypointIndex(Vector3 worldPos)
    {
        EnsureWaypoints();
        if (waypoints.Count == 0) return 0;

        int nearestIndex = 0;
        float minSqrDistance = float.MaxValue;

        for (int i = 0; i < waypoints.Count; i++)
        {
            if (waypoints[i] == null) continue;
            float sqrDist = (waypoints[i].position - worldPos).sqrMagnitude;
            if (sqrDist < minSqrDistance)
            {
                minSqrDistance = sqrDist;
                nearestIndex = i;
            }
        }

        return nearestIndex;
    }

    /// <summary>
    /// Lấy index waypoint kế tiếp theo chu kỳ khép kín (hết danh sách thì vòng về 0).
    /// </summary>
    public int GetNextWaypointIndex(int currentIndex)
    {
        EnsureWaypoints();
        if (waypoints.Count == 0) return 0;
        return (currentIndex + 1) % waypoints.Count;
    }

    private void OnDrawGizmos()
    {
        EnsureWaypoints();
        if (waypoints == null || waypoints.Count == 0) return;

        Gizmos.color = gizmoColor;

        for (int i = 0; i < waypoints.Count; i++)
        {
            if (waypoints[i] == null) continue;

            Vector3 currentPos = waypoints[i].position;
            Gizmos.DrawSphere(currentPos, 0.35f);

            int nextIndex = (i + 1) % waypoints.Count;
            if (waypoints[nextIndex] != null)
            {
                Vector3 nextPos = waypoints[nextIndex].position;
                Gizmos.DrawLine(currentPos, nextPos);

                // Mũi tên định hướng
                Vector3 mid = (currentPos + nextPos) * 0.5f;
                Vector3 dir = (nextPos - currentPos).normalized;
                Gizmos.DrawRay(mid, (dir - Vector3.up * 0.2f).normalized * 0.4f);
            }

#if UNITY_EDITOR
            UnityEditor.Handles.color = gizmoColor;
            UnityEditor.Handles.Label(currentPos + Vector3.up * 0.5f, $"{PathName} [{i}]");
#endif
        }
    }
}
