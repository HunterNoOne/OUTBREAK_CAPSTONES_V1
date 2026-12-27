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

    [Header("Rendering Optimization")]
    [Tooltip("Khoảng cách culling tối đa của camera. Đối với map phòng kín (như Lab ~80x80m), để 75-85m loại bỏ ngay 50-70% geometry khuất xa.")]
    [SerializeField, Range(30f, 200f)] private float farClipPlane = 80f;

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

    [Header("Infected Camera — chống giật khi scale to")]
    [Tooltip("Thời gian làm mượt chuyển động của xương cổ (giây). Lớn hơn = mượt hơn nhưng trễ hơn một chút.")]
    [SerializeField, Range(0f, 0.3f)] private float infectedPivotSmoothTime = 0.08f;
    [Tooltip("Giữ lại bao nhiêu phần nhấp nhô lên xuống của đầu khi đi/chạy. 0 = không nhấp nhô, 1 = theo xương cổ y nguyên.")]
    [SerializeField, Range(0f, 1f)] private float infectedHeadBobKeep = 0.35f;
    [Tooltip("Thời gian làm mượt vị trí camera khi đổi chỗ đặt (giây). Chỉ làm mượt chỗ nhảy, không làm trễ lúc di chuyển.")]
    [SerializeField, Range(0f, 0.2f)] private float infectedCameraSmoothTime = 0.05f;
    [Tooltip("Thời gian chuyển sang / thoát góc nhìn đập (giây) khi phá E-Box, cắt điện.")]
    [SerializeField, Min(0.01f)] private float infectedSwingBlendTime = 0.15f;
    [Tooltip("Lúc đập: camera lùi ra sau lưng bao xa (metre, nhân theo cỡ thân) để thấy tay vung. Chuột vẫn xoay quanh tự do.")]
    [SerializeField, Min(0.5f)] private float infectedSwingOrbitDistance = 2.4f;
    [Tooltip("Lúc đập: tâm xoay cao hơn cổ bao nhiêu (metre, nhân theo cỡ thân).")]
    [SerializeField] private float infectedSwingOrbitHeight = 0.35f;

    [Header("Third-Person Collision (Infected)")]
#pragma warning disable CS0414
    [SerializeField] private float collisionRadius = 0.2f;
    [SerializeField] private float minDistance = 0.5f;
#pragma warning disable CS0414
    [SerializeField] private float zoomInSpeed = 20f;
    [SerializeField] private float zoomOutSpeed = 10f;
