using Fusion;
using UnityEngine;

public struct NetworkInputData : INetworkInput
{
    public Vector2 Move;
    public float Yaw;
    public float Pitch;
    public NetworkBool Jump;
    public NetworkBool Interact;
    public NetworkBool Cancel;
    public NetworkBool Sprint;
    public NetworkBool SlowWalk;
    public NetworkBool Attack;

    // Infected abilities. 1 Fever, 2 Contaminated Strike, 3 Paralysis, 4 Outbreak.
    public NetworkBool Ability1;
    public NetworkBool UpgradeFever;
    public NetworkBool Ability2;
    public NetworkBool Ability3;
    public NetworkBool Ability4;
    public NetworkBool CancelAbility;
    public NetworkBool EvolveHold;

    // ── Inventory ──────────────────────────────────────────────────────────
    /// <summary>Phím G: Thả đồ nhẹ xuống đất</summary>
    public NetworkBool DropItem;
    /// <summary>Click chuột phải: Chọi mạnh đồ về phía trước</summary>
    public NetworkBool ThrowItem;
    /// <summary>Giữ chuột phải: Ngắm bắn súng</summary>
    public NetworkBool Aim;
    /// <summary>Phím F: Sử dụng vật phẩm đang cầm</summary>
    public NetworkBool UseItem;
    /// <summary>Ô toolbar đang được chọn (0-3). -1 = không chọn ô nào</summary>
    public int SelectedToolbarSlot;
}
