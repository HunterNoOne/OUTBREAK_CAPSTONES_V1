using Fusion;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : NetworkBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float rotationSpeed = 15f;
    [SerializeField] private float jumpForce = 6f;
    [SerializeField] private float gravity = -18f;

    // Networked velocity – synced server → all clients so puppets know vertical state
    [Networked] private float _netVertVel { get; set; }

    // Local working copy (only meaningful on the machine that has StateAuthority or runs offline)
    private float _vertVel;

    private CharacterController _cc;

    private void Awake()
    {
        _cc = GetComponent<CharacterController>();
    }

    public override void Spawned()
    {
        _netVertVel = 0f;
        _vertVel    = 0f;

        // Only the StateAuthority machine (server/host) should physically drive the CharacterController.
        // Remote client puppets are positioned by NetworkTransform – no CC needed.
        if (_cc != null)
            _cc.enabled = Object.HasStateAuthority;
    }

    // ─── Offline / Editor preview (no Fusion) ────────────────────────────────
    private void Update()
    {
        if (Runner != null && Runner.IsRunning) return;   // Fusion handles this

        var (move, jump, yaw) = GatherLocalInput();
        _vertVel = ApplyMovement(move, jump, yaw, Time.deltaTime, _vertVel);
    }

    // ─── Fusion Tick ─────────────────────────────────────────────────────────
    public override void FixedUpdateNetwork()
    {
        // ── 1. Gather input ──────────────────────────────────────────────────
        // GetInput() returns true ONLY on the machine that has InputAuthority.
        // On the Server/Host it returns true for the host's own player.
        // On a remote Client it returns true for that client's player.
        Vector2 move = Vector2.zero;
        bool    jump = false;
        float   yaw  = 0f;

        if (GetInput(out NetworkInputData data))
        {
            move = data.Move;
            jump = (bool)data.Jump;
            yaw  = data.Yaw;
        }

        // ── 2. Apply physics ─────────────────────────────────────────────────
        // Only the machine with StateAuthority actually simulates. In Fusion Host Mode,
        // the server/host has StateAuthority for all objects it spawned. The host's own
        // character has both InputAuthority AND StateAuthority on the same machine.
        if (!Object.HasStateAuthority) return;

        if (transform.position.y < -15f) { RecoverToGround(); return; }

        _vertVel    = ApplyMovement(move, jump, yaw, Runner.DeltaTime, _vertVel);
        _netVertVel = _vertVel;   // Sync to network property for interpolation hints
    }

    // ─── Core movement (used by both offline Update and networked tick) ───────
    private float ApplyMovement(Vector2 move, bool jump, float yaw, float dt, float vertVel)
    {
        bool grounded = CheckGrounded();

        if (grounded)
        {
            if (vertVel < 0f) vertVel = -0.5f;      // light floor adhesion
            if (jump)         vertVel = jumpForce;
        }
        else
        {
            vertVel = Mathf.Max(vertVel + gravity * dt, -20f);
        }

        // Horizontal movement relative to camera yaw
        Vector3 hMove = Vector3.zero;
        if (move.sqrMagnitude > 0.001f)
        {
            Vector2 clamped = move.sqrMagnitude > 1f ? move.normalized : move;
            Quaternion camRot = Quaternion.Euler(0f, yaw, 0f);
            hMove = camRot * new Vector3(clamped.x, 0f, clamped.y) * moveSpeed;

            // Rotate player to face movement direction
            Vector3 lookDir = new Vector3(hMove.x, 0f, hMove.z);
            if (lookDir.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    Quaternion.LookRotation(lookDir, Vector3.up),
                    rotationSpeed * dt);
        }

        Vector3 velocity = hMove + Vector3.up * vertVel;
        if (_cc != null && _cc.enabled)
            _cc.Move(velocity * dt);
        else
            transform.position += velocity * dt;

        return vertVel;
    }

    // ─── Helpers ─────────────────────────────────────────────────────────────
    public bool CheckGrounded()
    {
        if (_cc != null && _cc.enabled && _cc.isGrounded) return true;

        float halfH  = _cc != null ? _cc.height * 0.5f : 1.0f;
        float radius = _cc != null ? _cc.radius         : 0.5f;
        Vector3 center = _cc != null ? _cc.center : Vector3.zero;
        Vector3 bottom = transform.position + center - Vector3.up * Mathf.Max(0f, halfH - radius);
        return Physics.Raycast(bottom, Vector3.down, out _, radius + 0.15f, ~0, QueryTriggerInteraction.Ignore);
    }

    private void RecoverToGround()
    {
        Vector3 probe = new Vector3(transform.position.x, 20f, transform.position.z);
        if (Physics.Raycast(probe, Vector3.down, out RaycastHit hit, 50f, ~0, QueryTriggerInteraction.Ignore))
            TeleportTo(new Vector3(hit.point.x, hit.point.y + 1.01f, hit.point.z), transform.rotation);
        else
            TeleportTo(new Vector3(0f, 1.05f, 0f), Quaternion.identity);
    }

    public void TeleportTo(Vector3 position, Quaternion rotation)
    {
        bool wasEnabled = _cc != null && _cc.enabled;
        if (_cc != null) _cc.enabled = false;

        transform.SetPositionAndRotation(position, rotation);

        if (_cc != null && wasEnabled) _cc.enabled = true;

        _vertVel    = 0f;
        _netVertVel = 0f;
    }

    // ─── Input reading ────────────────────────────────────────────────────────
    /// <summary>
    /// Gathers local player input from New and Legacy Input Systems.
    /// Called by both NetworkManager.OnInput (for Fusion) and offline Update.
    /// </summary>
    public static (Vector2 move, bool jump, float yaw) GatherLocalInput()
    {
        Vector2 move = Vector2.zero;
        bool    jump = false;

        // New Input System
        try
        {
            if (Keyboard.current != null)
            {
                if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed)    move.y += 1f;
                if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed)  move.y -= 1f;
                if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) move.x += 1f;
                if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)  move.x -= 1f;
                if (Keyboard.current.spaceKey.isPressed) jump = true;
            }
        }
        catch { }

        // Legacy Input System fallback
        if (move == Vector2.zero && !jump)
        {
            try
            {
                move.x = Input.GetAxisRaw("Horizontal");
                move.y = Input.GetAxisRaw("Vertical");
                if (Input.GetKey(KeyCode.Space)) jump = true;
            }
            catch { }
        }

        float yaw = 0f;
        Camera cam = Camera.main;
        if (cam != null) yaw = cam.transform.eulerAngles.y;

        return (move, jump, yaw);
    }

    // Backward-compat alias
    public static (Vector2 move, bool jump, float yaw) ReadDirectLocalInput() => GatherLocalInput();
}
