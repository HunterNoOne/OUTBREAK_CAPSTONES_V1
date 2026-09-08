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
}

