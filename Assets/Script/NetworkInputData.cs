using Fusion;
using UnityEngine;

public struct NetworkInputData : INetworkInput
{
    public Vector2 Move;
    public float Yaw;
    public NetworkBool Jump;
    public NetworkBool Interact;
    public NetworkBool Cancel;
    public NetworkBool Sprint;
    public NetworkBool SlowWalk;
    public NetworkBool Attack;

    // ── Inventory ──────────────────────────────────────────────────────────
    /// <summary>Phím G: Thả đồ nhẹ xuống đất</summary>
    public NetworkBool DropItem;
    /// <summary>Click chuột phải: Chọi mạnh đồ về phía trước</summary>
    public NetworkBool ThrowItem;
    /// <summary>Phím F: Sử dụng vật phẩm đang cầm</summary>
    public NetworkBool UseItem;
    /// <summary>Ô toolbar đang được chọn (0-3). -1 = không chọn ô nào</summary>
    public int SelectedToolbarSlot;
}
