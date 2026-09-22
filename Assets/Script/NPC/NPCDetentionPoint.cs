using UnityEngine;

/// <summary>Điểm giam người chơi khi bị NPC_Attack_Cube bắt. Đặt trong khu vực phòng giam của map.</summary>
[AddComponentMenu("OUTBREAK/NPC/Detention Point")]
public class NPCDetentionPoint : MonoBehaviour
{
    [SerializeField, Min(0f)] private float spawnHeight = 0.1f;
    public Vector3 Position => transform.position + Vector3.up * spawnHeight;

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(Position, new Vector3(2f, 2f, 2f));
    }
}
