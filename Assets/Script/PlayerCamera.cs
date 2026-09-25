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

    /// <summary>
    /// Yaw của local player camera — cập nhật ngay khi chuột di chuyển (trước LateUpdate).
    /// Dùng cho OnInput() của Fusion để tránh lag 1 frame so với cam.transform.eulerAngles.y.
    /// </summary>
    public static System.Collections.Generic.Dictionary<NetworkRunner, float> CurrentYaws = new System.Collections.Generic.Dictionary<NetworkRunner, float>();
    public static System.Collections.Generic.Dictionary<NetworkRunner, float> CurrentPitchs = new System.Collections.Generic.Dictionary<NetworkRunner, float>();

    // Giữ lại fallback cho code cũ nêú có (tạm thời)
    public static float CurrentYaw { get; private set; } = 0f;
    public static float CurrentPitch { get; private set; } = 35f;

    public Ray GetAimRay(float yaw, float pitch)
    {
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 pivot = transform.position + Vector3.up * 1.2f;
        Vector3 castDirection = rotation * offset.normalized;
        float distance = offset.magnitude;
        var scene = gameObject.scene.GetPhysicsScene();
        if (scene.SphereCast(pivot, collisionRadius, castDirection, out RaycastHit hit,
            distance, collisionMask, QueryTriggerInteraction.Ignore))
            distance = Mathf.Clamp(hit.distance - 0.05f, minDistance, distance);
        return new Ray(pivot + castDirection * distance, rotation * Vector3.forward);
    }

    // Khoảng cách hiện tại (được smooth khi collision xảy ra)
    private float _currentDistance;
    private float _desiredDistance;

    // ─────────────────────────────────────────────────────────────────────
    public override void Spawned()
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
            Camera oldMain = Camera.main;
            playerCamera.gameObject.SetActive(true);
            
            if (oldMain != null && oldMain != playerCamera)
                oldMain.gameObject.SetActive(false);

            playerCamera.tag = "MainCamera";
            var conditions = playerCamera.GetComponent<PlayerConditionPresenter>() ?? playerCamera.gameObject.AddComponent<PlayerConditionPresenter>();
            conditions.Bind(GetComponent<OUTBREAK.Game.PlayerState>(), playerCamera);
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible   = false;
    }

    // ─────────────────────────────────────────────────────────────────────
    private void LateUpdate()
    {
        if (!HasInputAuthority) return;

        bool isAltPressed = Keyboard.current != null && Keyboard.current.leftAltKey.isPressed;

        if (isAltPressed)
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

        FollowPlayer();
    }

    // ─────────────────────────────────────────────────────────────────────
    private void RotateCamera()
    {
        if (Mouse.current == null) return;

        Vector2 mouseDelta = Mouse.current.delta.ReadValue();

        _yaw   += mouseDelta.x * mouseSensitivity;
        _pitch -= mouseDelta.y * mouseSensitivity;
        _pitch  = Mathf.Clamp(_pitch, minPitch, maxPitch);

        // Cập nhật static ngay sau khi tính toán để OnInput() đọc được giá trị mới nhất
        CurrentYaw   = _yaw;
        CurrentPitch = _pitch;
        if (Runner != null)
        {
            CurrentYaws[Runner] = _yaw;
            CurrentPitchs[Runner] = _pitch;
        }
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
