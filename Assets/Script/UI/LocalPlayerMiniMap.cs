using Fusion;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OUTBREAK.UI
{
    /// <summary>
    /// Minimap chỉ dành riêng cho người chơi chính (Local Player có HasInputAuthority).
    /// Tuyệt đối không hiển thị người chơi khác.
    /// Có thể gắn trực tiếp lên LocalMiniMapCanvas trong Scene hoặc để PlayerController tự kích hoạt.
    /// Hỗ trợ cả 3 Role: Survivor (Xanh lá), Infected (Đỏ), DCA (Xanh dương/Cyan).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LocalPlayerMiniMap : MonoBehaviour
    {
        private const string Map1ConfigPath = "Minimap/Map1MinimapConfig";

        public static LocalPlayerMiniMap SceneInstance { get; private set; }

        [Header("Cấu hình Bản Đồ")]
        [SerializeField] private MinimapMapConfig config;
        [SerializeField, Min(100f)] private float mapSize = 600f;
        [SerializeField, Min(10f)] private float markerSize = 24f;
        [SerializeField] private bool hideOnStart = true;

        [Header("Giới hạn Tọa độ Thế giới Map 1 (0m -> 160m)")]
        [SerializeField] private Vector2 worldMin = new Vector2(0f, 0f);
        [SerializeField] private Vector2 worldMax = new Vector2(160f, 160f);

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
        private float mapHeight;
        private bool isSceneCanvasInstance;

        private void Awake()
        {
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
            UpdateMarker();
        }

        private void Update()
        {
            // Phím tắt M để bật/tắt nhanh qua New Input System (tránh lỗi InvalidOperationException)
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
                UpdateMarker();
            }
        }

        private void OnDestroy()
        {
            if (SceneInstance == this)
            {
                SceneInstance = null;
            }
        }

        public void BindLocalPlayer(PlayerController player)
        {
            if (player == null || !player.HasInputAuthority) return;
            owner = player;
            UpdateMarker();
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

            // Tính mapHeight theo tỉ lệ sprite
            Sprite sprite = config != null ? config.mapSprite : null;
            if (sprite != null && sprite.rect.width > 0f)
            {
                mapHeight = mapSize * sprite.rect.height / sprite.rect.width;
            }
            else
            {
                mapHeight = mapSize;
            }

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
                mapRect.anchorMin = mapRect.anchorMax = new Vector2(0.5f, 0.5f);
                mapRect.pivot = new Vector2(0.5f, 0.5f);
                mapRect.anchoredPosition = new Vector2(0f, -12f);
                mapRect.sizeDelta = new Vector2(mapSize, mapHeight);
            }
            else
            {
                mapRect = mapImage.GetComponent<RectTransform>();
            }

            if (mapImage != null && mapImage.sprite == null && sprite != null)
            {
                mapImage.sprite = sprite;
            }

            // 3. Tìm hoặc tạo Marker (Mũi tên người chơi chính)
            if (marker == null)
            {
                Transform markerTr = mapImage.transform.Find("PlayerMarker");
                if (markerTr == null) markerTr = mapImage.transform.Find("LocalPlayerMarker");
                if (markerTr != null) marker = markerTr.GetComponent<RectTransform>();
            }

            if (marker == null)
            {
                GameObject markerObj = new GameObject("PlayerMarker", typeof(RectTransform), typeof(CanvasRenderer), typeof(MinimapMarkerGraphic));
                markerObj.transform.SetParent(mapImage.transform, false);
                marker = markerObj.GetComponent<RectTransform>();
                marker.anchorMin = marker.anchorMax = new Vector2(0.5f, 0.5f);
                marker.pivot = new Vector2(0.5f, 0.5f);
                marker.sizeDelta = Vector2.one * markerSize;
                markerGraphic = markerObj.GetComponent<MinimapMarkerGraphic>();
            }
            else
            {
                markerGraphic = marker.GetComponent<Graphic>();
            }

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

            // Bắt đầu game: mặc định ẩn Minimap theo yêu cầu
            if (hideOnStart && mapPanel != null)
            {
                mapPanel.SetActive(false);
            }

            UpdateToggleLabel();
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

        private void UpdateMarker()
        {
            if (owner == null || marker == null) return;

            Vector3 position = owner.transform.position;
            float normX = Mathf.Clamp01(Mathf.InverseLerp(worldMin.x, worldMax.x, position.x));
            float normY = Mathf.Clamp01(Mathf.InverseLerp(worldMin.y, worldMax.y, position.z));

            float w = (mapRect != null && mapRect.rect.width > 0f) ? mapRect.rect.width : mapSize;
            float h = (mapRect != null && mapRect.rect.height > 0f) ? mapRect.rect.height : mapHeight;

            // Đặt vị trí mũi tên tương ứng trên bản đồ (tâm là 0,0)
            marker.anchoredPosition = new Vector2((normX - 0.5f) * w, (normY - 0.5f) * h);

            // Xoay mũi tên theo góc nhìn / hướng mặt của người chơi chính
            marker.localEulerAngles = new Vector3(0f, 0f, -owner.transform.eulerAngles.y);

            // Cập nhật màu sắc theo Role
            Color roleColor = GetMarkerColor();
            if (markerGraphic != null)
            {
                markerGraphic.color = roleColor;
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
    /// Vẽ mũi tên nhọn tiêm kích (Chevron Arrow) chỉ hướng đi của người chơi.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MinimapMarkerGraphic : Graphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float half = rectTransform.rect.width * 0.5f;
            UIVertex vertex = UIVertex.simpleVert;
            vertex.color = color;

            // Đỉnh nhọn phía trước (hướng lên trên)
            vertex.position = new Vector3(0f, half * 1.35f, 0f);
            mesh.AddVert(vertex);

            // Cánh trái
            vertex.position = new Vector3(-half * 0.85f, -half * 0.9f, 0f);
            mesh.AddVert(vertex);

            // Đáy khuyết vào trong (tạo hình dáng mũi tên tiêm kích thể thao sắc nét)
            vertex.position = new Vector3(0f, -half * 0.35f, 0f);
            mesh.AddVert(vertex);

            // Cánh phải
            vertex.position = new Vector3(half * 0.85f, -half * 0.9f, 0f);
            mesh.AddVert(vertex);

            // Hai tam giác tạo thành hình chevron
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(0, 2, 3);
        }
    }
}
