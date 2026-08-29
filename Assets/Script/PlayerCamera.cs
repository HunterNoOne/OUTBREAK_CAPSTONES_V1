using Fusion;
using UnityEngine;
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

    private float yaw = 0f;
    private float pitch = 20f;

    public bool IsLocalPlayer => (Object == null || !Object.IsValid) || HasInputAuthority;

    private void Start()
    {
        if (playerCamera == null)
            playerCamera = GetComponentInChildren<Camera>(true);

        if (playerCamera == null)
            playerCamera = Camera.main;

        // Nếu là remote player trên mạng -> tắt camera của họ để không xung đột
        if (!IsLocalPlayer)
        {
            if (playerCamera != null && playerCamera.transform.IsChildOf(transform))
                playerCamera.gameObject.SetActive(false);
            return;
        }

        if (playerCamera != null)
        {
            playerCamera.gameObject.SetActive(true);
            playerCamera.tag = "MainCamera";

            // If the player has its own camera, disable any separate scene camera to avoid conflicts
            if (Camera.main != null && Camera.main != playerCamera)
            {
                Camera.main.gameObject.SetActive(false);
            }
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        if (!IsLocalPlayer) return;

        // Cho phép nhấn Escape để mở khóa chuột khi cần test UI / Editor
        try
        {
            if ((Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) || Input.GetKeyDown(KeyCode.Escape))
            {
                Cursor.lockState = (Cursor.lockState == CursorLockMode.Locked) ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible = (Cursor.lockState != CursorLockMode.Locked);
            }
            else if ((Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) || Input.GetMouseButtonDown(0))
            {
                if (Cursor.lockState != CursorLockMode.Locked)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
            }
        }
        catch { }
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
        if (Cursor.lockState != CursorLockMode.Locked)
            return;

        Vector2 mouseDelta = Vector2.zero;

        try
        {
            if (Mouse.current != null)
            {
                mouseDelta = Mouse.current.delta.ReadValue();
            }
        }
        catch { }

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

        pitch = Mathf.Clamp(
            pitch,
            minPitch,
            maxPitch
        );
    }

    private void FollowPlayer()
    {
        if (playerCamera == null) return;

        Quaternion rotation =
            Quaternion.Euler(pitch, yaw, 0f);

        Vector3 cameraPosition =
            transform.position + rotation * offset;

        playerCamera.transform.position =
            cameraPosition;

        playerCamera.transform.rotation =
            rotation;
    }
}