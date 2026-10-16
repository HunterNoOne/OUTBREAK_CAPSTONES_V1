using Fusion;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCamera : NetworkBehaviour
{
    [SerializeField] private Camera playerCamera;

    [Header("Camera Offset (First-Person)")]
    [Tooltip("Vị trí mắt của nhân vật (so với vị trí chân)")]
    [SerializeField] private Vector3 offset = new Vector3(0f, 1.6f, 0f);

    [Header("Mouse Settings")]
    [SerializeField] private float mouseSensitivity = 0.2f;
    [Tooltip("Góc ngửa lên tối đa (âm)")]
    [SerializeField] private float minPitch = -85f;
    [Tooltip("Góc cúi xuống tối đa (dương)")]
    [SerializeField] private float maxPitch = 85f;

    [Tooltip("Layer của Player — camera sẽ bỏ qua layer này để không tự va chạm với mình")]
    [SerializeField] private LayerMask collisionMask = ~0; // mặc định: tất cả layer

    [Header("Infected Camera")]
    [Tooltip("Chỗ đặt camera lúc đi và chạy, tính từ cổ. X dương = sang phải, Y dương = lên, Z dương = tiến về phía mắt để thấy tay. Z âm sẽ lùi ra sau lưng.")]
    [SerializeField] private Vector3 infectedCameraOffset = new Vector3(0f, -0.18f, 0.24f);

    [Header("Infected Attack Camera — góc nhìn thứ nhất")]
    [Tooltip("Chỗ đặt camera lúc đánh, tính từ cổ. Giữ gần ô Infected Camera Offset, chỉ kéo gần tay đang vung. X dương = sang phải, Y dương = lên, Z dương = về phía trước.")]
    [SerializeField] private Vector3 infectedAttackLocalOffset = new Vector3(0f, -0.22f, 0.18f);
    [Tooltip("Xoay thêm lúc đánh, đơn vị độ. X dương = cúi xuống tay, Y âm = quay về phía tay trái, Z = nghiêng.")]
    [SerializeField] private Vector3 infectedAttackEulerOffset = new Vector3(5f, 0f, 0f);
    [SerializeField, Min(0.1f)] private float infectedAttackCameraDuration = 0.95f;
    [SerializeField, Range(0f, 20f)] private float infectedAttackFovKick = 0f;

    [Header("Third-Person Collision (Infected)")]
#pragma warning disable CS0414
    [SerializeField] private float collisionRadius = 0.2f;
    [SerializeField] private float minDistance = 0.5f;
    [SerializeField] private float zoomInSpeed = 20f;
    [SerializeField] private float zoomOutSpeed = 10f;
#pragma warning restore CS0414
    
    private bool _hasPivot;
    private Vector3 _currentPivot;
    private float _desiredDistance;
    private float _currentDistance;

    [HideInInspector] public float AdditionalFOV = 0f;
    private PlayerController _playerController;

    // ─────────────────────────────────────────────────────────────────────
    private float _yaw   = 0f;
    private float _pitch = 0f;

    /// <summary>Góc yaw hiện tại — đọc bởi PlayerController để xác định hướng di chuyển.</summary>
    public float Yaw => _yaw;

    /// <summary>
    /// Yaw của local player camera — cập nhật ngay khi chuột di chuyển (trước LateUpdate).
    /// Dùng cho OnInput() của Fusion để tránh lag 1 frame so với cam.transform.eulerAngles.y.
    /// </summary>
    public static System.Collections.Generic.Dictionary<NetworkRunner, float> CurrentYaws = new System.Collections.Generic.Dictionary<NetworkRunner, float>();
    public static System.Collections.Generic.Dictionary<NetworkRunner, float> CurrentPitchs = new System.Collections.Generic.Dictionary<NetworkRunner, float>();

    public static float CurrentYaw { get; private set; } = 0f;
    public static float CurrentPitch { get; private set; } = 0f;

    private float _nextPlayFollowCheckTime;
    private Transform _cachedPlayFollow;
    private float _infectedAttackTimeRemaining;
    private float _activeAttackDuration;
    private float _baseFieldOfView = 60f;
    private int _localPlayerLayer = -1;
    private OUTBREAK.Game.PlayerState _cameraPlayerState;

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
        if (IsInfectedCameraView() && playerCamera != null)
            return new Ray(playerCamera.transform.position, rotation * Vector3.forward);

        Vector3 cameraPosition = transform.position + rotation * offset; // Tính toán vị trí tương đối
        
        // Trong FPS, tia bắn ra trực tiếp từ vị trí mắt camera theo hướng nhìn (forward)
        return new Ray(cameraPosition, rotation * Vector3.forward);
    }

    /// <summary>Camera thành phần của player, dùng bởi HeldItemController để gắn Viewmodel.</summary>
    public Camera Camera => playerCamera;

    private bool _didDetachChildCamera = false;

    // ─────────────────────────────────────────────────────────────────────
    public override void Spawned()
    {
        string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        bool isLobby = sceneName.Contains("Lobby");

        // Khởi tạo FPS camera
        if (playerCamera != null)
        {
            playerCamera.nearClipPlane = 0.01f;
        }

        _cameraPlayerState = GetComponent<OUTBREAK.Game.PlayerState>();
        _desiredDistance = GetActiveCameraOffset().magnitude;
        _currentDistance = _desiredDistance;

        _playerController = GetComponent<PlayerController>();

        // 1. Tắt Root Motion của Animator để animation idle không bao giờ giật/lắc transform nhân vật
        var anim = Outbreak.Infected.InfectedAnimatorResolver.Find(gameObject);
        if (anim != null)
        {
            anim.applyRootMotion = false;
        }

        if (!HasInputAuthority)
        {
            if (playerCamera != null && playerCamera.transform.IsChildOf(transform))
                playerCamera.gameObject.SetActive(false);
            return;
        }

        // 4. Luôn loại trừ Layer của Player khỏi collisionMask để tránh tự va chạm với nhân vật
        collisionMask &= ~(1 << gameObject.layer);

        bool inRoom = !isLobby || (OUTBREAK.Lobby.LobbyCoordinator.Instance != null && OUTBREAK.Lobby.LobbyCoordinator.Instance.IsInRoom);
        if (inRoom)
        {
            EnsureCameraInitialized();
            _yaw = transform.eulerAngles.y;
            CurrentYaw = _yaw;
            if (Runner != null) CurrentYaws[Runner] = _yaw;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else
        {
            // Trong Lobby nhưng chưa vào phòng: để chuột tự do
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    private void EnsureCameraInitialized()
    {
        if (playerCamera == null)
            playerCamera = GetComponentInChildren<Camera>(true);

        if (playerCamera == null)
            playerCamera = Camera.main;

        if (playerCamera != null)
        {
            Camera oldMain = Camera.main;
            playerCamera.nearClipPlane = 0.05f;
            _baseFieldOfView = playerCamera.fieldOfView;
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
            if (playerCamera.transform.IsChildOf(transform))
            {
                _didDetachChildCamera = true;
                playerCamera.transform.SetParent(null);
            }

            // 3. Đảm bảo camera của local player hiển thị layer Viewmodel (First-Person item)
            int vmLayer = LayerMask.NameToLayer("Viewmodel");
            if (vmLayer >= 0)
            {
                playerCamera.cullingMask |= (1 << vmLayer);
            }

            // Ẩn model của bản thân khỏi camera local
            _localPlayerLayer = LayerMask.NameToLayer("LocalPlayer");
            if (_localPlayerLayer >= 0)
            {
                foreach (var r in GetComponentsInChildren<Renderer>(true))
                    r.gameObject.layer = _localPlayerLayer;

                playerCamera.cullingMask &= ~(1 << _localPlayerLayer);
            }
        }
    }

    private void OnDestroy()
    {
        // Khi player bị hủy (đổi scene / disconnect):
        // CHỈ destroy camera nếu chính player này đã tách camera con của mình ra ngoài root.
        // Tuyệt đối KHÔNG destroy nếu là Camera mượn của Scene hoặc không phải con của player!
        if (_didDetachChildCamera && playerCamera != null && playerCamera.gameObject != null)
        {
            if (playerCamera != _disabledSceneCamera)
            {
                Destroy(playerCamera.gameObject);
            }
        }
        playerCamera = null;
        RestoreSceneCamera();

        // Nếu đang ở Lobby, bảo LobbyCoordinator trả lại Camera về vị trí sảnh ban đầu
        if (OUTBREAK.Lobby.LobbyCoordinator.Instance != null)
        {
            OUTBREAK.Lobby.LobbyCoordinator.Instance.RestoreLobbySceneCamera();
        }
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
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                return;
            }

            if (playerCamera == null)
            {
                EnsureCameraInitialized();
                _yaw = transform.eulerAngles.y;
                CurrentYaw = _yaw;
                if (Runner != null) CurrentYaws[Runner] = _yaw;
            }
        }

        UpdateCursorState();
        UpdateInfectedAttackFeedback();
        FollowPlayer();
    }

    public void PlayInfectedAttackFeedback()
    {
        if (!HasInputAuthority || playerCamera == null)
            return;

        _activeAttackDuration = Mathf.Max(0.1f, infectedAttackCameraDuration);
        _infectedAttackTimeRemaining = _activeAttackDuration;
        PutActiveInfectedRenderersOnLocalLayer();
        SetLocalModelVisible(true);
    }

    private void UpdateInfectedAttackFeedback()
    {
        if (_infectedAttackTimeRemaining > 0f)
        {
            _infectedAttackTimeRemaining = Mathf.Max(
                0f,
                _infectedAttackTimeRemaining - Time.deltaTime);
        }

        float blend = GetInfectedAttackBlend();
        if (playerCamera != null)
        {
            float targetBase = (_playerController != null && _playerController.AnimIsAiming) ? 40f : _baseFieldOfView;
            float targetFov = targetBase + (infectedAttackFovKick * blend) + AdditionalFOV;
            playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, targetFov, Time.deltaTime * 10f);
        }

        bool showBody = IsInfectedCameraView() || _infectedAttackTimeRemaining > 0f;
        if (showBody)
        {
            PutActiveInfectedRenderersOnLocalLayer();
            SetLocalModelVisible(true);
        }
        else
            SetLocalModelVisible(false);
    }

    private float GetInfectedAttackBlend()
    {
        if (_infectedAttackTimeRemaining <= 0f || _activeAttackDuration <= 0f)
            return 0f;

        float elapsed = _activeAttackDuration - _infectedAttackTimeRemaining;
        float fadeIn = Mathf.Clamp01(elapsed / 0.12f);
        float fadeOut = Mathf.Clamp01(_infectedAttackTimeRemaining / 0.25f);
        return Mathf.SmoothStep(0f, 1f, Mathf.Min(fadeIn, fadeOut));
    }

    private void PutActiveInfectedRenderersOnLocalLayer()
    {
        if (_localPlayerLayer < 0)
            return;

        Animator activeAnimator = Outbreak.Infected.InfectedAnimatorResolver.Find(gameObject, true);
        if (activeAnimator == null || !activeAnimator.enabled || !activeAnimator.gameObject.activeInHierarchy)
        {
            foreach (Animator candidate in GetComponentsInChildren<Animator>(true))
            {
                if (candidate.enabled && candidate.gameObject.activeInHierarchy)
                {
                    activeAnimator = candidate;
                    break;
                }
            }
        }

        if (activeAnimator == null)
            return;

        foreach (Renderer renderer in activeAnimator.GetComponentsInChildren<Renderer>(true))
            renderer.gameObject.layer = _localPlayerLayer;
    }

    private bool IsInfectedCameraView()
    {
        if (GetComponent<Outbreak.Infected.InfectedController>() != null)
            return true;

        return _cameraPlayerState != null
               && _cameraPlayerState.Object != null
               && _cameraPlayerState.Object.IsValid
               && _cameraPlayerState.IsInfected;
    }

    private void SetLocalModelVisible(bool visible)
    {
        if (playerCamera == null || _localPlayerLayer < 0)
            return;

        int layerMask = 1 << _localPlayerLayer;
        if (visible)
            playerCamera.cullingMask |= layerMask;
        else
            playerCamera.cullingMask &= ~layerMask;
    }

    private bool _isCursorFreeToggled = false;

    private void UpdateCursorState()
    {
        // Khi Menu Tạm Dừng hoặc Túi đồ Inventory hoặc Menu Lobby đang mở, giữ chuột tự do và ngừng xoay camera
        bool isLobbyMenuOpen = OUTBREAK.Lobby.LobbyCoordinator.Instance != null && OUTBREAK.Lobby.LobbyCoordinator.Instance.IsAnyLobbyMenuOpen();
        if (OUTBREAK.UI.GamePauseUI.IsGamePaused || Outbreak.UI.InventoryUIManager.IsBagOpen || isLobbyMenuOpen
            || InfectedSkillPickHUD.IsChoosingSkill)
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

        float attackBlend = GetInfectedAttackBlend();
        Quaternion look = Quaternion.Euler(_pitch, _yaw, 0f);
        Quaternion yawRotation = Quaternion.Euler(0f, _yaw, 0f);

        if (!IsInfectedCameraView())
        {
            // Trong FPS, camera dính liền với vị trí nhân vật cộng thêm offset (chiều cao mắt)
            Vector3 cameraPosition = transform.position + transform.rotation * offset;
            playerCamera.transform.position = cameraPosition;
            playerCamera.transform.rotation = look;
            return;
        }

        Vector3 activeOffset = GetActiveCameraOffset();
        Vector3 offsetDir = activeOffset.normalized;
        float wantedDist = activeOffset.magnitude;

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

        Vector3 localOffset = Vector3.Lerp(
            infectedCameraOffset,
            infectedAttackLocalOffset,
            attackBlend);
        Quaternion attackRotation = Quaternion.Euler(
            _pitch + infectedAttackEulerOffset.x,
            _yaw + infectedAttackEulerOffset.y,
            infectedAttackEulerOffset.z);

        playerCamera.transform.position = pivot + yawRotation * localOffset;
        playerCamera.transform.rotation = Quaternion.Slerp(look, attackRotation, attackBlend);
    }

    private Vector3 GetActiveCameraOffset()
    {
        return IsInfectedCameraView() ? infectedCameraOffset : offset;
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
