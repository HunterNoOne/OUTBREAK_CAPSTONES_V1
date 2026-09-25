using UnityEngine;

public partial class PlayerController
{
    // Compatibility surface used by Trieu_Add_Task's NPC Attack Cube.
    public void ApplyNPCStun(float duration = 10f)
    {
        if (!HasStateAuthority) return;
        _stunTimeRemaining = Mathf.Max(_stunTimeRemaining, Mathf.Clamp(duration, 0.1f, 60f));
    }

    public void ApplyNPCDetention(float duration = 25f)
    {
        if (!HasStateAuthority) return;
        _stunTimeRemaining = Mathf.Max(_stunTimeRemaining, Mathf.Clamp(duration, 0.1f, 60f));
    }

    public void TeleportByNPC(Vector3 position)
    {
        if (!HasStateAuthority) return;
        if (characterController != null) characterController.enabled = false;
        transform.position = position;
        verticalVelocity = 0f;
        if (characterController != null) characterController.enabled = true;
    }
}
