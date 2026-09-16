using Fusion;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCamera : NetworkBehaviour
{
    [SerializeField] private Camera playerCamera;

    [Header("Camera Offset")]
    [SerializeField] private Vector3 offset = new Vector3(0f, 5f, -7f);

    [Header("Mouse Settings")]
    [SerializeField] private float mouseSensitivity = 0.2f;
    [SerializeField] private float minPitch = 10f;
    [SerializeField] private float maxPitch = 60f;

    [Header("Camera Collision (tránh chui vào model)")]
    [Tooltip("Khoảng cách tối thiểu từ pivot đến camera (không bao giờ chui vào model)")]
    [SerializeField] private float minDistance = 0.5f;

    [Tooltip("Bán kính SphereCast — nhỏ thì sát tường hơn, lớn thì an toàn hơn")]
    [SerializeField] private float collisionRadius = 0.2f;

    [Tooltip("Tốc độ camera thu ngắn lại khi bị chặn")]
    [SerializeField] private float zoomInSpeed  = 20f;

    [Tooltip("Tốc độ camera giãn ra khi hết chướng ngại vật")]
    [SerializeField] private float zoomOutSpeed = 4f;

    [Tooltip("Layer của Player — camera sẽ bỏ qua layer này để không tự va chạm với mình")]
    [SerializeField] private LayerMask collisionMask = ~0; // mặc định: tất cả layer

    // ─────────────────────────────────────────────────────────────────────
    private float _yaw   = 0f;
    private float _pitch = 35f;

    /// <summary>Góc yaw hiện tại — đọc bởi PlayerController để xác định hướng di chuyển.</summary>
    public float Yaw => _yaw;

    // Khoảng cách hiện tại (được smooth khi collision xảy ra)
    private float _currentDistance;
    private float _desiredDistance;

    // ─────────────────────────────────────────────────────────────────────
    private void Start()
    {
        _desiredDistance = offset.magnitude;
        _currentDistance = _desiredDistance;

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

            if (Camera.main != null && Camera.main != playerCamera)
                Camera.main.gameObject.SetActive(false);
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible   = false;
    }

    // ─────────────────────────────────────────────────────────────────────
    private void LateUpdate()
    {
        if (!HasInputAuthority) return;

        UpdateCursorState();
        FollowPlayer();
    }

    private bool _isCursorFreeToggled = false;

    private void UpdateCursorState()
    {
        // Toggle con trỏ chuột tự do khi nhấn nút cuộn / con lăn chuột (Middle Click)
        if (Mouse.current != null && Mouse.current.middleButton.wasPressedThisFrame)
        {
            _isCursorFreeToggled = !_isCursorFreeToggled;
        }

        bool isAltPressed = Keyboard.current != null && Keyboard.current.leftAltKey.isPressed;
        bool isCursorFree = isAltPressed || _isCursorFreeToggled;

        if (isCursorFree)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible   = true;
        }
        else
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible   = false;
            RotateCamera();
        }
    }

    // ─────────────────────────────────────────────────────────────────────
    private void RotateCamera()
    {
        if (Mouse.current == null) return;

        Vector2 mouseDelta = Mouse.current.delta.ReadValue();

        _yaw   += mouseDelta.x * mouseSensitivity;
        _pitch -= mouseDelta.y * mouseSensitivity;
        _pitch  = Mathf.Clamp(_pitch, minPitch, maxPitch);
    }

    // ─────────────────────────────────────────────────────────────────────
    private void FollowPlayer()
    {
        if (playerCamera == null) return;

        Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);

        // Hướng camera (từ pivot ra sau nhân vật)
        Vector3 offsetDir = offset.normalized;   // hướng chuẩn hóa
        float   wantedDist = offset.magnitude;   // khoảng cách mong muốn gốc

        // ── Camera Collision: SphereCast từ pivot về hướng camera ──────────
        // Pivot = vị trí nhân vật + một chút lên cao (ngang tầm thân trên)
        Vector3 pivot = transform.position + Vector3.up * 1.2f;
        Vector3 castDir = rotation * offsetDir;   // hướng trong world-space

        float safeDistance = wantedDist;

        if (Physics.SphereCast(
                pivot,
                collisionRadius,
                castDir,
                out RaycastHit hit,
                wantedDist,
                collisionMask,
                QueryTriggerInteraction.Ignore))
        {
            // Có vật cản → giới hạn khoảng cách, nhưng không nhỏ hơn minDistance
            safeDistance = Mathf.Clamp(hit.distance - 0.05f, minDistance, wantedDist);
        }

        // Smooth distance: thu nhanh, giãn chậm (cảm giác tự nhiên)
        float lerpSpeed = (safeDistance < _currentDistance) ? zoomInSpeed : zoomOutSpeed;
        _currentDistance = Mathf.Lerp(_currentDistance, safeDistance, Time.deltaTime * lerpSpeed);

        // Đặt vị trí và hướng camera
        Vector3 cameraPosition = pivot + castDir * _currentDistance;

        playerCamera.transform.position = cameraPosition;
        playerCamera.transform.rotation = rotation;
    }
}