#pragma warning restore CS0414
    
    // Pivot & vị trí camera lưu theo hệ toạ độ của thân (root) → di chuyển không bị trễ,
    // chỉ phần lắc của animation được làm mượt
    private bool _hasPivot;
    private Vector3 _pivotLocal;
    private Vector3 _pivotLocalVelocity;
    private float _pivotBaseY;
    private float _pivotBaseYVelocity;
    private bool _hasCameraLocal;
    private Vector3 _cameraLocal;
    private Vector3 _cameraLocalVelocity;

    // Khung thân đo một lần (theo hệ toạ độ root) thay vì đo mỗi frame theo animation
    private bool _hasBodyCache;
    private Animator _bodyCacheAnimator;
    private float _bodyCacheScale = -1f;
    private OUTBREAK.Core.PlayerRole _bodyCacheRole;
    private float _bodyHeight = 1.8f;

    private Outbreak.Infected.InfectedSabotage _sabotage;
    private float _swingBlend;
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
    private void Awake()
    {
        if (playerCamera == null)
            playerCamera = GetComponentInChildren<Camera>(true);

        // Prefab camera sits on the root. Leave it off until the local player is placed,
        // otherwise it draws the inside of the body over the whole game view.
        if (playerCamera != null && playerCamera.transform.IsChildOf(transform))
            playerCamera.enabled = false;
    }

    public override void Spawned()
    {
        base.Spawned();
        InitializeCamera();
    }

    private void Start()
    {
        InitializeCamera();
    }

    private bool HasLocalCameraAuthority()
    {
        return Object != null && Object.IsValid && HasInputAuthority;
    }

    private bool _isCameraInitialized = false;

    private void InitializeCamera()
    {
        string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        bool isLobby = sceneName.Contains("Lobby");

        if (!HasLocalCameraAuthority())
        {
            if (playerCamera == null)
                playerCamera = GetComponentInChildren<Camera>(true);

            if (playerCamera != null && playerCamera.transform.IsChildOf(transform))
            {
                playerCamera.enabled = false;
                if (playerCamera.TryGetComponent<AudioListener>(out var listener))
                    listener.enabled = false;
                if (Object != null && Object.IsValid)
                    playerCamera.gameObject.SetActive(false);
            }
            return;
        }

        if (_isCameraInitialized && playerCamera != null && playerCamera.gameObject.activeInHierarchy)
            return;

        _playerController = GetComponent<PlayerController>();

        // 1. Tắt Root Motion của Animator để animation idle không bao giờ giật/lắc transform nhân vật
        var anim = Outbreak.Infected.InfectedAnimatorResolver.Find(gameObject);
        if (anim != null)
        {
            anim.applyRootMotion = false;
        }

        if (playerCamera == null)
            playerCamera = GetComponentInChildren<Camera>(true);

        if (playerCamera == null)
        {
            Camera oldMain = Camera.main;
            if (oldMain != null && oldMain.GetComponentInParent<SecurityCameraPoint>() == null)
            {
                playerCamera = oldMain;
            }
        }

        if (playerCamera == null)
        {
            GameObject camObj = new GameObject("PlayerLocalCamera");
            playerCamera = camObj.AddComponent<Camera>();
            camObj.AddComponent<AudioListener>();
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
            playerCamera.nearClipPlane = 0.05f;
            playerCamera.farClipPlane = farClipPlane > 10f ? farClipPlane : 80f;
            _baseFieldOfView = playerCamera.fieldOfView;
            playerCamera.depth = 10f; // Ưu tiên cao hơn mọi static camera trong scene
            playerCamera.gameObject.SetActive(true);
            playerCamera.enabled = true;
            if (playerCamera.TryGetComponent<AudioListener>(out var listener))
                listener.enabled = true;
            playerCamera.tag = "MainCamera";

            _cameraPlayerState = GetComponent<OUTBREAK.Game.PlayerState>();
            _desiredDistance = GetActiveCameraOffset().magnitude;
            _currentDistance = _desiredDistance;
            FollowPlayer();

            Camera oldMain = Camera.main;
            if (oldMain != null && oldMain != playerCamera)
            {
                _disabledSceneCamera = oldMain;
                oldMain.gameObject.SetActive(false);
            }

            // Tắt toàn bộ camera tĩnh thừa (như camera lọt vào từ file FBX mô hình)
            Camera[] cameras = FindObjectsByType<Camera>(FindObjectsSortMode.None);
            for (int i = 0; i < cameras.Length; i++)
            {
                Camera extra = cameras[i];
                if (extra == null || extra == playerCamera || extra.targetTexture != null)
                    continue;
                if (extra.name.Contains("Minimap", System.StringComparison.OrdinalIgnoreCase))
                    continue;
                if (extra.GetComponentInParent<SecurityCameraPoint>() != null)
                    continue;
                extra.enabled = false;
            }

            var conditions = playerCamera.GetComponent<PlayerConditionPresenter>() ?? playerCamera.gameObject.AddComponent<PlayerConditionPresenter>();
            conditions.Bind(GetComponent<OUTBREAK.Game.PlayerState>(), playerCamera);

            // 2. Tách Camera ra khỏi cây phân cấp nhân vật (nếu đang là con của Player)
            if (playerCamera.transform.IsChildOf(transform))
            {
                _didDetachChildCamera = true;
                playerCamera.transform.SetParent(null);
            }

            // 3. Hiển thị layer Viewmodel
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
        // 4. Luôn loại trừ Layer của Player khỏi collisionMask
        collisionMask &= ~(1 << gameObject.layer);
        _isCameraInitialized = true;
    }

    private void OnDestroy()
    {
        if (Runner != null)
        {
            CurrentYaws.Remove(Runner);
            CurrentPitchs.Remove(Runner);
        }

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
        if (!HasLocalCameraAuthority()) return;

        if (!_isCameraInitialized)
        {
            InitializeCamera();
        }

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
        if (!HasInputAuthority || playerCamera == null || !IsInfectedCameraView())
            return;

        _activeAttackDuration = Mathf.Max(0.1f, infectedAttackCameraDuration);
        _infectedAttackTimeRemaining = _activeAttackDuration;
        PutActiveInfectedRenderersOnLocalLayer();
        SetLocalModelVisible(true);
    }

    private void UpdateInfectedAttackFeedback()
    {
        if (!IsInfectedCameraView())
        {
            _infectedAttackTimeRemaining = 0f;
            _swingBlend = 0f;
            if (playerCamera != null)
            {
                float targetBase = (_playerController != null && _playerController.AnimIsAiming) ? 40f : _baseFieldOfView;
                playerCamera.fieldOfView = Mathf.Lerp(
                    playerCamera.fieldOfView,
                    targetBase + AdditionalFOV,
                    Time.deltaTime * 10f);
            }
            SetLocalModelVisible(false);
            return;
        }

        if (_infectedAttackTimeRemaining > 0f)
        {
            _infectedAttackTimeRemaining = Mathf.Max(
                0f,
                _infectedAttackTimeRemaining - Time.deltaTime);
        }

        // Đang đập (E-Box / cắt điện): giữ góc nhìn đánh suốt lúc đập, không nhấp nhả theo từng nhát
        if (_sabotage == null)
            _sabotage = GetComponent<Outbreak.Infected.InfectedSabotage>();
        bool swinging = _sabotage != null && _sabotage.IsSwinging;
        _swingBlend = Mathf.MoveTowards(_swingBlend, swinging ? 1f : 0f,
            Time.deltaTime / Mathf.Max(0.01f, infectedSwingBlendTime));

        float blend = GetInfectedAttackBlend();
        if (playerCamera != null)
        {
            float targetBase = (_playerController != null && _playerController.AnimIsAiming) ? 40f : _baseFieldOfView;
            float targetFov = targetBase + (infectedAttackFovKick * blend) + AdditionalFOV;
            playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, targetFov, Time.deltaTime * 10f);
        }

        bool showBody = IsInfectedCameraView() || _infectedAttackTimeRemaining > 0f || _swingBlend > 0f;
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
        // Lúc đập E-Box / cắt điện dùng góc nhìn sau lưng riêng (xem FollowPlayer), không dùng góc đánh thường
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
        // Khi Menu Tạm Dừng, Túi đồ Inventory, Menu Lobby, Cheat Tool, hoặc Quiz đang mở: giữ chuột tự do và ngừng xoay camera
        bool isLobbyMenuOpen = OUTBREAK.Lobby.LobbyCoordinator.Instance != null && OUTBREAK.Lobby.LobbyCoordinator.Instance.IsAnyLobbyMenuOpen();
        if (OUTBREAK.UI.GamePauseUI.IsGamePaused || Outbreak.UI.InventoryUIManager.IsBagOpen || isLobbyMenuOpen
            || InfectedSkillPickHUD.IsChoosingSkill || OUTBREAK.Dev.GameCheatTool.IsOpen
            || Outbreak.CircuitMinigame.CircuitMinigameManager.IsMinigameActive
            || QuizUIController.IsQuizOpen
            || Outbreak.UI.FormulaOverlayMinigameUI.IsOpen
            || OUTBREAK.DCA.DCATabletScreenController.IsTabletOpen
            || (OUTBREAK.DCA.DCADashboardController.Instance != null && OUTBREAK.DCA.DCADashboardController.Instance.IsDashboardOpen))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return;
        }

        // Nhấn 1 lần Left Alt hoặc nút cuộn chuột (Middle Click) để bật/tắt con trỏ chuột tự do (đồng bộ cả Lobby & In-Game)
        bool toggleMiddle = Mouse.current != null && Mouse.current.middleButton.wasPressedThisFrame;
        bool toggleAlt = Keyboard.current != null && Keyboard.current.leftAltKey.wasPressedThisFrame;
        if (toggleMiddle || toggleAlt)
        {
            _isCursorFreeToggled = !_isCursorFreeToggled;
        }

        if (_isCursorFreeToggled || OUTBREAK.Core.CursorFocusManager.IsAnyModalOpen)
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

        RefreshBodyCache();
        Vector3 pivot = GetSmoothedPivot();

        float fit = Mathf.Max(1f, _bodyHeight / 1.8f);
        Vector3 localOffset = Vector3.Lerp(
            infectedCameraOffset,
            infectedAttackLocalOffset,
            attackBlend);
        localOffset = new Vector3(localOffset.x * fit, localOffset.y * fit, localOffset.z * fit);
        Quaternion attackRotation = Quaternion.Euler(
            _pitch + infectedAttackEulerOffset.x,
            _yaw + infectedAttackEulerOffset.y,
            infectedAttackEulerOffset.z);
        Quaternion viewRotation = Quaternion.Slerp(look, attackRotation, attackBlend);

        Vector3 position = pivot + yawRotation * localOffset;
        position = KeepCameraOutsideBody(pivot, position, viewRotation * Vector3.forward, fit);

        // Đang đập: lùi ra sau lưng để thấy rõ tay vung, chuột vẫn xoay quanh tự do để canh Survivor
        float orbit = Mathf.SmoothStep(0f, 1f, _swingBlend);
        if (orbit > 0f)
        {
            Vector3 orbitCenter = pivot + Vector3.up * (infectedSwingOrbitHeight * fit);
            Vector3 orbitPosition = ClipSwingOrbit(orbitCenter,
                orbitCenter - look * Vector3.forward * (infectedSwingOrbitDistance * fit));
            position = Vector3.Lerp(position, orbitPosition, orbit);
            viewRotation = Quaternion.Slerp(viewRotation, look, orbit);
        }

        playerCamera.transform.position = SmoothCameraPosition(position, fit);
        playerCamera.transform.rotation = viewRotation;
    }

    private static RaycastHit[] _sphereCastHitBuffer = new RaycastHit[16];

    /// <summary>Kéo camera sau lưng lại gần khi bị tường chắn, bỏ qua collider của chính mình.</summary>
    private Vector3 ClipSwingOrbit(Vector3 center, Vector3 wanted)
    {
        Vector3 dir = wanted - center;
        float wantedDistance = dir.magnitude;
        if (wantedDistance < 0.001f) return wanted;
        dir /= wantedDistance;

        float allowed = wantedDistance;
        int hitCount = Physics.SphereCastNonAlloc(center, collisionRadius, dir, _sphereCastHitBuffer, wantedDistance,
            collisionMask, QueryTriggerInteraction.Ignore);

        // Nếu bộ đệm bị đầy, mở rộng gấp đôi kích thước để không bỏ sót collider
        if (hitCount >= _sphereCastHitBuffer.Length)
        {
            _sphereCastHitBuffer = new RaycastHit[_sphereCastHitBuffer.Length * 2];
            hitCount = Physics.SphereCastNonAlloc(center, collisionRadius, dir, _sphereCastHitBuffer, wantedDistance,
                collisionMask, QueryTriggerInteraction.Ignore);
        }

        for (int i = 0; i < hitCount; i++)
        {
            ref readonly RaycastHit hit = ref _sphereCastHitBuffer[i];
            if (hit.collider == null || hit.collider.transform.IsChildOf(transform)) continue;
            if (hit.distance <= 0f) continue; // Đã chồng sẵn lúc bắt đầu cast
            allowed = Mathf.Min(allowed, hit.distance);
        }

        return center + dir * Mathf.Max(minDistance, allowed - 0.05f);
    }

    /// <summary>
    /// Xương cổ nhấp nhô theo animation đi/chạy, scale càng to thì lắc càng mạnh.
    /// Làm mượt phần lệch của cổ so với thân (root), còn vị trí thân giữ nguyên → không trễ khi chạy.
    /// </summary>
    private Vector3 GetSmoothedPivot()
    {
        Quaternion rootRotation = transform.rotation;
        Vector3 local = Quaternion.Inverse(rootRotation) * (GetTargetPivot() - transform.position);

        // Ngưỡng "đổi model" tính theo cỡ thân: scale to thì cổ lắc xa hơn nhưng vẫn phải được làm mượt
        float resetDistance = 2f * Mathf.Max(1f, _bodyHeight / 1.8f);
        if (!_hasPivot || (local - _pivotLocal).sqrMagnitude > resetDistance * resetDistance)
        {
            // Lần đầu / đổi model → đặt thẳng, không trượt
            _pivotLocal = local;
            _pivotLocalVelocity = Vector3.zero;
            _pivotBaseY = local.y;
            _pivotBaseYVelocity = 0f;
            _hasPivot = true;
        }
        else
        {
            float dt = Time.deltaTime;
            _pivotLocal = Vector3.SmoothDamp(_pivotLocal, local, ref _pivotLocalVelocity,
                infectedPivotSmoothTime, Mathf.Infinity, dt);
            _pivotBaseY = Mathf.SmoothDamp(_pivotBaseY, local.y, ref _pivotBaseYVelocity,
                0.5f, Mathf.Infinity, dt);
        }

        Vector3 smoothed = _pivotLocal;
        smoothed.y = Mathf.Lerp(_pivotBaseY, _pivotLocal.y, infectedHeadBobKeep);
        return transform.position + rootRotation * smoothed;
    }

    /// <summary>Làm mượt chỗ camera nhảy (VD bị đẩy ra trước mặt), tính theo thân nên đi/chạy không bị trễ.</summary>
    private Vector3 SmoothCameraPosition(Vector3 position, float fit)
    {
        Quaternion rootRotation = transform.rotation;
        Vector3 local = Quaternion.Inverse(rootRotation) * (position - transform.position);

        if (!_hasCameraLocal || (local - _cameraLocal).sqrMagnitude > 4f * fit * fit)
        {
            _cameraLocal = local;
            _cameraLocalVelocity = Vector3.zero;
            _hasCameraLocal = true;
        }
        else
        {
            _cameraLocal = Vector3.SmoothDamp(_cameraLocal, local, ref _cameraLocalVelocity,
                infectedCameraSmoothTime, Mathf.Infinity, Time.deltaTime);
        }

        return transform.position + rootRotation * _cameraLocal;
    }

    /// <summary>
    /// Đo khung thân một lần (theo hệ toạ độ root). Đo mỗi frame thì tay chân vung theo animation
    /// làm khung co giãn liên tục → camera giật. Đo lại khi đổi model, đổi role hoặc đổi scale.
    /// </summary>
    private void RefreshBodyCache()
    {
        Animator animator = Outbreak.Infected.InfectedAnimatorResolver.Find(gameObject, true);
        float scale = transform.lossyScale.y;
        OUTBREAK.Core.PlayerRole role = _cameraPlayerState != null && _cameraPlayerState.Object != null && _cameraPlayerState.Object.IsValid
            ? _cameraPlayerState.CurrentRole
            : OUTBREAK.Core.PlayerRole.Unassigned;

        if (_hasBodyCache && animator == _bodyCacheAnimator && role == _bodyCacheRole
            && Mathf.Abs(scale - _bodyCacheScale) < 0.001f)
            return;

        if (!TryGetBodyBounds(out Bounds bounds) || bounds.size.y <= 0.3f)
        {
            // Model chưa hiện → tạm dùng chiều cao theo scale, frame sau đo lại
            _hasBodyCache = false;
            _bodyHeight = Mathf.Max(1.8f, scale * 1.8f);
            return;
        }

        _bodyHeight = bounds.size.y;
        _bodyCacheAnimator = animator;
        _bodyCacheScale = scale;
        _bodyCacheRole = role;
        _hasBodyCache = true;
        _hasCameraLocal = false;
    }

    private bool TryGetBodyBounds(out Bounds bounds)
    {
        bounds = default;
        bool any = false;
        Renderer[] renderers = GetComponentsInChildren<Renderer>(false);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer renderer = renderers[i];
            if (renderer == null || !renderer.enabled || renderer is ParticleSystemRenderer)
                continue;

            if (!any)
            {
                bounds = renderer.bounds;
                any = true;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }

        return any;
    }

    /// <summary>
    /// CameraFollow sits on the neck bone. Clear only the head; the renderer bounds
    /// include the arms and would push the camera in front of the attack animation.
    /// </summary>
    private Vector3 KeepCameraOutsideBody(Vector3 pivot, Vector3 position, Vector3 forward, float fit)
    {
        Vector3 flatForward = new Vector3(forward.x, 0f, forward.z);
        if (flatForward.sqrMagnitude < 0.0001f)
            flatForward = transform.forward;
        flatForward.y = 0f;
        if (flatForward.sqrMagnitude < 0.0001f)
            flatForward = Vector3.forward;
        flatForward.Normalize();

        float minimumForward = 0.34f * fit;
        float currentForward = Vector3.Dot(position - pivot, flatForward);
        if (currentForward < minimumForward)
            position += flatForward * (minimumForward - currentForward);

        return position;
    }

    private Vector3 GetActiveCameraOffset()
    {
        return IsInfectedCameraView() ? infectedCameraOffset : offset;
    }

    private static Camera _disabledSceneCamera;

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        base.Despawned(runner, hasState);
        if (runner != null)
        {
            CurrentYaws.Remove(runner);
            CurrentPitchs.Remove(runner);
        }
        RestoreSceneCamera();
    }

    public static void ClearRunnerCache(NetworkRunner runner)
    {
        if (runner != null)
        {
            CurrentYaws.Remove(runner);
            CurrentPitchs.Remove(runner);
        }
        else
        {
            CurrentYaws.Clear();
            CurrentPitchs.Clear();
        }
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
