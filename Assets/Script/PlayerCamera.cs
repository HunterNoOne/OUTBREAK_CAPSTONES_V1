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

    public static float CurrentYaw { get; private set; } = 0f;
    public static float CurrentPitch { get; private set; } = 35f;

    private float _nextPlayFollowCheckTime;
    private Transform _cachedPlayFollow;

    private Vector3 GetTargetPivot()
    {
        if (Time.time >= _nextPlayFollowCheckTime || _cachedPlayFollow == null || !_cachedPlayFollow.gameObject.activeInHierarchy || 
            (_cachedPlayFollow.GetComponentInParent<Animator>() != null && !_cachedPlayFollow.GetComponentInParent<Animator>().enabled))
        {
            _nextPlayFollowCheckTime = Time.time + 0.5f;
            _cachedPlayFollow = null;
            foreach (Transform child in GetComponentsInChildren<Transform>(false))
            {
                if (child.name.Equals("playfolow", System.StringComparison.OrdinalIgnoreCase) ||
                    child.name.Equals("playfollow", System.StringComparison.OrdinalIgnoreCase) ||
                    child.name.Equals("CameraFollow", System.StringComparison.OrdinalIgnoreCase))
                {
                    // Ignore pivot if its character model (Animator) is disabled
                    Animator parentAnim = child.GetComponentInParent<Animator>();
                    if (parentAnim != null && !parentAnim.enabled)
                        continue;

                    _cachedPlayFollow = child;
                    break;
                }
            }
        }

        if (_cachedPlayFollow != null && _cachedPlayFollow.gameObject.activeInHierarchy)
            return _cachedPlayFollow.position;

        return transform.position + Vector3.up * 1.2f;
    }

    public Ray GetAimRay(float yaw, float pitch)
    {
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 pivot = GetTargetPivot();
        Vector3 castDirection = rotation * offset.normalized;
        float distance = offset.magnitude;
        var scene = gameObject.scene.GetPhysicsScene();
        if (scene.SphereCast(pivot, collisionRadius, castDirection, out RaycastHit hit,
            distance, collisionMask, QueryTriggerInteraction.Ignore))
            distance = Mathf.Clamp(hit.distance - 0.05f, minDistance, distance);
        return new Ray(pivot + castDirection * distance, rotation * Vector3.forward);
    }

    /// <summary>Camera thành phần của player, dùng bởi HeldItemController để gắn Viewmodel.</summary>
    public Camera Camera => playerCamera;

    // Khoảng cách hiện tại (được smooth khi collision xảy ra)
    private float _currentDistance;
    private float _desiredDistance;

    // Pivot được ổn định và làm mượt để chống rung lắc khi nhân vật Idle
    private Vector3 _currentPivot;
    private bool _hasPivot = false;

    // ─────────────────────────────────────────────────────────────────────
    private void Start()
    {
        string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (sceneName.Contains("Lobby"))
        {
            bool inRoom = (OUTBREAK.Lobby.LobbyCoordinator.Instance != null && OUTBREAK.Lobby.LobbyCoordinator.Instance.IsInRoom);
            if (!inRoom)
            {
                if (playerCamera == null)
                    playerCamera = GetComponentInChildren<Camera>(true);

                if (playerCamera != null && playerCamera.transform.IsChildOf(transform))
                {
                    playerCamera.gameObject.SetActive(false);
                }

                enabled = false;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                return;
            }
        }

        _desiredDistance = offset.magnitude;
        _currentDistance = _desiredDistance;

        // 1. Tắt Root Motion của Animator để animation idle không bao giờ giật/lắc transform nhân vật
        var anim = GetComponentInChildren<Animator>();
        if (anim != null)
        {
            anim.applyRootMotion = false;
        }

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
            playerCamera.nearClipPlane = 0.05f;
            playerCamera.gameObject.SetActive(true);

            if (oldMain != null && oldMain != playerCamera)
            {
                _disabledSceneCamera = oldMain;
                oldMain.gameObject.SetActive(false);
            }

            playerCamera.tag = "MainCamera";

            var conditions = playerCamera.GetComponent<PlayerConditionPresenter>() ?? playerCamera.gameObject.AddComponent<PlayerConditionPresenter>();
            conditions.Bind(GetComponent<OUTBREAK.Game.PlayerState>(), playerCamera);

            // 2. Tách Camera ra khỏi cây phân cấp nhân vật (nếu đang là con của Player)
            // để camera hoàn toàn độc lập trong World space, không bị ảnh hưởng bởi scale (2.8x), xoay hoặc lắc của model
            if (playerCamera.transform.IsChildOf(transform))
            {
                playerCamera.transform.SetParent(null);
            }

            // 3. Đảm bảo camera của local player hiển thị layer Viewmodel (First-Person item)
            int vmLayer = LayerMask.NameToLayer("Viewmodel");
            if (vmLayer >= 0)
            {
                playerCamera.cullingMask |= (1 << vmLayer);
            }

            // Ẩn model của bản thân khỏi camera local
            // Dùng layer "LocalPlayer" riêng để tránh ẩn nhầm model của player khác
            int localPlayerLayer = LayerMask.NameToLayer("LocalPlayer");
            if (localPlayerLayer >= 0)
            {
                // Đổi tất cả renderer của nhân vật mình sang layer "LocalPlayer"
                foreach (var r in GetComponentsInChildren<Renderer>(true))
                    r.gameObject.layer = localPlayerLayer;

                // Camera của mình KHÔNG nhìn thấy layer "LocalPlayer" (tức là không nhìn thấy model của mình)
                playerCamera.cullingMask &= ~(1 << localPlayerLayer);
            }
            else
            {
                // Fallback nếu chưa tạo layer "LocalPlayer": không ẩn gì cả (player vẫn thấy nhau)
                Debug.LogWarning("[PlayerCamera] Không tìm thấy Layer 'LocalPlayer'. Hãy tạo layer này trong Project Settings > Tags and Layers để ẩn model của mình khỏi camera.");
            }
        }

        // 4. Luôn loại trừ Layer của Player khỏi collisionMask để tránh tự va chạm với nhân vật
        collisionMask &= ~(1 << gameObject.layer);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible   = false;
    }

    private void OnDestroy()
    {
        // Khi player bị hủy (đổi scene / disconnect), dọn dẹp camera đã tách ra ngoài root
        if (playerCamera != null && playerCamera.gameObject != null)
        {
            Destroy(playerCamera.gameObject);
        }
        RestoreSceneCamera();
    }

    // ─────────────────────────────────────────────────────────────────────
    private void LateUpdate()
    {
        if (!HasInputAuthority) return;

        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.Contains("Lobby"))
        {
            bool inRoom = (OUTBREAK.Lobby.LobbyCoordinator.Instance != null && OUTBREAK.Lobby.LobbyCoordinator.Instance.IsInRoom);
            if (!inRoom)
            {
                enabled = false;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                return;
            }
        }

        UpdateCursorState();
        FollowPlayer();
    }

    private bool _isCursorFreeToggled = false;

    private void UpdateCursorState()
    {
        // Khi Menu Tạm Dừng hoặc Túi đồ Inventory hoặc Menu Lobby đang mở, giữ chuột tự do và ngừng xoay camera
        bool isLobbyMenuOpen = OUTBREAK.Lobby.LobbyCoordinator.Instance != null && OUTBREAK.Lobby.LobbyCoordinator.Instance.IsAnyLobbyMenuOpen();
        if (OUTBREAK.UI.GamePauseUI.IsGamePaused || Outbreak.UI.InventoryUIManager.IsBagOpen || isLobbyMenuOpen)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return;
        }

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
        // Lấy Pivot từ điểm PlayFollow của model hiện tại hoặc dùng mặc định
        Vector3 targetPivot = GetTargetPivot();

        if (!_hasPivot)
        {
            _currentPivot = targetPivot;
            _hasPivot = true;
        }
        else
        {
            // Deadzone chống rung lắc: nếu nhân vật đứng yên (độ lệch vị trí < 3mm), giữ nguyên pivot 100% không rung lắc
            float dist = Vector3.Distance(_currentPivot, targetPivot);
            if (dist > 0.003f)
            {
                _currentPivot = Vector3.Lerp(_currentPivot, targetPivot, Time.deltaTime * 20f);
            }
        }

        Vector3 pivot = _currentPivot;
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

    private static Camera _disabledSceneCamera;

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        base.Despawned(runner, hasState);
        RestoreSceneCamera();
    }


    public static void RestoreSceneCamera()
    {
        if (_disabledSceneCamera != null)
        {
            _disabledSceneCamera.gameObject.SetActive(true);
            _disabledSceneCamera.enabled = true;
            _disabledSceneCamera.tag = "MainCamera";
            _disabledSceneCamera = null;
        }
    }
}