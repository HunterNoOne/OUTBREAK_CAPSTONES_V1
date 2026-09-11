using Fusion;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCamera : NetworkBehaviour
{
    [SerializeField]
    private Camera playerCamera;

    [SerializeField]
    private Vector3 offset = new Vector3(0f, 5f, -7f);

    [SerializeField]
    private float mouseSensitivity = 0.2f;

    [SerializeField]
    private float minPitch = 10f;

    [SerializeField]
    private float maxPitch = 60f;

    private float yaw = 0f;
    private float pitch = 35f;


    private void Start()
    {
        if (playerCamera == null)
            playerCamera = GetComponentInChildren<Camera>(true);

        if (playerCamera == null)
            playerCamera = Camera.main;

        if (!HasInputAuthority)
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


    private void LateUpdate()
    {
        if (!HasInputAuthority)
            return;

        bool isAltPressed = Keyboard.current != null && Keyboard.current.leftAltKey.isPressed;

        if (isAltPressed)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            RotateCamera();
        }

        FollowPlayer();
    }


    private void RotateCamera()
    {
        if (Mouse.current == null)
            return;

        Vector2 mouseDelta = Mouse.current.delta.ReadValue();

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