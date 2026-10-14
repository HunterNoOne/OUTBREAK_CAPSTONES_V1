using TMPro;
using UnityEngine;

public partial class SecurityCameraManager
{
    private CameraLensSlime[] _lensSlimes;
    private GameObject[] _gridSlimeWarnings;
    private TextMeshProUGUI[] _gridSlimeWarningTexts;
    private bool _slimeStatePrimed;
    private Transform[] _physicalCameras;

    public int CameraCount => cameras != null ? cameras.Length : 0;

    public SecurityCameraPoint GetCameraPoint(int index)
    {
        return cameras != null && index >= 0 && index < cameras.Length ? cameras[index] : null;
    }

    public static int CameraIndexForRepairObject(string objectName)
    {
        SecurityCameraManager manager = Instance;
        if (manager == null || manager.cameras == null) return -1;
        for (int i = 0; i < manager.cameras.Length; i++)
        {
            string physicalName = PhysicalCameraName(manager.cameras[i]);
            if (physicalName == objectName) return i;
        }
        return -1;
    }

    public static Transform PhysicalCameraForIndex(int index)
    {
        SecurityCameraManager manager = Instance;
        if (manager == null || manager.cameras == null || index < 0 || index >= manager.cameras.Length) return null;
        // Được gọi mỗi frame từ CanInteract → cache, tránh GameObject.Find liên tục.
        if (manager._physicalCameras == null || manager._physicalCameras.Length != manager.cameras.Length)
            manager._physicalCameras = new Transform[manager.cameras.Length];
        if (manager._physicalCameras[index] == null)
        {
            string objectName = PhysicalCameraName(manager.cameras[index]);
            manager._physicalCameras[index] = objectName != null ? GameObject.Find(objectName)?.transform : null;
        }
        return manager._physicalCameras[index];
    }

    /// <summary>
    /// Chỉ camera đang chiếu lên TV sảnh và không bị hỏng mới chọi nhờn được.
    /// Chạy giống nhau trên Host và Client (trạng thái hỏng chọn theo seed phiên).
    /// </summary>
    public static bool CanBeSlimed(int index)
    {
        SecurityCameraPoint point = Instance != null ? Instance.GetCameraPoint(index) : null;
        if (point == null || !point.IsWorldTV || index >= 31) return false;
        Transform physicalCamera = PhysicalCameraForIndex(index);
        if (physicalCamera == null) return false;
        var repair = physicalCamera.GetComponent<Outbreak.CameraRepairTask.CameraRepairInteraction>();
        return repair == null || !repair.IsBroken;
    }

    /// <summary>Điểm trên ống kính model camera để cục nhờn bay tới.</summary>
    public static Vector3 SlimeImpactPoint(int index)
    {
        SecurityCameraManager manager = Instance;
        if (manager != null && manager._lensSlimes != null && index >= 0 && index < manager._lensSlimes.Length
            && manager._lensSlimes[index] != null)
            return manager._lensSlimes[index].ImpactPoint;
        Transform physicalCamera = PhysicalCameraForIndex(index);
        if (physicalCamera != null) return physicalCamera.position;
        SecurityCameraPoint point = manager != null ? manager.GetCameraPoint(index) : null;
        return point != null ? point.transform.position : Vector3.zero;
    }

    private static string PhysicalCameraName(SecurityCameraPoint point)
    {
        if (point == null) return null;
        string name = point.gameObject.name;
        if (name.StartsWith("LAB3_CAM_CCTV_", System.StringComparison.Ordinal))
            return "LAB3_CCTV_" + name.Substring("LAB3_CAM_CCTV_".Length);
        return name.StartsWith("LAB3_CCTV_", System.StringComparison.Ordinal) ? name : null;
    }

    private void EnsureCameraSlimeTargets()
    {
        if (cameras == null) return;
        for (int i = 0; i < cameras.Length; i++)
        {
            // Camera không chiếu lên TV sảnh thì chọi vào cũng không ai thấy → không cho chọi.
            if (cameras[i] == null || !cameras[i].IsWorldTV) continue;
            Transform physicalCamera = PhysicalCameraForIndex(i);
            if (physicalCamera == null) continue;
            if (physicalCamera.GetComponent<Collider>() == null)
                AddAimTarget(physicalCamera);
            // CameraRepairTaskManager có thể đã gắn và Configure theo index của nó; đừng ghi đè.
            if (physicalCamera.GetComponent<Outbreak.CameraRepairTask.CameraRepairInteraction>() == null)
            {
                var interaction = physicalCamera.gameObject.AddComponent<Outbreak.CameraRepairTask.CameraRepairInteraction>();
                interaction.Configure(i, physicalCamera.name, Outbreak.CameraRepairTask.CameraRepairTaskManager.Instance);
            }
        }
    }

