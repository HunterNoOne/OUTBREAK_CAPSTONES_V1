using TMPro;
using UnityEngine;
using UnityEngine.UI;
using OUTBREAK.Game;
using Outbreak.CameraRepairTask;

/// <summary>
/// Gợi ý cho Infected: đánh dấu các camera đang chiếu lên TV sảnh (chọi nhờn được).
/// Camera trong khung hình → điểm đánh dấu ngay trên camera; ngoài khung hình → ghim ở mép màn hình
/// kèm mũi tên chỉ hướng. Chỉ máy của Infected mới thấy.
/// </summary>
public class InfectedCameraHintHUD : MonoBehaviour
{
    private const float EdgeMargin = 70f;
    private const float StatusRefreshSeconds = 0.2f;
    private const float LocalPlayerLookupSeconds = 1f;

    private static readonly Color ReadyColor = new Color(0.45f, 1f, 0.3f);
    private static readonly Color FarColor = new Color(1f, 0.82f, 0.25f);
    private static readonly Color WaitingColor = new Color(0.7f, 0.7f, 0.7f);
    private static readonly Color SlimedColor = new Color(0.35f, 0.55f, 0.25f, 0.55f);

    private class Marker
    {
        public RectTransform Root;
        public RectTransform Icon;
        public Image IconImage;
        public RectTransform Pointer;
        public Image PointerImage;
        public TextMeshProUGUI Label;
        public string Title;
        public CameraState State;
        public float Distance;
    }

    private enum CameraState { Hidden, Ready, Far, Cooldown, Slimed }

    private Canvas _canvas;
    private RectTransform _canvasRect;
    private Marker[] _markers;
    private PlayerState _localPlayer;
    private float _nextLocalLookup;
    private float _nextStatusRefresh;
    private TMP_FontAsset _font;

    private void Awake()
    {
        _font = Resources.Load<TMP_FontAsset>("Fonts/SVN-Avo Bold SDF");

        GameObject canvasObject = new GameObject("InfectedCameraHintCanvas", typeof(Canvas), typeof(CanvasScaler));
        canvasObject.transform.SetParent(transform, false);
        _canvas = canvasObject.GetComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 5; // Dưới các menu/popup
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        _canvasRect = canvasObject.GetComponent<RectTransform>();
        _canvas.enabled = false;
    }

    private void LateUpdate()
    {
        SecurityCameraManager manager = SecurityCameraManager.Instance;
        Camera view = Camera.main;
        bool show = manager != null && view != null && IsLocalInfectedActive()
            && Cursor.lockState == CursorLockMode.Locked; // Đang mở menu/bảng thì ẩn
        if (_canvas.enabled != show) _canvas.enabled = show;
        if (!show) return;

        EnsureMarkers(manager);
        if (Time.time >= _nextStatusRefresh)
        {
            _nextStatusRefresh = Time.time + StatusRefreshSeconds;
            RefreshStates(manager);
        }

        for (int i = 0; i < _markers.Length; i++)
            PlaceMarker(_markers[i], i, view);
    }

    private bool IsLocalInfectedActive()
    {
        if (_localPlayer == null || _localPlayer.Object == null || !_localPlayer.Object.IsValid)
        {
            if (Time.time < _nextLocalLookup) return false;
            _nextLocalLookup = Time.time + LocalPlayerLookupSeconds;
            _localPlayer = PlayerState.FindLocalPlayer();
            if (_localPlayer == null) return false;
        }
        return _localPlayer.IsInfected && !_localPlayer.IsIncapacitated;
    }

    // ── Trạng thái từng camera ───────────────────────────────────────────

    private void RefreshStates(SecurityCameraManager manager)
    {
        Outbreak.Game.TaskManager tasks = Outbreak.Game.TaskManager.Instance;
        bool tasksReady = tasks != null && tasks.Object != null && tasks.Object.IsValid;
        float cooldown = tasksReady ? tasks.CameraSlimeCooldownRemaining : 0f;
        Vector3 feet = _localPlayer.transform.position;

        for (int i = 0; i < _markers.Length; i++)
        {
            Marker marker = _markers[i];
            if (!SecurityCameraManager.CanBeSlimed(i) || !TryGetTarget(i, out CameraRepairInteraction target))
            {
                marker.State = CameraState.Hidden;
                continue;
            }

            marker.Distance = Vector3.Distance(feet, target.AimPoint);
            if (tasksReady && tasks.IsCameraSlimed(i)) marker.State = CameraState.Slimed;
            else if (!CameraRepairInteraction.IsWithinSlimeRange(feet, target.transform)) marker.State = CameraState.Far;
            else if (cooldown > 0f) marker.State = CameraState.Cooldown;
            else marker.State = CameraState.Ready;

            marker.Label.text = marker.State switch
            {
                CameraState.Slimed => $"{marker.Title}\n<size=75%>Đã che</size>",
                CameraState.Ready => $"{marker.Title}\n<size=75%>Ngắm vào + [Q] để chọi</size>",
                CameraState.Cooldown => $"{marker.Title}\n<size=75%>Chất nhờn hồi {Mathf.CeilToInt(cooldown)}s</size>",
                _ => $"{marker.Title}\n<size=75%>{Mathf.RoundToInt(marker.Distance)}m</size>"
            };
            Color color = marker.State switch
            {
                CameraState.Ready => ReadyColor,
                CameraState.Slimed => SlimedColor,
                CameraState.Far => FarColor,
                _ => WaitingColor
            };
            marker.IconImage.color = color;
            marker.PointerImage.color = color;
            marker.Label.color = color;
        }
    }

