using TMPro;
using UnityEngine;
using UnityEngine.UI;
using OUTBREAK.Game;
using Outbreak.CameraRepairTask;

/// <summary>
/// Gợi ý vị trí camera an ninh liên quan tới chất nhờn:
/// - Infected: các camera đang chiếu lên TV sảnh (chọi nhờn được).
/// - Survivor / DCA: các camera đang bị che (cần lau).
/// Chỉ hiện khi người chơi đã đến gần (RevealDistance) và camera nằm trong khung hình,
/// mờ dần khi ra xa — không dẫn đường từ xa để màn hình không bị rối.
/// </summary>
public class InfectedCameraHintHUD : MonoBehaviour
{
    private const float EdgeMargin = 40f;
    // Tầm chọi/lau là 10m (CameraRepairInteraction.SlimeInteractionDistance); hiện sớm hơn chút để kịp ngắm
    private const float RevealDistance = 14f;
    private const float FadeDistance = 3f;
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
        public CanvasGroup Fade;
        public TextMeshProUGUI Label;
        public string Title;
        public CameraState State;
        public float Distance;
    }

    private enum CameraState { Hidden, Ready, Far, Cooldown, Slimed }
    private enum HintMode { None, Throw, Clean }

    private Canvas _canvas;
    private RectTransform _canvasRect;
    private Marker[] _markers;
    private PlayerState _localPlayer;
    private float _nextLocalLookup;
    private float _nextStatusRefresh;
    private TMP_FontAsset _font;
    private HintMode _mode;
    private Camera _cachedCamera;

    private void Awake()
    {
        _font = Resources.Load<TMP_FontAsset>("Fonts/SVN-Avo_Bold_SDF");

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
        if (_cachedCamera == null || !_cachedCamera.isActiveAndEnabled)
        {
            _cachedCamera = Camera.main;
        }
        Camera view = _cachedCamera;
        _mode = ResolveMode();
        bool show = manager != null && view != null && _mode != HintMode.None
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

    private HintMode ResolveMode()
    {
        if (_localPlayer == null || _localPlayer.Object == null || !_localPlayer.Object.IsValid)
        {
            if (Time.time < _nextLocalLookup) return HintMode.None;
            _nextLocalLookup = Time.time + LocalPlayerLookupSeconds;
            _localPlayer = PlayerState.FindLocalPlayer();
            if (_localPlayer == null) return HintMode.None;
        }
        if (_localPlayer.IsIncapacitated) return HintMode.None;
        if (_localPlayer.IsInfected) return HintMode.Throw;
        return CameraRepairInteraction.CanCleanSlime(_localPlayer) ? HintMode.Clean : HintMode.None;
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
            bool slimed = tasksReady && tasks.IsCameraSlimed(i);
            if (!TryGetTarget(i, out CameraRepairInteraction target)
                || (_mode == HintMode.Throw ? !SecurityCameraManager.CanBeSlimed(i) : !slimed))
            {
                marker.State = CameraState.Hidden;
                continue;
            }

            marker.Distance = Vector3.Distance(feet, target.AimPoint);
            if (marker.Distance > RevealDistance)
            {
                marker.State = CameraState.Hidden;
                continue;
            }
            if (_mode == HintMode.Clean)
            {
                // Người lau chỉ thấy camera bị che: trong tầm thì xanh, xa thì vàng kèm khoảng cách
                marker.State = CameraRepairInteraction.IsWithinSlimeRange(feet, target.transform)
                    ? CameraState.Ready : CameraState.Far;
                marker.Label.text = marker.State == CameraState.Ready
                    ? $"{marker.Title}\n<size=75%>Aim + hold [{(_localPlayer.IsDCA ? "Z" : "E")}] to wipe</size>"
                    : $"{marker.Title}\n<size=75%>Blocked · {Mathf.RoundToInt(marker.Distance)}m</size>";
                Color cleanColor = marker.State == CameraState.Ready ? ReadyColor : FarColor;
                marker.IconImage.color = cleanColor;
                marker.Label.color = cleanColor;
                continue;
            }

            if (tasksReady && tasks.IsCameraSlimed(i)) marker.State = CameraState.Slimed;
            else if (!CameraRepairInteraction.IsWithinSlimeRange(feet, target.transform)) marker.State = CameraState.Far;
            else if (cooldown > 0f) marker.State = CameraState.Cooldown;
            else marker.State = CameraState.Ready;

            marker.Label.text = marker.State switch
            {
                CameraState.Slimed => $"{marker.Title}\n<size=75%>Blocked</size>",
                CameraState.Ready => $"{marker.Title}\n<size=75%>Aim + [Q] to spit</size>",
                CameraState.Cooldown => $"{marker.Title}\n<size=75%>Slime cooldown {Mathf.CeilToInt(cooldown)}s</size>",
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
        // Chỉ hiện khi camera nằm trong khung hình; không ghim ra mép màn hình
        Vector3 screen = view.WorldToScreenPoint(target.AimPoint);
        bool onScreen = screen.z > 0f && screen.x > EdgeMargin && screen.x < Screen.width - EdgeMargin
            && screen.y > EdgeMargin && screen.y < Screen.height - EdgeMargin;
        // Mờ dần khi ra xa, đo theo vị trí hiện tại mỗi frame để không bị giật
        float distance = Vector3.Distance(_localPlayer.transform.position, target.AimPoint);
        float alpha = Mathf.InverseLerp(RevealDistance, RevealDistance - FadeDistance, distance);
        bool show = onScreen && alpha > 0.01f;
        if (marker.Root.gameObject.activeSelf != show) marker.Root.gameObject.SetActive(show);
        if (!show) return;

        marker.Fade.alpha = alpha;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screen, null, out Vector2 local);
        marker.Root.anchoredPosition = local;

        // Nhấp nháy nhẹ khi đã đủ gần để chọi / lau
        float pulse = marker.State == CameraState.Ready ? 1f + 0.15f * Mathf.Sin(Time.time * 6f) : 1f;
        marker.Icon.sizeDelta = new Vector2(18f * pulse, 18f * pulse);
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
        marker.Fade = marker.Root.gameObject.AddComponent<CanvasGroup>();
        marker.Fade.blocksRaycasts = false;
        marker.Fade.interactable = false;

        marker.Icon = NewRect("Icon", marker.Root);
        marker.Icon.localRotation = Quaternion.Euler(0f, 0f, 45f);
        marker.IconImage = marker.Icon.gameObject.AddComponent<Image>();
        marker.IconImage.raycastTarget = false;
        Outline outline = marker.Icon.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.8f);
        outline.effectDistance = new Vector2(2f, 2f);

        RectTransform labelRect = NewRect("Label", marker.Root);
        labelRect.sizeDelta = new Vector2(240f, 50f);
        labelRect.anchoredPosition = new Vector2(0f, 34f);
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
