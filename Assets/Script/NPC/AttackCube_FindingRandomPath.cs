using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Con đường trung gian mà NPC_Attack_Cube đi qua sau khi tấn công người chơi.
///
/// Luồng hoạt động:
/// 1. NPC tấn công xong → tìm AttackCube_FindingRandomPath gần nhất.
/// 2. Vào waypoint gần nhất trên path này và đi theo thứ tự.
/// 3. Mỗi lần đến waypoint, kiểm tra xem có NPC_AttackCube_Path nào trong tầm không.
/// 4. Khi tìm thấy → rời path này và chuyển sang NPC_AttackCube_Path ngẫu nhiên đó.
///
/// Đặt các Transform con trực tiếp bên dưới object này làm Waypoint, hoặc gán vào
/// danh sách <see cref="waypoints"/> trong Inspector.
/// Bật <see cref="isClosedLoop"/> để NPC vòng lại đầu path sau khi đi hết.
/// </summary>
[AddComponentMenu("OUTBREAK/NPC/AttackCube Finding Random Path")]
public class AttackCube_FindingRandomPath : MonoBehaviour
{
    [Tooltip("Các điểm trên con đường trung gian. Nếu để trống, các Transform con trực tiếp sẽ được dùng tự động.")]
    [SerializeField] private List<Transform> waypoints = new List<Transform>();

    [Tooltip("Bật: NPC đi vòng lại từ đầu sau waypoint cuối.\nTắt: NPC đảo chiều lại khi đến cuối đường.")]
    [SerializeField] private bool isClosedLoop = true;

    [Tooltip("Màu gizmo đường vẽ trong Editor.")]
    [SerializeField] private Color gizmoColor = new Color(0.2f, 0.85f, 1f, 0.9f);

    /// <summary>Số waypoint hợp lệ trên path này.</summary>
    public int WaypointCount
    {
        get
        {
            EnsureWaypoints();
            return waypoints.Count;
        }
    }

    /// <summary>Trả về index của waypoint gần <paramref name="worldPos"/> nhất.</summary>
    public int GetNearestWaypointIndex(Vector3 worldPos)
    {
        EnsureWaypoints();
        if (waypoints.Count == 0) return 0;

        int nearest = 0;
        float nearestSqr = float.MaxValue;
        for (int i = 0; i < waypoints.Count; i++)
        {
            if (waypoints[i] == null) continue;
            float sqr = (waypoints[i].position - worldPos).sqrMagnitude;
            if (sqr < nearestSqr) { nearestSqr = sqr; nearest = i; }
        }
        return nearest;
    }

    /// <summary>Trả về vị trí world-space của waypoint tại <paramref name="index"/>.</summary>
    public Vector3 GetWaypointPosition(int index)
    {
        EnsureWaypoints();
        if (waypoints.Count == 0) return transform.position;
        int clamped = Mathf.Clamp(index, 0, waypoints.Count - 1);
        return waypoints[clamped] != null ? waypoints[clamped].position : transform.position;
    }

    /// <summary>
    /// Trả về index waypoint tiếp theo sau <paramref name="current"/>.
    /// Nếu <see cref="isClosedLoop"/> = true → vòng lại 0 sau waypoint cuối.
    /// Nếu <see cref="isClosedLoop"/> = false → giữ nguyên ở cuối (NPC sẽ thoát ra).
    /// </summary>
    public int GetNextWaypointIndex(int current)
    {
        EnsureWaypoints();
        if (waypoints.Count == 0) return 0;

        int next = current + 1;
        if (next >= waypoints.Count)
            return isClosedLoop ? 0 : waypoints.Count - 1;
        return next;
    }

    // ─────────────────────────────────────────────────────────────────────
    // INTERNAL
    // ─────────────────────────────────────────────────────────────────────

    /// <summary>Nếu waypoints list trống, tự lấy tất cả Transform con trực tiếp.</summary>
    private void EnsureWaypoints()
    {
        waypoints.RemoveAll(w => w == null);
        if (waypoints.Count > 0) return;

        foreach (Transform child in transform)
        {
            if (child != null)
                waypoints.Add(child);
        }
    }

    private void OnValidate()
    {
        // Dọn null khỏi list khi user chỉnh trong Inspector
        waypoints.RemoveAll(w => w == null);
    }

    // ─────────────────────────────────────────────────────────────────────
    // GIZMOS
    // ─────────────────────────────────────────────────────────────────────

    private void OnDrawGizmos()
    {
        DrawPathGizmos(new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 0.45f));
    }

    private void OnDrawGizmosSelected()
    {
        DrawPathGizmos(gizmoColor);
    }

    private void DrawPathGizmos(Color color)
    {
        EnsureWaypoints();
        if (waypoints == null || waypoints.Count == 0) return;

        Gizmos.color = color;
        for (int i = 0; i < waypoints.Count; i++)
        {
            if (waypoints[i] == null) continue;

            // Vẽ hình cầu nhỏ tại mỗi waypoint
            Gizmos.DrawWireSphere(waypoints[i].position, 0.35f);

            // Vẽ đường nối đến waypoint tiếp theo
            int nextIdx = i + 1;
            if (nextIdx < waypoints.Count && waypoints[nextIdx] != null)
            {
                Gizmos.DrawLine(waypoints[i].position, waypoints[nextIdx].position);
            }
            else if (nextIdx >= waypoints.Count && isClosedLoop && waypoints.Count > 1 && waypoints[0] != null)
            {
                // Vẽ đường khép vòng về điểm đầu (nét đứt bằng cách vẽ nhiều đoạn ngắn)
                DrawDashedLine(waypoints[i].position, waypoints[0].position, color);
            }
        }

        // Label tên path để phân biệt khi có nhiều path trong scene
#if UNITY_EDITOR
        UnityEditor.Handles.color = color;
        if (waypoints.Count > 0 && waypoints[0] != null)
            UnityEditor.Handles.Label(waypoints[0].position + Vector3.up * 0.6f, gameObject.name);
#endif
    }

    private static void DrawDashedLine(Vector3 from, Vector3 to, Color color)
    {
        float dashLength = 0.4f;
        float totalLen = Vector3.Distance(from, to);
        if (totalLen < 0.01f) return;

        Vector3 dir = (to - from) / totalLen;
        float traveled = 0f;
        bool draw = true;
        while (traveled < totalLen)
        {
            float segEnd = Mathf.Min(traveled + dashLength, totalLen);
            if (draw)
                Gizmos.DrawLine(from + dir * traveled, from + dir * segEnd);
            traveled = segEnd;
            draw = !draw;
        }
    }
}