    /// <summary>
    /// Trigger để tia ngắm trúng model camera. Model trong map có scale ~200 nên bán kính phải
    /// quy đổi từ mét thật về local, nếu không collider phình ra hàng trăm mét và bao luôn người chơi
    /// (tia bắt đầu bên trong collider thì không bao giờ trúng).
    /// </summary>
    private static void AddAimTarget(Transform physicalCamera)
    {
        Bounds bounds = new Bounds(physicalCamera.position, Vector3.zero);
        bool hasBounds = false;
        foreach (Renderer renderer in physicalCamera.GetComponentsInChildren<Renderer>())
        {
            if (!hasBounds) { bounds = renderer.bounds; hasBounds = true; }
            else bounds.Encapsulate(renderer.bounds);
        }

        Vector3 scale = physicalCamera.lossyScale;
        float maxScale = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z), 0.0001f);
        // Rộng hơn model một chút cho dễ ngắm lên trần
        float worldRadius = Mathf.Clamp(Mathf.Max(bounds.extents.x, bounds.extents.y, bounds.extents.z) * 1.3f, 0.35f, 0.8f);

        SphereCollider target = physicalCamera.gameObject.AddComponent<SphereCollider>();
        target.isTrigger = true;
        target.center = physicalCamera.InverseTransformPoint(bounds.center);
        target.radius = worldRadius / maxScale;
    }

    private void InitializeCameraSlimeVisuals()
    {
        if (cameras != null)
        {
            _lensSlimes = new CameraLensSlime[cameras.Length];
            for (int i = 0; i < cameras.Length; i++)
            {
                SecurityCameraPoint point = cameras[i];
                if (point == null || !point.IsWorldTV || point.CamComponent == null) continue;
                CameraLensSlime lens = point.gameObject.GetComponent<CameraLensSlime>();
                if (lens == null) lens = point.gameObject.AddComponent<CameraLensSlime>();
                // Seed theo tên camera: mọi máy thấy cùng một hình vệt nhờn cho cùng camera.
                lens.Initialize(point.CamComponent, PhysicalCameraForIndex(i), point.worldTVTarget,
                    StableHash(point.gameObject.name));
                _lensSlimes[i] = lens;
            }
        }

        if (tvCameraScreens != null)
        {
            _gridSlimeWarnings = new GameObject[tvCameraScreens.Length];
            _gridSlimeWarningTexts = new TextMeshProUGUI[tvCameraScreens.Length];
            for (int i = 0; i < tvCameraScreens.Length; i++)
                if (tvCameraScreens[i] != null)
                    _gridSlimeWarnings[i] = CameraLensSlime.CreateWarningLabel(
                        tvCameraScreens[i].rectTransform, out _gridSlimeWarningTexts[i]);
        }

        // Gợi ý vị trí camera chọi được; HUD tự ẩn nếu người chơi máy này không phải Infected.
        if (GetComponent<InfectedCameraHintHUD>() == null)
            gameObject.AddComponent<InfectedCameraHintHUD>();
        RefreshCameraSlimeVisuals();
    }

    private void RefreshCameraSlimeVisuals()
    {
        Outbreak.Game.TaskManager tasks = Outbreak.Game.TaskManager.Instance;
        bool tasksReady = tasks != null && tasks.Object != null && tasks.Object.IsValid;

        if (_lensSlimes != null)
        {
            for (int i = 0; i < _lensSlimes.Length; i++)
                if (_lensSlimes[i] != null)
                    // Lần đọc trạng thái đầu tiên (vào trận muộn) hiện luôn, không diễn cảnh văng.
                    _lensSlimes[i].SetSlimed(tasksReady && tasks.IsCameraSlimed(i), _slimeStatePrimed);
        }
        if (tasksReady) _slimeStatePrimed = true;

        if (_gridSlimeWarnings != null)
        {
            int screens = _gridSlimeWarnings.Length;
            for (int i = 0; i < screens; i++)
            {
                if (_gridSlimeWarnings[i] == null) continue;
                int cameraIndex = currentTVPage * screens + i;
                bool show = currentViewState == CamViewState.MultiViewTV && tasksReady
                    && tasks.IsCameraSlimed(cameraIndex)
                    && tvCameraScreens[i] != null && tvCameraScreens[i].texture != null;
                if (_gridSlimeWarnings[i].activeSelf != show) _gridSlimeWarnings[i].SetActive(show);
                if (show && _gridSlimeWarningTexts[i] != null)
                    _gridSlimeWarningTexts[i].alpha = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.time * 3f));
            }
        }
    }

    private static int StableHash(string text)
    {
        // string.GetHashCode khác nhau giữa các process; tự băm để mọi máy giống nhau.
        unchecked
        {
            int hash = 23;
            foreach (char c in text) hash = hash * 31 + c;
            return hash;
        }
    }
}
