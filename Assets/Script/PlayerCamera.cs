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

        string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        bool isLobby = currentScene.Contains("Lobby") || currentScene.Contains("Login");

        if (IsLocalPlayer)
        {
            if (playerCamera != null)
            {
                playerCamera.gameObject.SetActive(true);
                playerCamera.tag = "MainCamera";

                // In gameplay scene, disable background scene cameras to give control to player camera
                if (!isLobby)
                {
                    Camera[] allCams = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
                    foreach (var cam in allCams)
                    {
                        if (cam != playerCamera && !cam.transform.IsChildOf(transform))
                        {
                            cam.gameObject.SetActive(false);
                        }
                    }
                }
            }

            if (!isLobby)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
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

        string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (currentScene.Contains("Lobby") || currentScene.Contains("Login"))
        {
            return;
        }

        // Toggle mouse cursor lock with Escape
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

        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
    }

    private void FollowPlayer()
    {
        if (playerCamera == null) return;

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 cameraPosition = transform.position + rotation * offset;

        playerCamera.transform.position = cameraPosition;
        playerCamera.transform.rotation = rotation;
    }
}