    private static bool TryGetTarget(int index, out CameraRepairInteraction target)
    {
        Transform physicalCamera = SecurityCameraManager.PhysicalCameraForIndex(index);
        target = physicalCamera != null ? physicalCamera.GetComponent<CameraRepairInteraction>() : null;
        return target != null;
    }

    // ── Đặt điểm đánh dấu lên màn hình ───────────────────────────────────

    private void PlaceMarker(Marker marker, int index, Camera view)
    {
        if (marker.State == CameraState.Hidden || !TryGetTarget(index, out CameraRepairInteraction target))
        {
            if (marker.Root.gameObject.activeSelf) marker.Root.gameObject.SetActive(false);
            return;
        }
        if (!marker.Root.gameObject.activeSelf) marker.Root.gameObject.SetActive(true);

        Vector3 screen = view.WorldToScreenPoint(target.AimPoint);
        bool behind = screen.z < 0f;
        Vector2 point = new Vector2(screen.x, screen.y);
        Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        if (behind) point = center - (point - center); // Sau lưng: lật để mũi tên chỉ đúng phía

        bool onScreen = !behind && point.x > EdgeMargin && point.x < Screen.width - EdgeMargin
            && point.y > EdgeMargin && point.y < Screen.height - EdgeMargin;

        Vector2 direction = point - center;
        if (!onScreen)
        {
            if (direction.sqrMagnitude < 0.01f) direction = Vector2.down;
            float halfWidth = center.x - EdgeMargin;
            float halfHeight = center.y - EdgeMargin;
            float scale = Mathf.Min(halfWidth / Mathf.Max(0.001f, Mathf.Abs(direction.x)),
                halfHeight / Mathf.Max(0.001f, Mathf.Abs(direction.y)));
            point = center + direction * scale;
        }

        RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, point, null, out Vector2 local);
        marker.Root.anchoredPosition = local;

        // Trong khung hình: kim cương nhỏ, nhấp nháy nhẹ khi sẵn sàng chọi. Ngoài khung: hiện mũi tên.
        float pulse = marker.State == CameraState.Ready ? 1f + 0.15f * Mathf.Sin(Time.time * 6f) : 1f;
        float iconSize = (onScreen ? 18f : 22f) * pulse;
        marker.Icon.sizeDelta = new Vector2(iconSize, iconSize);
        marker.Pointer.gameObject.SetActive(!onScreen);
        if (!onScreen)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            marker.Pointer.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
        // Nhãn luôn nằm phía trong màn hình so với điểm ghim
        marker.Label.rectTransform.anchoredPosition = onScreen
            ? new Vector2(0f, 34f)
            : new Vector2(direction.x > 0f ? -95f : 95f, direction.y > 0f ? -30f : 30f);
    }

    private void EnsureMarkers(SecurityCameraManager manager)
    {
        int count = manager.CameraCount;
        if (_markers != null && _markers.Length == count) return;
        if (_markers != null)
            foreach (Marker old in _markers) Destroy(old.Root.gameObject);

        _markers = new Marker[count];
        for (int i = 0; i < count; i++)
        {
            SecurityCameraPoint point = manager.GetCameraPoint(i);
            _markers[i] = CreateMarker(point != null ? $"{point.cameraCode} · {point.roomName.Trim()}" : $"CAM {i + 1}");
        }
        _nextStatusRefresh = 0f;
    }

    private Marker CreateMarker(string title)
    {
        Marker marker = new Marker { Title = title, State = CameraState.Hidden };

        marker.Root = NewRect("CameraHint", _canvasRect);
        marker.Root.sizeDelta = Vector2.zero;

        // Mũi tên ngoài màn hình: thanh mảnh xoay theo hướng camera, đặt lệch ra phía ngoài icon
        RectTransform pointerPivot = NewRect("PointerPivot", marker.Root);
        marker.Pointer = pointerPivot;
        RectTransform pointerBar = NewRect("Pointer", pointerPivot);
        pointerBar.sizeDelta = new Vector2(16f, 16f);
        pointerBar.anchoredPosition = new Vector2(22f, 0f);
        pointerBar.localRotation = Quaternion.Euler(0f, 0f, 45f);
        marker.PointerImage = pointerBar.gameObject.AddComponent<Image>();
        marker.PointerImage.raycastTarget = false;

        marker.Icon = NewRect("Icon", marker.Root);
        marker.Icon.localRotation = Quaternion.Euler(0f, 0f, 45f);
        marker.IconImage = marker.Icon.gameObject.AddComponent<Image>();
        marker.IconImage.raycastTarget = false;
        Outline outline = marker.Icon.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.8f);
        outline.effectDistance = new Vector2(2f, 2f);

        RectTransform labelRect = NewRect("Label", marker.Root);
        labelRect.sizeDelta = new Vector2(240f, 50f);
        marker.Label = labelRect.gameObject.AddComponent<TextMeshProUGUI>();
        if (_font != null) marker.Label.font = _font;
        marker.Label.fontSize = 20f;
        marker.Label.alignment = TextAlignmentOptions.Center;
        marker.Label.raycastTarget = false;
        marker.Label.outlineWidth = 0.25f;
        marker.Label.outlineColor = new Color32(0, 0, 0, 220);
        marker.Label.textWrappingMode = TextWrappingModes.NoWrap;

        marker.Root.gameObject.SetActive(false);
        return marker;
    }

    private static RectTransform NewRect(string name, RectTransform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        return rect;
    }
}
