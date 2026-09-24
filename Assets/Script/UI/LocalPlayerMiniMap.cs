using Fusion;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OUTBREAK.UI
{
    /// <summary>
    /// Các dạng hình thể hiện Marker người chơi trên bản đồ.
    /// </summary>
    public enum MinimapMarkerShape
    {
        [InspectorName("Tam Giác Cân (Chuẩn Tọa Độ Tâm)")]
        Triangle,

        [InspectorName("Mũi Tên Tiêm Kích (Khuyết Đuôi Thể Thao)")]
        Arrowhead
    }

    /// <summary>
    /// Minimap chỉ dành riêng cho người chơi chính (Local Player có HasInputAuthority).
    /// Tuyệt đối không hiển thị người chơi khác.
    /// Hỗ trợ căn chỉnh vị trí chuẩn xác 100%, hình tam giác xoay đúng tâm, và tự do chỉnh kích cỡ Map Image.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LocalPlayerMiniMap : MonoBehaviour
    {
        private const string Map1ConfigPath = "Minimap/Map1MinimapConfig";

        public static LocalPlayerMiniMap SceneInstance { get; private set; }

        [Header("Cấu hình Bản Đồ")]
        [SerializeField] private MinimapMapConfig config;

        [Header("Kích Thước Map Image")]
        [Tooltip("Chiều rộng bản đồ hiển thị (pixel trên màn hình)")]
        [SerializeField, Min(100f)] private float mapWidth = 500f;
        [Tooltip("Chiều cao bản đồ hiển thị (pixel trên màn hình)")]
        [SerializeField, Min(100f)] private float mapHeight = 500f;
        [Tooltip("Nếu bật: chiều cao tự động tính theo tỉ lệ gốc của ảnh Sprite. Mặc định tắt để đảm bảo Map vuông 1:1 tương thích thế giới 3D 160m x 160m.")]
        [SerializeField] private bool matchSpriteAspect = false;
        [Tooltip("Khoảng đệm khung nền MiniMapPanel bao quanh Map Image")]
        [SerializeField] private Vector2 panelPadding = new Vector2(24f, 32f);

        [Header("Giới hạn Tọa độ Thế giới Map 1 (0m -> 160m)")]
        [Tooltip("Tọa độ góc Tây-Nam (South-West)")]
        [SerializeField] private Vector2 worldMin = new Vector2(0f, 0f);
        [Tooltip("Tọa độ góc Đông-Bắc (North-East)")]
        [SerializeField] private Vector2 worldMax = new Vector2(160f, 160f);

        [Header("Căn Chỉnh Viền Lề Bản Đồ (Loại Bỏ Viền Xám Ngoài Tường Bao)")]
        [Tooltip("Tỉ lệ lề viền của ảnh Map Image (Left, Right, Bottom, Top). Giúp loại bỏ khoảng viền ngoài của ảnh để mũi tên trùng khớp 100% với phòng ốc.")]
        [SerializeField] private Vector4 mapImageMargins = new Vector4(0.0354f, 0.0420f, 0.0143f, 0.0143f);
        [Tooltip("Bù trừ vị trí thủ công (pixel) nếu muốn dịch chuyển thêm")]
        [SerializeField] private Vector2 markerOffset = Vector2.zero;

        [Header("Cấu Hình Marker (Mũi Tên Người Chơi Chính)")]
        [Tooltip("Kiểu dáng hiển thị của mũi tên")]
        [SerializeField] private MinimapMarkerShape markerShape = MinimapMarkerShape.Triangle;
        [Tooltip("Kích thước của Marker")]
        [SerializeField, Range(12f, 60f)] private float markerSize = 24f;
        [Tooltip("Bật viền đen tương phản để marker luôn sắc nét trên mọi nền phòng")]
        [SerializeField] private bool showMarkerBorder = true;
        [SerializeField] private Color markerBorderColor = new Color(0.05f, 0.05f, 0.05f, 0.95f);
        [SerializeField, Range(1f, 6f)] private float markerBorderWidth = 2.5f;
        [Tooltip("Hiển thị chấm tròn nhỏ đánh dấu chính xác tọa độ tâm người chơi")]
        [SerializeField] private bool showCenterDot = true;
        [SerializeField] private Color centerDotColor = Color.white;
        [SerializeField, Range(1f, 8f)] private float centerDotSize = 4f;

        [Header("Hiệu Ứng Di Chuyển Mượt")]
        [SerializeField] private bool smoothMovement = true;
        [SerializeField, Range(5f, 35f)] private float smoothSpeed = 18f;

        [Header("Cài Đặt Mở Rộng")]
        [SerializeField] private bool hideOnStart = true;
        [SerializeField, HideInInspector] private float mapSize = 500f; // Tương thích dữ liệu cũ

        [Header("Tham chiếu UI (Tự động tìm nếu để trống)")]
        [SerializeField] private GameObject mapPanel;
        [SerializeField] private RectTransform mapRect;
        [SerializeField] private Image mapImage;
        [SerializeField] private Button toggleButton;
        [SerializeField] private Text toggleLabel;
        [SerializeField] private TMPro.TMP_Text toggleLabelTMP;
        [SerializeField] private RectTransform marker;
        [SerializeField] private Graphic markerGraphic;

        private PlayerController owner;
        private bool isSceneCanvasInstance;

        private void Awake()
        {
            if (mapSize > 100f && mapSize != 500f && mapWidth == 500f && mapHeight == 500f)
            {
                mapWidth = mapSize;
                mapHeight = mapSize;
            }

            owner = GetComponent<PlayerController>();

            // Nếu script này gắn trên PlayerController (bởi PlayerController.cs)
            if (owner != null)
            {
                // Kiểm tra xem trong Scene đã có LocalPlayerMiniMap gắn trên Canvas chưa
                if (SceneInstance != null && SceneInstance != this)
                {
                    SceneInstance.BindLocalPlayer(owner);
                    Destroy(this);
                    return;
                }
                return;
            }

            // Nếu script này gắn trên Canvas trong Scene (LocalMiniMapCanvas)
            isSceneCanvasInstance = true;
            SceneInstance = this;
        }

        private void Start()
        {
            // Nếu là component trên PlayerController (và chưa có scene instance)
            if (owner != null)
            {
                if (!IsMap1Scene() || !IsLocalPlayer(owner))
                {
                    Destroy(this);
                    return;
                }

                // Tìm scene instance nếu có
                var existingCanvasHUD = FindFirstObjectByType<LocalPlayerMiniMap>();
                if (existingCanvasHUD != null && existingCanvasHUD != this)
                {
                    existingCanvasHUD.BindLocalPlayer(owner);
                    Destroy(this);
                    return;
                }
            }

            LoadConfig();
            SetupUIReferences();
            ApplyMapSize();
            UpdateMarker(instant: true);
        }

        private void Update()
        {
            // Phím tắt M để bật/tắt nhanh qua New Input System
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.mKey.wasPressedThisFrame)
            {
                ToggleVisibility();
            }

            // Nếu chưa tìm thấy local player thì tìm
            if (owner == null || owner.Object == null || !owner.Object.IsValid || !owner.HasInputAuthority)
            {
                FindLocalPlayer();
            }
        }

        private void LateUpdate()
        {
            if (marker != null && owner != null && owner.Object != null && owner.Object.IsValid)
            {
                UpdateMarker(instant: false);
            }
        }

        private void OnDestroy()
        {
            if (SceneInstance == this)
            {
                SceneInstance = null;
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            ApplyMapSize();
            SyncMarkerGraphicSettings();
        }

        [ContextMenu("Căn Chỉnh Kích Thước & Marker Ngay")]
        public void RefreshMinimapInEditor()
        {
            SetupUIReferences();
            ApplyMapSize();
            SyncMarkerGraphicSettings();
        }
#endif

        public void BindLocalPlayer(PlayerController player)
        {
            if (player == null || !player.HasInputAuthority) return;
            owner = player;
            UpdateMarker(instant: true);
        }

        private void FindLocalPlayer()
        {
            var players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            foreach (var p in players)
            {
                if (p != null && p.Object != null && p.Object.IsValid && p.HasInputAuthority)
                {
                    BindLocalPlayer(p);
                    break;
                }
            }
        }

        private static bool IsLocalPlayer(PlayerController pc)
        {
            return pc != null && pc.Object != null && pc.Object.IsValid && pc.HasInputAuthority;
        }

        private static bool IsMap1Scene() => SceneManager.GetActiveScene().name.StartsWith("Map1");

        private void LoadConfig()
        {
            if (config == null)
            {
                config = Resources.Load<MinimapMapConfig>(Map1ConfigPath);
            }

            if (config != null)
            {
                if (config.worldMax != Vector2.zero && config.worldMax != config.worldMin)
                {
                    worldMin = config.worldMin;
                    worldMax = config.worldMax;
                }
            }
        }

        /// <summary>
        /// Điều chỉnh kích cỡ của Map Image và cập nhật khung nền MiniMapPanel.
        /// </summary>
        public void ApplyMapSize()
        {
            if (mapRect == null && mapImage != null)
            {
                mapRect = mapImage.GetComponent<RectTransform>();
            }

            if (mapRect == null) return;

            float w = mapWidth;
            float h = mapHeight;

            // Nếu khóa theo tỉ lệ sprite
            if (matchSpriteAspect && mapImage != null && mapImage.sprite != null && mapImage.sprite.rect.width > 0f)
            {
                h = w * (mapImage.sprite.rect.height / mapImage.sprite.rect.width);
            }

            mapRect.anchorMin = new Vector2(0.5f, 0.5f);
            mapRect.anchorMax = new Vector2(0.5f, 0.5f);
            mapRect.pivot = new Vector2(0.5f, 0.5f);
            mapRect.sizeDelta = new Vector2(w, h);
            mapRect.anchoredPosition = new Vector2(0f, -12f);

            // Cập nhật khung nền panel bao quanh Map Image
            if (mapPanel != null)
            {
                RectTransform panelRect = mapPanel.GetComponent<RectTransform>();
                if (panelRect != null)
                {
                    panelRect.sizeDelta = new Vector2(w + panelPadding.x, h + panelPadding.y + 24f);
                }
            }

            // Đảm bảo marker luôn có kích thước và pivot chuẩn giữa (0.5, 0.5)
            if (marker != null)
            {
                marker.anchorMin = new Vector2(0.5f, 0.5f);
                marker.anchorMax = new Vector2(0.5f, 0.5f);
                marker.pivot = new Vector2(0.5f, 0.5f);
                marker.sizeDelta = Vector2.one * markerSize;
                marker.localScale = Vector3.one;
            }
        }

        private void SetupUIReferences()
        {
            Transform root = isSceneCanvasInstance ? transform : null;

            // 1. Tìm hoặc tạo MiniMapPanel
            if (mapPanel == null)
            {
                if (root != null)
                {
                    Transform panelTr = root.Find("MiniMapPanel");
                    if (panelTr != null) mapPanel = panelTr.gameObject;
                }
            }

            // Nếu chạy từ PlayerController mà không có scene canvas
            if (mapPanel == null && !isSceneCanvasInstance)
            {
                BuildDynamicCanvas();
                return;
            }

            if (mapPanel == null && root != null)
            {
                mapPanel = CreateImage("MiniMapPanel", root, new Color(0.015f, 0.035f, 0.055f, 0.96f));
            }

            if (mapPanel == null) return;

            Sprite sprite = config != null ? config.mapSprite : null;

            // 2. Tìm hoặc tạo Map Image (Map 1)
            if (mapImage == null)
            {
                Transform mapTr = mapPanel.transform.Find("MapImage");
                if (mapTr == null) mapTr = mapPanel.transform.Find("Map 1");
                if (mapTr != null) mapImage = mapTr.GetComponent<Image>();
            }

            if (mapImage == null)
            {
                GameObject mapObj = CreateImage("Map 1", mapPanel.transform, Color.white);
                mapImage = mapObj.GetComponent<Image>();
                mapRect = mapObj.GetComponent<RectTransform>();
            }
            else
            {
                mapRect = mapImage.GetComponent<RectTransform>();
            }

            if (mapImage != null && mapImage.sprite == null && sprite != null)
            {
                mapImage.sprite = sprite;
            }

            // Áp dụng kích cỡ Map Image
            ApplyMapSize();

            // 3. Tìm hoặc tạo Marker (Mũi tên người chơi chính)
            if (marker == null)
            {
                Transform markerTr = mapImage.transform.Find("PlayerMarker");
                if (markerTr == null) markerTr = mapImage.transform.Find("LocalPlayerMarker");
                if (markerTr == null && mapPanel != null)
                {
                    markerTr = mapPanel.transform.Find("PlayerMarker");
                    if (markerTr == null) markerTr = mapPanel.transform.Find("LocalPlayerMarker");
                }
                if (markerTr != null) marker = markerTr.GetComponent<RectTransform>();
            }

            if (marker == null)
            {
                GameObject markerObj = new GameObject("PlayerMarker", typeof(RectTransform), typeof(CanvasRenderer), typeof(MinimapMarkerGraphic));
                markerObj.transform.SetParent(mapImage.transform, false);
                marker = markerObj.GetComponent<RectTransform>();
                markerGraphic = markerObj.GetComponent<MinimapMarkerGraphic>();
            }
            else
            {
                // Đảm bảo marker là con của mapImage để tọa độ luôn khớp tuyệt đối
                if (marker.parent != mapImage.transform)
                {
                    marker.SetParent(mapImage.transform, false);
                }

                markerGraphic = marker.GetComponent<Graphic>();
                if (markerGraphic == null)
                {
                    markerGraphic = marker.gameObject.AddComponent<MinimapMarkerGraphic>();
                }
            }

            // Chuẩn hóa Transform cho Marker: Pivot (0.5, 0.5) tại chính giữa để xoay không bị lệch
            marker.anchorMin = new Vector2(0.5f, 0.5f);
            marker.anchorMax = new Vector2(0.5f, 0.5f);
            marker.pivot = new Vector2(0.5f, 0.5f);
            marker.sizeDelta = Vector2.one * markerSize;
            marker.localScale = Vector3.one;
            marker.anchoredPosition3D = Vector3.zero;

            SyncMarkerGraphicSettings();

            // 4. Tìm hoặc tạo Nút bấm Ẩn/Hiện Minimap (Toggle Button)
            Transform canvasTransform = root != null ? root : mapPanel.transform.parent;
            if (toggleButton == null && canvasTransform != null)
            {
                Transform btnTr = canvasTransform.Find("ToggleMiniMapButton");
                if (btnTr == null) btnTr = canvasTransform.Find("ToggleButton");
                if (btnTr == null) btnTr = canvasTransform.Find("ToggleMiniMap");
                if (btnTr != null) toggleButton = btnTr.GetComponent<Button>();
            }

            if (toggleButton == null && canvasTransform != null)
            {
                GameObject toggleObj = CreateImage("ToggleMiniMapButton", canvasTransform, new Color(0.04f, 0.37f, 0.55f, 0.98f));
                RectTransform toggleRect = toggleObj.GetComponent<RectTransform>();
                toggleRect.anchorMin = toggleRect.anchorMax = Vector2.one;
                toggleRect.pivot = Vector2.one;
                toggleRect.anchoredPosition = new Vector2(-22f, -22f);
                toggleRect.sizeDelta = new Vector2(130f, 36f);

                toggleButton = toggleObj.AddComponent<Button>();
                toggleButton.targetGraphic = toggleObj.GetComponent<Image>();

                GameObject labelObj = CreateText("Label", toggleObj.transform, "Hiện bản đồ", 13, TextAnchor.MiddleCenter);
                toggleLabel = labelObj.GetComponent<Text>();
                RectTransform labelRect = labelObj.GetComponent<RectTransform>();
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = Vector2.one;
                labelRect.sizeDelta = Vector2.zero;
            }
            else if (toggleButton != null)
            {
                if (toggleLabel == null)
                {
                    toggleLabel = toggleButton.GetComponentInChildren<Text>(true);
                }
                if (toggleLabelTMP == null)
                {
                    toggleLabelTMP = toggleButton.GetComponentInChildren<TMPro.TMP_Text>(true);
                }
            }

            if (toggleButton != null)
            {
                toggleButton.onClick.RemoveListener(ToggleVisibility);
                toggleButton.onClick.AddListener(ToggleVisibility);
            }

            // Bắt đầu game: mặc định ẩn Minimap theo cấu hình
            if (hideOnStart && mapPanel != null)
            {
                mapPanel.SetActive(false);
            }

            UpdateToggleLabel();
        }

        private void SyncMarkerGraphicSettings()
        {
            if (markerGraphic is MinimapMarkerGraphic mg)
            {
                mg.Shape = markerShape;
                mg.ShowBorder = showMarkerBorder;
                mg.BorderColor = markerBorderColor;
                mg.BorderWidth = markerBorderWidth;
                mg.ShowCenterDot = showCenterDot;
                mg.CenterDotColor = centerDotColor;
                mg.CenterDotSize = centerDotSize;
                mg.SetVerticesDirty();
            }
        }

        private void BuildDynamicCanvas()
        {
            GameObject canvasObject = new GameObject("LocalMiniMapCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            DontDestroyOnLoad(canvasObject);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 90;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;

            isSceneCanvasInstance = false;
            SetupUIReferences();
        }

        public void ToggleVisibility()
        {
            if (mapPanel == null) return;
            bool nextState = !mapPanel.activeSelf;
            mapPanel.SetActive(nextState);
            UpdateToggleLabel();
        }

        private void UpdateToggleLabel()
        {
            bool isShowing = mapPanel != null && mapPanel.activeSelf;
            string text = isShowing ? "Ẩn bản đồ" : "Hiện bản đồ";
            if (toggleLabel != null) toggleLabel.text = text;
            if (toggleLabelTMP != null) toggleLabelTMP.text = text;
        }

        private void UpdateMarker(bool instant = false)
        {
            if (owner == null || marker == null) return;

            Vector3 position = owner.transform.position;
            float normX = Mathf.Clamp01(Mathf.InverseLerp(worldMin.x, worldMax.x, position.x));
            float normY = Mathf.Clamp01(Mathf.InverseLerp(worldMin.y, worldMax.y, position.z));

            float w = (mapRect != null && mapRect.rect.width > 0f) ? mapRect.rect.width : mapWidth;
            float h = (mapRect != null && mapRect.rect.height > 0f) ? mapRect.rect.height : mapHeight;

            // Khớp chính xác phạm vi bên trong viền tường bao của Map Image
            float minX = -0.5f * w + mapImageMargins.x * w;
            float maxX =  0.5f * w - mapImageMargins.y * w;
            float minY = -0.5f * h + mapImageMargins.z * h;
            float maxY =  0.5f * h - mapImageMargins.w * h;

            float targetX = Mathf.Lerp(minX, maxX, normX) + markerOffset.x;
            float targetY = Mathf.Lerp(minY, maxY, normY) + markerOffset.y;
            Vector2 targetPos = new Vector2(targetX, targetY);

            // Góc quay: Hướng mắt / thân người chơi chính trong thế giới thực tế
            float targetAngle = -owner.transform.eulerAngles.y;

            if (smoothMovement && !instant && Application.isPlaying)
            {
                float dt = Time.deltaTime;
                marker.anchoredPosition = Vector2.Lerp(marker.anchoredPosition, targetPos, dt * smoothSpeed);

                float currentZ = marker.localEulerAngles.z;
                float nextZ = Mathf.LerpAngle(currentZ, targetAngle, dt * smoothSpeed);
                marker.localEulerAngles = new Vector3(0f, 0f, nextZ);
            }
            else
            {
                marker.anchoredPosition = targetPos;
                marker.localEulerAngles = new Vector3(0f, 0f, targetAngle);
            }

            // Cập nhật màu sắc theo Role
            Color roleColor = GetMarkerColor();
            if (markerGraphic != null)
            {
                markerGraphic.color = roleColor;
                SyncMarkerGraphicSettings();
            }
            else
            {
                Image img = marker.GetComponent<Image>();
                if (img != null) img.color = roleColor;
            }
        }

        public Color GetMarkerColor()
        {
            if (owner == null) return Color.white;
            OUTBREAK.Game.PlayerState state = owner.GetComponent<OUTBREAK.Game.PlayerState>();
            if (state == null || !state.IsNetworkReady) return new Color(0.15f, 0.9f, 1f);

            switch (state.CurrentRole)
            {
                case OUTBREAK.Core.PlayerRole.DCA:
                    return new Color(0.15f, 0.9f, 1f);      // Xanh dương Cyan
                case OUTBREAK.Core.PlayerRole.Infected:
                    return new Color(1f, 0.25f, 0.25f);     // Đỏ rực
                case OUTBREAK.Core.PlayerRole.Survivor:
                    return new Color(0.25f, 1f, 0.45f);     // Xanh lá tươi
                default:
                    return Color.white;
            }
        }

        private static GameObject CreateImage(string name, Transform parent, Color color)
        {
            GameObject result = new GameObject(name, typeof(RectTransform), typeof(Image));
            result.transform.SetParent(parent, false);
            result.GetComponent<Image>().color = color;
            return result;
        }

        private static GameObject CreateText(string name, Transform parent, string value, int fontSize, TextAnchor alignment)
        {
            GameObject result = new GameObject(name, typeof(RectTransform), typeof(Text));
            result.transform.SetParent(parent, false);
            Text text = result.GetComponent<Text>();
            text.text = value;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.alignment = alignment;
            text.color = Color.white;
            return result;
        }
    }

    /// <summary>
    /// Vẽ Marker tam giác / mũi tên chỉ hướng cho người chơi chính trên Minimap.
    /// Toàn bộ đỉnh được tính toán đối xứng tuyệt đối qua tâm (0,0) để khi xoay hướng không bị lệch tâm hay quăng lắc.
    /// Hỗ trợ viền đen tương phản cao và điểm tâm tròn đánh dấu vị trí tọa độ người chơi.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MinimapMarkerGraphic : Graphic
    {
        public MinimapMarkerShape Shape = MinimapMarkerShape.Triangle;
        public bool ShowBorder = true;
        public Color BorderColor = new Color(0.05f, 0.05f, 0.05f, 0.95f);
        public float BorderWidth = 2.5f;
        public bool ShowCenterDot = true;
        public Color CenterDotColor = Color.white;
        public float CenterDotSize = 4f;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();

            float half = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * 0.5f;
            if (half < 1f) half = 12f;

            if (Shape == MinimapMarkerShape.Triangle)
            {
                PopulateTriangle(vh, half);
            }
            else
            {
                PopulateArrowhead(vh, half);
            }

            if (ShowCenterDot && CenterDotSize > 0.5f)
            {
                PopulateCenterDot(vh);
            }
        }

        private void PopulateTriangle(VertexHelper vh, float half)
        {
            UIVertex v = UIVertex.simpleVert;

            // 1. Viền ngoài (Border)
            if (ShowBorder && BorderWidth > 0f)
            {
                v.color = BorderColor;
                float b = BorderWidth;

                // Đỉnh trước
                v.position = new Vector3(0f, half + b * 1.25f, 0f);
                int b0 = vh.currentVertCount;
                vh.AddVert(v);

                // Góc trái
                v.position = new Vector3(-half * 0.75f - b * 1.1f, -half - b, 0f);
                int b1 = vh.currentVertCount;
                vh.AddVert(v);

                // Góc phải
                v.position = new Vector3(half * 0.75f + b * 1.1f, -half - b, 0f);
                int b2 = vh.currentVertCount;
                vh.AddVert(v);

                vh.AddTriangle(b0, b1, b2);
            }

            // 2. Tam giác chính (Cân xứng tuyệt đối quanh tâm 0,0)
            v.color = color;

            // Đỉnh nhọn chỉ hướng (hướng lên trên +Y)
            v.position = new Vector3(0f, half, 0f);
            int v0 = vh.currentVertCount;
            vh.AddVert(v);

            // Đáy trái
            v.position = new Vector3(-half * 0.75f, -half, 0f);
            int v1 = vh.currentVertCount;
            vh.AddVert(v);

            // Đáy phải
            v.position = new Vector3(half * 0.75f, -half, 0f);
            int v2 = vh.currentVertCount;
            vh.AddVert(v);

            vh.AddTriangle(v0, v1, v2);
        }

        private void PopulateArrowhead(VertexHelper vh, float half)
        {
            UIVertex v = UIVertex.simpleVert;

            // 1. Viền ngoài (Border)
            if (ShowBorder && BorderWidth > 0f)
            {
                v.color = BorderColor;
                float b = BorderWidth;

                v.position = new Vector3(0f, half + b * 1.25f, 0f); // Đỉnh nhọn
                int b0 = vh.currentVertCount;
                vh.AddVert(v);

                v.position = new Vector3(-half * 0.85f - b * 1.1f, -half - b, 0f); // Cánh trái
                int b1 = vh.currentVertCount;
                vh.AddVert(v);

                v.position = new Vector3(0f, -half * 0.35f - b * 0.5f, 0f); // Đáy khuyết
                int b2 = vh.currentVertCount;
                vh.AddVert(v);

                v.position = new Vector3(half * 0.85f + b * 1.1f, -half - b, 0f); // Cánh phải
                int b3 = vh.currentVertCount;
                vh.AddVert(v);

                vh.AddTriangle(b0, b1, b2);
                vh.AddTriangle(b0, b2, b3);
            }

            // 2. Mũi tên chính
            v.color = color;

            // Đỉnh nhọn phía trước (+Y)
            v.position = new Vector3(0f, half, 0f);
            int v0 = vh.currentVertCount;
            vh.AddVert(v);

            // Cánh trái
            v.position = new Vector3(-half * 0.85f, -half, 0f);
            int v1 = vh.currentVertCount;
            vh.AddVert(v);

            // Đáy khuyết vào trong
            v.position = new Vector3(0f, -half * 0.35f, 0f);
            int v2 = vh.currentVertCount;
            vh.AddVert(v);

            // Cánh phải
            v.position = new Vector3(half * 0.85f, -half, 0f);
            int v3 = vh.currentVertCount;
            vh.AddVert(v);

            vh.AddTriangle(v0, v1, v2);
            vh.AddTriangle(v0, v2, v3);
        }

        private void PopulateCenterDot(VertexHelper vh)
        {
            UIVertex v = UIVertex.simpleVert;
            float r = CenterDotSize * 0.5f;

            // Viền tối nhỏ quanh tâm
            v.color = BorderColor;
            float rb = r + 1f;
            int bCenter = vh.currentVertCount;
            v.position = Vector3.zero;
            vh.AddVert(v);

            v.position = new Vector3(0f, rb, 0f);
            int b1 = vh.currentVertCount;
            vh.AddVert(v);
            v.position = new Vector3(rb, 0f, 0f);
            int b2 = vh.currentVertCount;
            vh.AddVert(v);
            v.position = new Vector3(0f, -rb, 0f);
            int b3 = vh.currentVertCount;
            vh.AddVert(v);
            v.position = new Vector3(-rb, 0f, 0f);
            int b4 = vh.currentVertCount;
            vh.AddVert(v);

            vh.AddTriangle(bCenter, b1, b2);
            vh.AddTriangle(bCenter, b2, b3);
            vh.AddTriangle(bCenter, b3, b4);
            vh.AddTriangle(bCenter, b4, b1);

            // Điểm tâm sáng
            v.color = CenterDotColor;
            int cCenter = vh.currentVertCount;
            v.position = Vector3.zero;
            vh.AddVert(v);

            v.position = new Vector3(0f, r, 0f);
            int c1 = vh.currentVertCount;
            vh.AddVert(v);
            v.position = new Vector3(r, 0f, 0f);
            int c2 = vh.currentVertCount;
            vh.AddVert(v);
            v.position = new Vector3(0f, -r, 0f);
            int c3 = vh.currentVertCount;
            vh.AddVert(v);
            v.position = new Vector3(-r, 0f, 0f);
            int c4 = vh.currentVertCount;
            vh.AddVert(v);

            vh.AddTriangle(cCenter, c1, c2);
            vh.AddTriangle(cCenter, c2, c3);
            vh.AddTriangle(cCenter, c3, c4);
            vh.AddTriangle(cCenter, c4, c1);
        }
    }
}

