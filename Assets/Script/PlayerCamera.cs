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
        if (!HasInputAuthority)
        {
            playerCamera.gameObject.SetActive(false);
            return;
        }

        playerCamera.gameObject.SetActive(true);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }


    private void LateUpdate()
    {
        if (!HasInputAuthority)
            return;

        RotateCamera();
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