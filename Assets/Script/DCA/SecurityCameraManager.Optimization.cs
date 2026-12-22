using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class SecurityCameraManager
{
    [Header("CCTV Performance Optimization")]
    [Tooltip("Bật/Tắt hệ thống tối ưu CCTV thông minh (Frustum Culling + Round-Robin Throttling)")]
    [SerializeField] private bool enableCctvOptimization = true;

    [Tooltip("Khoảng cách tối đa người chơi có thể nhìn thấy TV (ngoài khoảng cách này camera CCTV không cần render)")]
    [SerializeField] private float maxTvViewDistance = 18f;

    [Tooltip("Tầm nhìn tối đa của camera CCTV (khoảng kích thước phòng/hành lang, mặc định 40m thay vì 1,000m)")]
    [SerializeField] private float cctvFarClipPlane = 40f;

    [Tooltip("Số camera tối đa được phép render trong mỗi frame ở chế độ Multi-View TV Grid (1 camera = 10 FPS / camera ở 60 FPS)")]
    [SerializeField, Range(1, 3)] private int maxGridCamerasPerFrame = 1;

    [Tooltip("Độ phân giải RenderTexture của World TV 3D trong game (mặc định 512x288 tiết kiệm 71% fillrate & VRAM so với 960x540)")]
    [SerializeField] private Vector2Int cctvResolution = new Vector2Int(512, 288);

    // Reusable buffers (Zero Garbage Collection)
    private readonly Plane[] _frustumPlanesCache = new Plane[6];
    private readonly Vector3[] _screenCornersCache = new Vector3[4];
    private readonly Dictionary<SecurityCameraPoint, Bounds> _worldTvBoundsCache = new Dictionary<SecurityCameraPoint, Bounds>();
    private readonly List<SecurityCameraPoint> _visibleWorldTvList = new List<SecurityCameraPoint>();
    private readonly List<Camera> _activeGridCameras = new List<Camera>();

    private int _worldTvRoundRobinIndex = 0;
    private int _gridRoundRobinIndex = 0;
    private Camera _cachedFallbackMainCamera;

    /// <summary>
    /// Vòng lặp điều phối render CCTV thông minh tại LateUpdate (sau khi camera người chơi đã cập nhật vị trí).
    /// </summary>
    private void LateUpdate()
    {
        UpdateCctvRendering();
    }

    private void UpdateCctvRendering()
    {
        if (!enableCctvOptimization) return;

        // ─────────────────────────────────────────────────────────────
        // TRƯỜNG HỢP 1: Đang xem toàn màn hình 1 Camera (Single CCTV)
        // ─────────────────────────────────────────────────────────────
        if (currentViewState == CamViewState.SingleCCTV)
        {
            // Chỉ duy nhất camera hiện tại được render trực tiếp lên màn hình
            // Toàn bộ World TV và các camera khác KHÔNG cần render
            return;
        }

        // ─────────────────────────────────────────────────────────────
        // TRƯỜNG HỢP 2: Đang mở Màn hình TV 6 camera trên Dashboard (MultiViewTV)
        // ─────────────────────────────────────────────────────────────
        if (currentViewState == CamViewState.MultiViewTV)
        {
            if (_activeGridCameras.Count == 0) return;

            // Luân phiên render 1 (hoặc maxGridCamerasPerFrame) camera mỗi frame
            // Giúp Dashboard đạt 60 FPS mượt mà, TV cập nhật 10-20 FPS như CCTV thực tế
            for (int i = 0; i < maxGridCamerasPerFrame; i++)
            {
                if (_activeGridCameras.Count == 0) break;
                _gridRoundRobinIndex = (_gridRoundRobinIndex + 1) % _activeGridCameras.Count;
                Camera cam = _activeGridCameras[_gridRoundRobinIndex];
                if (cam != null && cam.gameObject.activeInHierarchy && cam.targetTexture != null)
                {
                    cam.Render();
                }
            }
            return;
        }

        // ─────────────────────────────────────────────────────────────
        // TRƯỜNG HỢP 3: Gameplay bình thường (Closed) — Chiếu lên TV 3D trong phòng
        // ─────────────────────────────────────────────────────────────
        Camera playerCam = GetActivePlayerCamera();
        if (playerCam == null) return;

        // 1. Quét Frustum & Distance Culling: TV nào đang nằm trong tầm mắt người chơi?
        UpdateVisibleWorldTVs(playerCam);

        // Nếu người chơi không nhìn thấy TV nào trong phòng -> 0 CAMERA RENDER! Tiết kiệm 100% draw call CCTV!
        if (_visibleWorldTvList.Count == 0) return;

        // 2. Nếu nhìn thấy 1 hoặc nhiều TV: Luân phiên (Round-Robin) chỉ render 1 TV mỗi frame!
        _worldTvRoundRobinIndex = (_worldTvRoundRobinIndex + 1) % _visibleWorldTvList.Count;
        SecurityCameraPoint pointToRender = _visibleWorldTvList[_worldTvRoundRobinIndex];

        if (pointToRender != null && pointToRender.CamComponent != null && pointToRender.CamComponent.gameObject.activeInHierarchy)
        {
            pointToRender.CamComponent.Render();
        }
    }

    /// <summary>
    /// Kiểm tra màn hình TV 3D nào đang thực sự nằm trong tầm nhìn Frustum và khoảng cách gần của người chơi.
    /// Hoàn toàn Zero Alloc (không cấp phát bộ nhớ mới).
    /// </summary>
    private void UpdateVisibleWorldTVs(Camera playerCam)
    {
        _visibleWorldTvList.Clear();
        if (cameras == null || cameras.Length == 0) return;

        Vector3 camPos = playerCam.transform.position;
        GeometryUtility.CalculateFrustumPlanes(playerCam, _frustumPlanesCache);

        for (int i = 0; i < cameras.Length; i++)
        {
            SecurityCameraPoint point = cameras[i];
            if (point == null || !point.IsWorldTV || point.CamComponent == null) continue;

            // Nếu camera chưa được sửa (bị hỏng) thì không render
            if (!IsCameraRepaired(point)) continue;

            // Kiểm tra khoảng cách trước để loại trừ nhanh
            Bounds tvBounds = GetOrCreateWorldTVBounds(point);
            float distSqr = (tvBounds.center - camPos).sqrMagnitude;
            if (distSqr > maxTvViewDistance * maxTvViewDistance) continue;

            // Kiểm tra Frustum AABB (người chơi có đang quay mặt về phía màn hình TV không?)
            if (GeometryUtility.TestPlanesAABB(_frustumPlanesCache, tvBounds))
            {
                _visibleWorldTvList.Add(point);
            }
        }
    }

    /// <summary>
    /// Lấy hoặc tính toán World Bounds của màn hình TV 3D (RawImage).
    /// Cache lại để không phải tính lại mỗi frame.
    /// </summary>
    private Bounds GetOrCreateWorldTVBounds(SecurityCameraPoint point)
    {
        if (_worldTvBoundsCache.TryGetValue(point, out Bounds cached))
            return cached;

        if (point.worldTVTarget == null)
            return new Bounds(point.transform.position, Vector3.one);

        RectTransform rt = point.worldTVTarget.rectTransform;
        rt.GetWorldCorners(_screenCornersCache);
        Bounds b = new Bounds(_screenCornersCache[0], Vector3.zero);
        for (int i = 1; i < 4; i++)
        {
            b.Encapsulate(_screenCornersCache[i]);
        }
        b.Expand(0.35f); // Đệm thêm 35cm để tránh culling sát viền
        _worldTvBoundsCache[point] = b;
        return b;
    }

    /// <summary>
    /// Lấy camera hiện tại của người chơi (dù là DCA, Survivor hay Infected).
    /// </summary>
    private Camera GetActivePlayerCamera()
    {
        if (localPlayerActualCamera != null && localPlayerActualCamera.gameObject.activeInHierarchy)
            return localPlayerActualCamera;

        FindLocalPlayerComponents();
        if (localPlayerActualCamera != null && localPlayerActualCamera.gameObject.activeInHierarchy)
            return localPlayerActualCamera;

        if (_cachedFallbackMainCamera == null || !_cachedFallbackMainCamera.isActiveAndEnabled)
            _cachedFallbackMainCamera = Camera.main;
        return _cachedFallbackMainCamera;
    }

    /// <summary>
    /// Đăng ký danh sách camera đang hiển thị trên trang TV Grid hiện tại để luân phiên render.
    /// </summary>
    public void RegisterActiveGridCamera(Camera cam)
    {
        if (cam != null && !_activeGridCameras.Contains(cam))
        {
            _activeGridCameras.Add(cam);
        }
    }

    /// <summary>
    /// Xóa danh sách camera active khi chuyển trang hoặc đóng TV Grid.
    /// </summary>
    public void ClearActiveGridCameras()
    {
        _activeGridCameras.Clear();
        _gridRoundRobinIndex = 0;
    }
}
