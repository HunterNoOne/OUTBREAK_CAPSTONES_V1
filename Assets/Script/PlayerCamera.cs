using Fusion;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class PlayerCamera : NetworkBehaviour
{
    [SerializeField]
    private Camera playerCamera;

    [SerializeField]
    private Vector3 offset = new Vector3(0f, 2.5f, -5f);

    [SerializeField]
    private float mouseSensitivity = 0.2f;

    [SerializeField]
    private float minPitch = -35f;

    [SerializeField]
    private float maxPitch = 60f;

    [Header("Movement Bobbing Settings")]
    [SerializeField] private bool enableMovementBob = true;
    [SerializeField] private float bobFrequency = 8f;
    [SerializeField] private float bobAmount = 0.04f;

    private float yaw = 0f;
    private float pitch = 20f;
    private float bobTimer = 0f;

    private bool isCursorToggledByEscape = false;

    public bool IsLocalPlayer
    {
        get
        {
            if (Object == null || !Object.IsValid || Runner == null || !Runner.IsRunning)
                return true; // Offline / local editor mode

            return HasInputAuthority || (Runner.IsServer && Object.InputAuthority == Runner.LocalPlayer);
        }
    }

    private void Start()
    {
        SetupCamera();
    }

    public override void Spawned()
    {
        SetupCamera();
    }

    private void SetupCamera()
    {
        if (playerCamera == null)
            playerCamera = GetComponentInChildren<Camera>(true);

        if (playerCamera == null)
            playerCamera = Camera.main;

        if (IsLocalPlayer)
        {
            yaw = transform.eulerAngles.y;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

            if (playerCamera != null)
            {
                playerCamera.gameObject.SetActive(true);
                playerCamera.tag = "MainCamera";

                // In all scenes (Trieu_LobbyScene, GameScene, DoorTesting, etc.), disable other scene cameras so local player camera has full view
                Camera[] allCams = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
                foreach (var cam in allCams)
                {
                    if (cam != playerCamera && !cam.transform.IsChildOf(transform))
                    {
                        cam.gameObject.SetActive(false);
                    }
                }
            }

            // Lock cursor by default so mouse look is ready immediately
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else
        {
            // Remote player: disable camera to prevent interference
            if (playerCamera != null && playerCamera.transform.IsChildOf(transform))
            {
                playerCamera.gameObject.SetActive(false);
            }
        }
    }

    private void Update()
    {
        if (!IsLocalPlayer) return;

        HandleCursorState();
    }

    /// <summary>
    /// Checks if the Alt key (Left Alt, Right Alt, or AltGr) is currently pressed down.
    /// Supports both New Input System and Legacy Input System across all scenes and builds.
    /// </summary>
    public static bool IsAltHeld()
    {
        // New Input System
        try
        {
            if (Keyboard.current != null)
            {
                if (Keyboard.current.leftAltKey.isPressed ||
                    Keyboard.current.rightAltKey.isPressed ||
                    Keyboard.current.altKey.isPressed)
                {
                    return true;
                }
            }
        }
        catch { }

        // Legacy Input System fallback
        try
        {
            if (Input.GetKey(KeyCode.LeftAlt) ||
                Input.GetKey(KeyCode.RightAlt) ||
                Input.GetKey(KeyCode.AltGr))
            {
                return true;
            }
        }
        catch { }

        return false;
    }

    private void HandleCursorState()
    {
        // 1. While Alt is held, cursor is always free and visible so user can interact with UI in all scenes
        if (IsAltHeld())
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return;
        }

        // 2. Toggle cursor lock with Escape
        try
        {
            if ((Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) || Input.GetKeyDown(KeyCode.Escape))
            {
                isCursorToggledByEscape = !isCursorToggledByEscape;
            }
        }
        catch { }

        // 3. Left click locks cursor back if not holding Alt and not clicking on a selectable UI element
        try
        {
            if ((Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) || Input.GetMouseButtonDown(0))
            {
                bool isClickingUI = EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null;
                if (!isClickingUI && isCursorToggledByEscape)
                {
                    isCursorToggledByEscape = false;
                }
            }
        }
        catch { }

        // Apply cursor state when Alt is not held
        if (isCursorToggledByEscape)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void LateUpdate()
    {
        if (!IsLocalPlayer)
            return;

        RotateCamera();
        FollowPlayer();
    }

    private void RotateCamera()
    {
        // Do not rotate camera while holding Alt or when cursor is unlocked
        if (Cursor.lockState != CursorLockMode.Locked || IsAltHeld())
            return;

        Vector2 mouseDelta = Vector2.zero;

        // Try New Input System
        try
        {
            if (Mouse.current != null)
            {
                mouseDelta = Mouse.current.delta.ReadValue();
            }
        }
        catch { }

        // Fallback to Legacy Input System if New Input System gave zero or is not active
        if (mouseDelta == Vector2.zero)
        {
            try
            {
                mouseDelta = new Vector2(Input.GetAxis("Mouse X") * 10f, Input.GetAxis("Mouse Y") * 10f);
            }
            catch { }
        }

        yaw += mouseDelta.x * mouseSensitivity;
        pitch -= mouseDelta.y * mouseSensitivity;

        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
    }

    private void FollowPlayer()
    {
        if (playerCamera == null) return;

        // Subtle procedural head bobbing when player is moving
        Vector3 bobOffset = Vector3.zero;
        if (enableMovementBob)
        {
            var (move, _, _) = PlayerController.ReadDirectLocalInput();
            if (move.sqrMagnitude > 0.01f)
            {
                bobTimer += Time.deltaTime * bobFrequency;
                float bobY = Mathf.Sin(bobTimer) * bobAmount;
                float bobX = Mathf.Cos(bobTimer * 0.5f) * (bobAmount * 0.5f);
                bobOffset = new Vector3(bobX, bobY, 0f);
            }
            else
            {
                bobTimer = 0f;
            }
        }

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 cameraPosition = transform.position + rotation * (offset + bobOffset);

        playerCamera.transform.position = cameraPosition;
        playerCamera.transform.rotation = rotation;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!IsLocalPlayer) return;

        if (hasFocus && !IsAltHeld() && !isCursorToggledByEscape)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void OnDisable()
    {
        if (IsLocalPlayer)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}