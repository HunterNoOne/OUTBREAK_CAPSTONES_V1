using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Con đường trung gian để NPC_Robot di chuyển chuyển giao giữa các NPC_Robot_Path,
/// hoặc sử dụng khi Robot đuổi bắt Infected đi quá xa để dẫn đường quay về.
/// </summary>
[SelectionBase]
[AddComponentMenu("OUTBREAK/NPC/NPC Finding Path")]
public class NPCFindingPath : MonoBehaviour
{
    [Tooltip("Tên định danh của tuyến đường kết nối")]
    [SerializeField] private string pathName;

    [Tooltip("Danh sách các waypoint trên tuyến tìm đường. Nếu để trống, tự lấy các Transform con.")]
    [SerializeField] private List<Transform> waypoints = new List<Transform>();

    [Tooltip("Bật: Tuyến tìm đường đi vòng lặp khép kín liên tục (Loop).\nTắt: Tuyến thẳng kết thúc ở điểm cuối.")]
    [SerializeField] private bool isClosedLoop = true;

    [Tooltip("Màu Gizmo hiển thị trong Scene View.")]
    [SerializeField] private Color gizmoColor = new Color(1f, 0.7f, 0.1f, 0.9f); // Amber / Orange

    public string PathName => string.IsNullOrEmpty(pathName) ? gameObject.name : pathName;
    public bool IsClosedLoop => isClosedLoop;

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
            NPCRobotManager.Instance.RegisterFindingPath(this);
        }
    }

    private void OnDestroy()
    {
        if (NPCRobotManager.Instance != null)
        {
            NPCRobotManager.Instance.UnregisterFindingPath(this);
        }
    }

    /// <summary>
    /// Đảm bảo danh sách waypoint không rỗng bằng cách lấy các Transform con.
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

    public void SetClosedLoop(bool loop)
    {
        isClosedLoop = loop;
    }

    /// <summary>
    /// Lấy waypoint kế tiếp theo chiều tiến hoặc lùi.
    /// Nếu isClosedLoop = true: tự động quay vòng lặp về 0 (hoặc ngược lại).
    /// Nếu isClosedLoop = false: kẹp trong phạm vi danh sách.
    /// </summary>
    public int GetNextWaypointIndex(int currentIndex, bool reverse = false)
    {
        EnsureWaypoints();
        if (waypoints.Count == 0) return 0;

        if (isClosedLoop)
        {
            int step = reverse ? -1 : 1;
            return ((currentIndex + step) % waypoints.Count + waypoints.Count) % waypoints.Count;
        }

        int next = reverse ? currentIndex - 1 : currentIndex + 1;
        return Mathf.Clamp(next, 0, waypoints.Count - 1);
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
            Gizmos.DrawSphere(currentPos, 0.3f);

            if (isClosedLoop)
            {
                int nextIndex = (i + 1) % waypoints.Count;
                if (waypoints[nextIndex] != null)
                {
                    Vector3 nextPos = waypoints[nextIndex].position;
                    Gizmos.DrawLine(currentPos, nextPos);

                    // Mũi tên định hướng vòng lặp (Loop indicator)
                    Vector3 mid = (currentPos + nextPos) * 0.5f;
                    Vector3 dir = (nextPos - currentPos).normalized;
                    if (dir != Vector3.zero)
                    {
                        Gizmos.DrawRay(mid, (dir - Vector3.up * 0.2f).normalized * 0.4f);
                    }
                }
            }
            else if (i < waypoints.Count - 1 && waypoints[i + 1] != null)
            {
                Vector3 nextPos = waypoints[i + 1].position;
                Gizmos.DrawLine(currentPos, nextPos);

                Vector3 mid = (currentPos + nextPos) * 0.5f;
                Vector3 dir = (nextPos - currentPos).normalized;
                if (dir != Vector3.zero)
                {
                    Gizmos.DrawRay(mid, (dir - Vector3.up * 0.2f).normalized * 0.4f);
                }
            }

#if UNITY_EDITOR
            UnityEditor.Handles.color = gizmoColor;
            UnityEditor.Handles.Label(currentPos + Vector3.up * 0.45f, $"{PathName} (Finding Loop) [{i}]");
#endif
        }
    }
}

