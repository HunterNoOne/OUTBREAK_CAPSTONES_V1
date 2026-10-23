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
    /// Sử dụng Image chuẩn của Unity UI cho PlayerMarker, bảo đảm không bị mất ảnh.
    /// Hỗ trợ căn chỉnh tọa độ chính xác 100%, bù trừ viền lề và góc quay.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LocalPlayerMiniMap : MonoBehaviour
    {
        private const string Map1ConfigPath = "Minimap/Map1MinimapConfig";

        public static LocalPlayerMiniMap SceneInstance { get; private set; }

        [Header("Cấu hình Bản Đồ")]
        [SerializeField] private MinimapMapConfig config;
        [Tooltip("Ưu tiên giữ nguyên tọa độ World Min / World Max đã nhập ở Inspector dưới đây, tránh bị file Config tự động ghi đè lúc chạy.")]
        [SerializeField] private bool useInspectorWorldBounds = true;

        [Header("Kích Thước Map Image")]
        [Tooltip("Chiều rộng bản đồ hiển thị (pixel trên màn hình)")]
        [SerializeField, Min(100f)] private float mapWidth = 450f;
        [Tooltip("Chiều cao bản đồ hiển thị (pixel trên màn hình)")]
        [SerializeField, Min(100f)] private float mapHeight = 450f;
        [Tooltip("Nếu bật: chiều cao tự động tính theo tỉ lệ gốc của ảnh Sprite. Mặc định tắt để đảm bảo Map vuông 1:1 tương thích thế giới 3D 160m x 160m.")]
        [SerializeField] private bool matchSpriteAspect = false;
        [Tooltip("Khoảng đệm khung nền MiniMapPanel bao quanh Map Image")]
        [SerializeField] private Vector2 panelPadding = new Vector2(24f, 32f);

        [Header("Giới hạn Tọa độ Thế giới (Map 1: 0->200m, Map 2: 0->160m)")]
        [Tooltip("Tọa độ góc Tây-Nam (South-West)")]
        [SerializeField] private Vector2 worldMin = new Vector2(0f, 0f);
        [Tooltip("Tọa độ góc Đông-Bắc (North-East)")]
        [SerializeField] private Vector2 worldMax = new Vector2(200f, 200f);

        [Header("Căn Chỉnh Viền Lề Bản Đồ (Loại Bỏ Viền Xám Ngoài Tường Bao)")]
        [Tooltip("Tỉ lệ lề viền của ảnh Map Image (X=Trái, Y=Phải, Z=Dưới, W=Trên). Giúp loại bỏ khoảng viền ngoài của ảnh để mũi tên trùng khớp 100% với phòng ốc.")]
        [SerializeField] private Vector4 mapImageMargins = new Vector4(0.0354f, 0.0420f, 0.0143f, 0.0143f);
        [Tooltip("Bù trừ vị trí thủ công (pixel) nếu muốn dịch chuyển thêm")]
        [SerializeField] private Vector2 markerOffset = Vector2.zero;

        [Header("Hình Ảnh Marker (Tránh Mất Image)")]
        [Tooltip("Kéo thả ảnh Sprite mũi tên vào đây (Ví dụ: image-removebg-preview hoặc icon mũi tên tùy chọn). Nếu để trống script sẽ dùng Sprite sẵn có hoặc tự tạo mũi tên chuẩn.")]
        [SerializeField] private Sprite markerSprite;
        [Tooltip("Tùy chọn đổi màu mũi tên theo vai trò người chơi (DCA: Xanh dương, Infected: Đỏ, Survivor: Xanh lá). Tắt đi để giữ nguyên màu gốc của ảnh Sprite.")]
        [SerializeField] private bool tintMarkerByRole = false;
        [Tooltip("Màu hiển thị của Marker nếu không đổi màu theo vai trò")]
        [SerializeField] private Color markerColor = Color.white;
        [Tooltip("Bù góc xoay (độ) nếu Sprite gốc không chỉ thẳng lên trên")]
        [SerializeField] private float rotationOffset = 0f;
        [Tooltip("Nếu bật: Marker xoay theo hướng nhìn người chơi. Tắt: Marker đứng im cố định (không xoay).")]
        [SerializeField] private bool rotateMarkerWithPlayer = false;
        // [Tooltip("Đảo ngược trục ngang X")]
        // [SerializeField] private bool invertX = false;
        // [Tooltip("Đảo ngược trục dọc Y")]
        // [SerializeField] private bool invertY = false;

        [Header("Cấu Hình Marker (Mũi Tên Người Chơi Chính)")]
        [Tooltip("Kích thước của Marker")]
        [SerializeField, Range(12f, 60f)] private float markerSize = 24f;
        [Tooltip("Bật viền đen tương phản để marker luôn sắc nét trên mọi nền phòng")]
        [SerializeField] private bool showMarkerBorder = true;
        [SerializeField] private Color markerBorderColor = new Color(0.05f, 0.05f, 0.05f, 0.95f);
        [SerializeField, Range(0.5f, 6f)] private float markerBorderWidth = 1.5f;
        [Tooltip("Hiển thị chấm tròn nhỏ đánh dấu chính xác tọa độ tâm người chơi")]
        [SerializeField] private bool showCenterDot = true;
        [SerializeField] private Color centerDotColor = Color.white;
        [SerializeField, Range(1f, 8f)] private float centerDotSize = 3f;

        [Header("Cài Đặt Mở Rộng")]
        [SerializeField] private bool hideOnStart = true;
        [SerializeField, HideInInspector] private float mapSize = 500f;

        [Header("Tham chiếu UI (Tự động tìm nếu để trống)")]
        [SerializeField] private GameObject mapPanel;
        [SerializeField] private RectTransform mapRect;
        [SerializeField] private Image mapImage;
        [SerializeField] private RawImage mapRawImage;
        [SerializeField] private Button toggleButton;
        [SerializeField] private Text toggleLabel;
        [SerializeField] private TMPro.TMP_Text toggleLabelTMP;
        [SerializeField] private RectTransform marker;
        [SerializeField] private Image markerImage;
        [SerializeField] private Graphic markerGraphic;

        [Header("MiniMapCanvas (Camera/RenderTexture - ẩn khi mở LocalMiniMap)")]
        [Tooltip("Kéo thả GameObject MiniMapCanvas vào đây. Khi mở LocalMiniMapCanvas sẽ tự ẩn MiniMapCanvas và ngược lại.")]
        [SerializeField] private GameObject miniMapCanvas;

        private PlayerController owner;
        private bool isSceneCanvasInstance;
        private static Sprite _defaultGeneratedArrowSprite;

        // ── FPS Optimization: Throttle timers ──────────────────────────────
        private float _findPlayerTimer = 0f;
        private const float FindPlayerInterval = 1f; // tìm player tối đa 1 lần/giây
        // private bool _worldBoundsValidated = false;   // cache để tránh GameObject.Find mỗi frame
        private OUTBREAK.Game.PlayerState _cachedPlayerState; // cache để tránh GetComponent mỗi frame

        private void Awake()
        {
            // Tự động vô hiệu hóa nếu dự án đang dùng MinimapUI mới (MinimapController kiểu Among Us)
            if (FindFirstObjectByType<Outbreak.Minimap.MinimapController>() != null || Outbreak.Minimap.MinimapController.Instance != null)
            {
                gameObject.SetActive(false);
                enabled = false;
                return;
            }

            if (mapSize > 100f && mapSize != 500f && mapWidth == 500f && mapHeight == 500f)
            {
                mapWidth = mapSize;
                mapHeight = mapSize;
            }

            ValidateAndFixWorldBounds();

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

            GetMiniMapCanvas();
        }

        private void Start()
        {
            // Nếu là component trên PlayerController (và chưa có scene instance)
            if (owner != null)
            {
                if (IsInLobbyOrLoginScene() || !IsLocalPlayerOrOffline(owner))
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

            ValidateAndFixWorldBounds();
            LoadConfig();
            SetupUIReferences();
            ApplyMapSize();

            // Khởi tạo trạng thái ẩn/hiện ban đầu
            if (hideOnStart)
            {
                SetVisibility(false);
            }
            else
            {
                SetVisibility(mapPanel != null && mapPanel.activeSelf);
            }

            UpdateMarker(instant: true);
        }

        private void Update()
        {
            // Phím tắt M để bật/tắt nhanh qua New Input System hoặc Legacy Input
            if (UnityEngine.EventSystems.EventSystem.current != null)
            {
                var sel = UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject;
                if (sel != null && (sel.GetComponent<InputField>() != null || sel.GetComponent<TMPro.TMP_InputField>() != null))
                {
                    // Đang focus text input, không xử lý phím tắt M
                }
                else
                {
                    CheckMKeyInput();
                }
            }
            else
            {
                CheckMKeyInput();
            }

            // ── FPS Opt: Chỉ tìm player tối đa 1 lần/giây thay vì mỗi frame ──
            // Infected prefab không có PlayerController → dùng _cachedPlayerState
            bool needsFind = _cachedPlayerState == null
                && (owner == null || (owner.Object != null && owner.Object.IsValid && !owner.HasInputAuthority));
            if (needsFind)
            {
                _findPlayerTimer -= Time.deltaTime;
                if (_findPlayerTimer <= 0f)
                {
                    _findPlayerTimer = FindPlayerInterval;
                    FindLocalPlayer();
                }
            }
        }

        private void CheckMKeyInput()
        {
            bool mPressed = false;
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.mKey.wasPressedThisFrame)
            {
                mPressed = true;
            }
            else
            {
                try
                {
                    if (Input.GetKeyDown(KeyCode.M))
                    {
                        mPressed = true;
                    }
                }
                catch
                {
                    // Tránh lỗi nếu New Input System vô hiệu hóa Legacy Input
                }
            }

            if (mPressed)
            {
                ToggleVisibility();
            }
        }

        private void LateUpdate()
        {
            // Nếu mapPanel đang ẩn thì không cần cập nhật marker
            if (mapPanel != null && !mapPanel.activeSelf) return;

            // Infected: owner có thể null nhưng đã bind qua _cachedPlayerState
            if (marker != null && (owner != null || _cachedPlayerState != null))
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
            if (UnityEditor.BuildPipeline.isBuildingPlayer || Application.isPlaying) return;
            if (UnityEditor.PrefabUtility.IsPartOfPrefabAsset(this)) return;
            ValidateAndFixWorldBounds();
            FindExistingReferencesIfNull();
            ApplyMapSize();
            SetupMarkerVisual();
        }

        private void FindExistingReferencesIfNull()
        {
            Transform root = transform;

            if (mapPanel == null)
            {
                Transform panelTr = root.Find("MiniMapPanel");
                if (panelTr != null) mapPanel = panelTr.gameObject;
            }
            if (mapPanel != null)
            {
                if (mapRawImage == null)
                {
                    mapRawImage = mapPanel.GetComponentInChildren<RawImage>(true);
                }

                if (mapRawImage != null)
                {
                    if (mapRect == null) mapRect = mapRawImage.rectTransform;
                }
                else if (mapImage == null)
                {
                    Transform mapTr = mapPanel.transform.Find("MapImage");
                    if (mapTr == null) mapTr = mapPanel.transform.Find("Map 1");
                    if (mapTr != null)
                    {
                        mapImage = mapTr.GetComponent<Image>();
                        if (mapRect == null) mapRect = mapTr.GetComponent<RectTransform>();
                    }
                }

                if (marker == null)
                {
                    Transform mapImgTr = mapRect != null ? mapRect.transform : (mapImage != null ? mapImage.transform : null);
                    Transform markerTr = mapPanel.transform.Find("PlayerMarker");
                    if (markerTr == null && mapImgTr != null) markerTr = mapImgTr.Find("PlayerMarker");
                    if (markerTr != null) marker = markerTr.GetComponent<RectTransform>();
                }
            }
            if (mapImage != null && mapRect == null)
            {
                mapRect = mapImage.GetComponent<RectTransform>();
            }

            if (miniMapCanvas == null)
            {
                GetMiniMapCanvas();
            }
        }

        [ContextMenu("Căn Chỉnh Kích Thước & Marker Ngay")]
        public void RefreshMinimapInEditor()
        {
            ValidateAndFixWorldBounds();
            SetupUIReferences();
            ApplyMapSize();
            SetupMarkerVisual();
        }

        [ContextMenu("Tự Động Đo Đạc & Cập Nhật Tọa Độ Map (World Bounds)")]
        public void AutoCalibrateBoundsInEditor()
        {
            ValidateAndFixWorldBounds();
            ApplyMapSize();
            SetupMarkerVisual();
            Debug.Log($"[MiniMap] Đã hiệu chỉnh world bounds: Min={worldMin}, Max={worldMax}");
        }

        [ContextMenu("Lấy Kích Thước Hiện Tại Của MapImage")]
        public void SyncSizeFromMapImage()
        {
            if (mapImage == null && mapPanel != null)
            {
                Transform mapTr = mapPanel.transform.Find("MapImage");
                if (mapTr == null) mapTr = mapPanel.transform.Find("Map 1");
                if (mapTr != null) mapImage = mapTr.GetComponent<Image>();
            }

            if (mapImage != null)
            {
                RectTransform rt = mapImage.GetComponent<RectTransform>();
                if (rt != null && rt.sizeDelta.x >= 50f && rt.sizeDelta.y >= 50f)
                {
                    mapWidth = rt.sizeDelta.x;
                    mapHeight = rt.sizeDelta.y;
                    ApplyMapSize();
                    Debug.Log($"[MiniMap] Đã cập nhật kích thước mapWidth={mapWidth}, mapHeight={mapHeight} từ MapImage RectTransform.");
                }
            }
        }
#endif

        public void BindLocalPlayer(PlayerController player)
        {
            if (player == null) return;
            if (player.Object != null && player.Object.IsValid && !player.HasInputAuthority) return;
            owner = player;
            _cachedPlayerState = player.GetComponent<OUTBREAK.Game.PlayerState>();
            // _worldBoundsValidated = false; // reset để ValidateAndFixWorldBounds chạy lại 1 lần
            ValidateAndFixWorldBounds();
            // _worldBoundsValidated = true;
            UpdateMarker(instant: true);
        }

        private void FindLocalPlayer()
        {
            var players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            foreach (var p in players)
            {
                if (p != null)
                {
                    if (p.Object != null && p.Object.IsValid)
                    {
                        if (p.HasInputAuthority)
                        {
                            BindLocalPlayer(p);
                            break;
                        }
                    }
                    else
                    {
                        BindLocalPlayer(p);
                        break;
                    }
                }
            }
            
            // Fallback: Tìm InfectedController cho Role Infected
            if (owner == null)
            {
                var infectedPlayers = FindObjectsByType<Outbreak.Infected.InfectedController>(FindObjectsSortMode.None);
                foreach (var inf in infectedPlayers)
                {
                    if (inf != null && inf.Object != null && inf.Object.IsValid && inf.HasInputAuthority)
                    {
                        // Bind transform của Infected player
                        owner = inf.GetComponent<PlayerController>(); // null nhưng giữ logic
                        _cachedPlayerState = inf.GetComponent<OUTBREAK.Game.PlayerState>();
                        
                        // Sử dụng transform trực tiếp từ InfectedController
                        if (_cachedPlayerState != null)
                        {
                            ValidateAndFixWorldBounds();
                            UpdateMarker(instant: true);
                            Debug.Log($"[LocalPlayerMiniMap] Đã bind Infected player: {inf.name}", this);
                        }
                        break;
                    }
                }
            }
        }

        private static bool IsLocalPlayerOrOffline(PlayerController pc)
        {
            if (pc == null) return false;
            if (pc.Object == null || !pc.Object.IsValid) return true;
            return pc.HasInputAuthority;
        }

        private static bool IsInLobbyOrLoginScene()
        {
            string sceneName = SceneManager.GetActiveScene().name;
            return sceneName.Contains("Login") || sceneName.Contains("Lobby");
        }

        private void LoadConfig()
        {
            if (config == null)
            {
                string sceneName = SceneManager.GetActiveScene().name;
                if (sceneName.Contains("Map2") || sceneName.Contains("Bio"))
                {
                    config = Resources.Load<MinimapMapConfig>("Minimap/Map2MinimapConfig");
                }
                else
                {
                    config = Resources.Load<MinimapMapConfig>(Map1ConfigPath);
                }
            }

            if (config != null)
            {
                // Chỉ ghi đè world bounds từ config nếu tùy chọn useInspectorWorldBounds bị tắt
                if (!useInspectorWorldBounds && config.worldMax != Vector2.zero && config.worldMax != config.worldMin)
                {
                    worldMin = config.worldMin;
                    worldMax = config.worldMax;
                }
            }

            ValidateAndFixWorldBounds();
        }

        /// <summary>
        /// Tự động xác định và hiệu chỉnh tọa độ thế giới (world bounds) chính xác theo Scene hoặc vật thể trong map.
        /// Map 1 (Sacred Quarantine Hospital): Rộng 200m x Dài 200m (từ x=0..200, z=0..200).
        /// Map 2 (Bio Research Complex): Rộng 160m x Dài 160m (từ x=0..160, z=0..160).
        /// </summary>
        public void ValidateAndFixWorldBounds()
        {
            // 1. Tự động đo đạc theo các bức tường rào biên Boundary_Perimeter_Walls trong Scene nếu có
            var westWall = GameObject.Find("Bound_West");
            var eastWall = GameObject.Find("Bound_East");
            var southWall = GameObject.Find("Bound_South") ?? GameObject.Find("Bound_South_L");
            var northWall = GameObject.Find("Bound_North") ?? GameObject.Find("Bound_North_L");

            if (westWall != null && eastWall != null && southWall != null && northWall != null)
            {
                float minX = westWall.transform.position.x;
                float maxX = eastWall.transform.position.x;
                float minZ = southWall.transform.position.z;
                float maxZ = northWall.transform.position.z;

                if (maxX > minX && maxZ > minZ)
                {
                    worldMin = new Vector2(minX, minZ);
                    worldMax = new Vector2(maxX, maxZ);
                    return;
                }
            }

            // 2. Xác định theo tên Scene
            string sceneName = SceneManager.GetActiveScene().name;
            if (sceneName.Contains("Map2") || sceneName.Contains("Bio"))
            {
                worldMin = new Vector2(0f, 0f);
                worldMax = new Vector2(160f, 160f);
            }
            else
            {
                // Map 1 Medical Facility luôn là 200m x 200m
                worldMin = new Vector2(0f, 0f);
                worldMax = new Vector2(200f, 200f);
            }
        }

        /// <summary>
        /// Điều chỉnh kích cỡ của Map Image và cập nhật khung nền MiniMapPanel.
        /// </summary>
        public void ApplyMapSize()
        {
            if (mapRect == null && mapRawImage != null)
            {
                mapRect = mapRawImage.rectTransform;
            }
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

            // Đảm bảo marker luôn ở chính giữa (0, 0)
            if (marker != null)
            {
                if (mapRect != null && marker.parent != mapRect)
                {
                    marker.SetParent(mapRect, false);
                }

                marker.anchorMin = new Vector2(0.5f, 0.5f);
                marker.anchorMax = new Vector2(0.5f, 0.5f);
                marker.pivot = new Vector2(0.5f, 0.5f);
                marker.anchoredPosition = Vector2.zero;
                marker.sizeDelta = Vector2.one * markerSize;
                marker.localScale = Vector3.one;
                marker.localEulerAngles = new Vector3(0f, 0f, rotationOffset);
            }
        }

        private void SetupUIReferences()
        {
            Transform root = isSceneCanvasInstance ? transform : null;

            if (root == null && !isSceneCanvasInstance)
            {
                Canvas existingCanvas = FindFirstObjectByType<Canvas>();
                if (existingCanvas != null)
                {
                    root = existingCanvas.transform;
                }
            }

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
                Debug.LogError("[MiniMap] Không tìm thấy MiniMapPanel đã tạo thủ công trong Hierarchy. Không tạo Canvas bằng code.", this);
                return;
            }

            if (mapPanel == null && root != null)
            {
                mapPanel = CreateImage("MiniMapPanel", root, new Color(0.015f, 0.035f, 0.055f, 0.96f));
            }

            if (mapPanel == null) return;

            Sprite sprite = config != null ? config.mapSprite : null;

            // 2. Tìm hoặc tạo Map Image (Map 1)
            // Hỗ trợ cả Image (Sprite) và RawImage (RenderTexture) - Giữ nguyên RawImage không thay đổi
            Transform existingMapTr = null;
            if (mapRawImage == null)
            {
                mapRawImage = mapPanel.GetComponentInChildren<RawImage>(true);
            }

            if (mapRawImage != null)
            {
                existingMapTr = mapRawImage.transform;
                mapRect = mapRawImage.rectTransform;
            }
            else
            {
                if (mapImage == null)
                {
                    Transform mapTr = mapPanel.transform.Find("MapImage");
                    if (mapTr == null) mapTr = mapPanel.transform.Find("Map 1");
                    if (mapTr != null)
                    {
                        mapImage = mapTr.GetComponent<Image>();
                        existingMapTr = mapTr;
                    }
                }
                else
                {
                    existingMapTr = mapImage.transform;
                }

                if (mapImage == null && existingMapTr != null)
                {
                    mapRect = existingMapTr.GetComponent<RectTransform>();
                }
                else if (mapImage == null)
                {
                    GameObject mapObj = CreateImage("Map 1", mapPanel.transform, Color.white);
                    mapImage = mapObj.GetComponent<Image>();
                    mapRect = mapObj.GetComponent<RectTransform>();
                    existingMapTr = mapObj.transform;
                }
                else
                {
                    mapRect = mapImage.GetComponent<RectTransform>();
                    existingMapTr = mapImage.transform;
                }

                if (mapImage != null && mapImage.sprite == null && sprite != null)
                {
                    mapImage.sprite = sprite;
                }
            }

            // Áp dụng kích cỡ Map Image
            ApplyMapSize();

            // 3. Tìm hoặc tạo Marker (Mũi tên người chơi chính)
            Transform mapImageTransform = mapRect != null ? mapRect.transform : (existingMapTr ?? (mapPanel != null ? mapPanel.transform : null));
            if (marker == null)
            {
                if (mapImageTransform != null)
                {
                    Transform markerTr = mapImageTransform.Find("PlayerMarker");
                    if (markerTr == null) markerTr = mapImageTransform.Find("LocalPlayerMarker");
                    if (markerTr != null) marker = markerTr.GetComponent<RectTransform>();
                }
                if (marker == null && mapPanel != null)
                {
                    Transform markerTr = mapPanel.transform.Find("PlayerMarker");
                    if (markerTr == null) markerTr = mapPanel.transform.Find("LocalPlayerMarker");
                    if (markerTr != null) marker = markerTr.GetComponent<RectTransform>();
                }
            }

            if (marker == null && mapImageTransform != null)
            {
                GameObject markerObj = new GameObject("PlayerMarker", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                markerObj.transform.SetParent(mapImageTransform, false);
                marker = markerObj.GetComponent<RectTransform>();
            }

            if (marker != null)
            {
                // PlayerMarker phải là con trực tiếp của mapRect để đứng chính giữa bản đồ
                if (mapRect != null && marker.parent != mapRect)
                {
                    marker.SetParent(mapRect, false);
                }

                // Cố định marker đứng chính giữa MapImage (anchor + pivot đều = 0.5, anchoredPosition = Vector2.zero)
                marker.anchorMin = new Vector2(0.5f, 0.5f);
                marker.anchorMax = new Vector2(0.5f, 0.5f);
                marker.pivot = new Vector2(0.5f, 0.5f);
                marker.anchoredPosition = Vector2.zero;
                marker.sizeDelta = Vector2.one * markerSize;
                marker.localScale = Vector3.one;
                marker.localEulerAngles = new Vector3(0f, 0f, rotationOffset);

                // Dọn dẹp script vẽ tự do cũ nếu còn sót lại, khôi phục Image chuẩn
                var legacyGraphic = marker.GetComponent<MinimapMarkerGraphic>();
                if (legacyGraphic != null)
                {
                    SafeDestroy(legacyGraphic);
                }

                // Luôn giữ và sử dụng Image chuẩn của Unity UI
                markerImage = marker.GetComponent<Image>();
                if (markerImage == null)
                {
                    markerImage = marker.gameObject.AddComponent<Image>();
                }
                markerGraphic = markerImage;

                // Gán Sprite cho Image: ưu tiên markerSprite gán ở Inspector, nếu không có thì giữ ảnh hiện tại
                if (markerSprite != null)
                {
                    markerImage.sprite = markerSprite;
                }
                else if (markerImage.sprite == null)
                {
                    markerImage.sprite = GetOrCreateDefaultArrowSprite();
                }

                markerImage.preserveAspect = true;
                markerImage.raycastTarget = false;

                SetupMarkerVisual();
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

            // 5. Tìm tham chiếu MiniMapCanvas nếu chưa gán
            GetMiniMapCanvas();

            UpdateToggleLabel();
        }

        private void SetupMarkerVisual()
        {
            if (marker == null) return;

            marker.sizeDelta = new Vector2(markerSize, markerSize);

            if (markerImage == null)
            {
                markerImage = marker.GetComponent<Image>();
            }

            if (markerImage != null)
            {
                if (markerSprite != null && markerImage.sprite != markerSprite)
                {
                    markerImage.sprite = markerSprite;
                }
                else if (markerImage.sprite == null)
                {
                    markerImage.sprite = GetOrCreateDefaultArrowSprite();
                }

                markerImage.preserveAspect = true;
                markerImage.raycastTarget = false;
            }

            // Cấu hình viền đen tương phản
            var outline = marker.GetComponent<Outline>();
            if (showMarkerBorder && markerBorderWidth > 0f)
            {
                if (outline == null) outline = marker.gameObject.AddComponent<Outline>();
                outline.effectColor = markerBorderColor;
                outline.effectDistance = new Vector2(markerBorderWidth, -markerBorderWidth);
                outline.enabled = true;
            }
            else if (outline != null)
            {
                outline.enabled = false;
            }

            // Cấu hình chấm tròn tâm người chơi
            Transform dotTr = marker.Find("CenterDot");
            if (showCenterDot && centerDotSize > 0.5f)
            {
                GameObject dotObj;
                if (dotTr == null)
                {
                    dotObj = new GameObject("CenterDot", typeof(RectTransform), typeof(Image));
                    dotObj.transform.SetParent(marker, false);
                    dotTr = dotObj.transform;
                }
                else
                {
                    dotObj = dotTr.gameObject;
                }

                RectTransform dotRect = dotTr.GetComponent<RectTransform>();
                dotRect.anchorMin = dotRect.anchorMax = dotRect.pivot = new Vector2(0.5f, 0.5f);
                dotRect.anchoredPosition = Vector2.zero;
                dotRect.sizeDelta = new Vector2(centerDotSize, centerDotSize);

                Image dotImg = dotObj.GetComponent<Image>();
                dotImg.color = centerDotColor;
                dotImg.raycastTarget = false;
                dotObj.SetActive(true);
            }
            else if (dotTr != null)
            {
                dotTr.gameObject.SetActive(false);
            }
        }


        public void ToggleVisibility()
        {
            if (mapPanel == null)
            {
                SetupUIReferences();
                if (mapPanel == null) return;
            }

            bool nextState = !mapPanel.activeSelf;
            SetVisibility(nextState);
        }

        public void SetVisibility(bool visible)
        {
            if (mapPanel == null)
            {
                SetupUIReferences();
                if (mapPanel == null) return;
            }

            mapPanel.SetActive(visible);

            // Khi mở LocalMiniMapCanvas → ẩn MiniMapCanvas (camera/RenderTexture)
            // Khi đóng LocalMiniMapCanvas → hiện lại MiniMapCanvas
            var mm = GetMiniMapCanvas();
            if (mm != null)
            {
                mm.SetActive(!visible);
            }

            UpdateToggleLabel();

            if (visible && marker != null)
            {
                UpdateMarker(instant: true);
            }
        }

        public GameObject GetMiniMapCanvas()
        {
            if (miniMapCanvas != null) return miniMapCanvas;

            // 1. Tìm trong cùng cha (ví dụ Canvas cha chứa cả LocalMiniMapCanvas và MiniMapCanvas)
            if (transform.parent != null)
            {
                Transform t = transform.parent.Find("MiniMapCanvas");
                if (t != null)
                {
                    miniMapCanvas = t.gameObject;
                    return miniMapCanvas;
                }
            }

            // 2. Tìm trong Scene hiện tại (bao gồm cả Inactive objects)
            var scene = gameObject.scene;
            if (scene.isLoaded)
            {
                var roots = scene.GetRootGameObjects();
                foreach (var root in roots)
                {
                    if (root.name == "MiniMapCanvas")
                    {
                        miniMapCanvas = root;
                        return miniMapCanvas;
                    }
                    var match = FindChildRecursive(root.transform, "MiniMapCanvas");
                    if (match != null)
                    {
                        miniMapCanvas = match.gameObject;
                        return miniMapCanvas;
                    }
                }
            }

            // 3. Fallback: tìm qua Resources.FindObjectsOfTypeAll
            var allTransforms = Resources.FindObjectsOfTypeAll<Transform>();
            foreach (var t in allTransforms)
            {
                if (t.gameObject.scene == gameObject.scene && t.gameObject.name == "MiniMapCanvas")
                {
                    miniMapCanvas = t.gameObject;
                    return miniMapCanvas;
                }
            }

            return null;
        }

        private static Transform FindChildRecursive(Transform parent, string targetName)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child.name == targetName) return child;
                Transform found = FindChildRecursive(child, targetName);
                if (found != null) return found;
            }
            return null;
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
            // Hỗ trợ cả PlayerController và InfectedController
            Transform playerTransform = null;

            if (owner != null)
            {
                playerTransform = owner.transform;
            }
            else if (_cachedPlayerState != null)
            {
                playerTransform = _cachedPlayerState.transform;
            }

            if (marker == null) return;

            // PlayerMarker luôn đứng chính giữa MapImage (không dịch chuyển vị trí theo tọa độ thế giới)
            if (mapRect != null && marker.parent != mapRect)
            {
                marker.SetParent(mapRect, false);
            }

            marker.anchorMin = new Vector2(0.5f, 0.5f);
            marker.anchorMax = new Vector2(0.5f, 0.5f);
            marker.pivot = new Vector2(0.5f, 0.5f);
            marker.anchoredPosition = Vector2.zero;

            // Marker đứng im cố định (không xoay theo hướng người chơi)
            if (rotateMarkerWithPlayer && playerTransform != null)
            {
                float targetAngle = -playerTransform.eulerAngles.y + rotationOffset;
                marker.localEulerAngles = new Vector3(0f, 0f, targetAngle);
            }
            else
            {
                marker.localEulerAngles = new Vector3(0f, 0f, rotationOffset);
            }

            // Cập nhật màu sắc hiển thị
            if (markerImage != null)
            {
                if (tintMarkerByRole)
                {
                    markerImage.color = GetMarkerColor();
                }
                else
                {
                    markerImage.color = markerColor;
                }
            }
        }

        public Color GetMarkerColor()
        {
            // Infected không có PlayerController → owner null, dùng _cachedPlayerState
            OUTBREAK.Game.PlayerState state = _cachedPlayerState != null
                ? _cachedPlayerState
                : (owner != null ? owner.GetComponent<OUTBREAK.Game.PlayerState>() : null);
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

        private static void SafeDestroy(Object obj)
        {
            if (obj == null) return;
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                DestroyImmediate(obj);
                return;
            }
#endif
            Destroy(obj);
        }

        private static Sprite GetOrCreateDefaultArrowSprite()
        {
            if (_defaultGeneratedArrowSprite != null) return _defaultGeneratedArrowSprite;

            int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color transparent = new Color(0f, 0f, 0f, 0f);
            Color arrowFill = Color.white;
            Color arrowBorder = new Color(0.1f, 0.1f, 0.1f, 0.95f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - size * 0.5f) / (size * 0.5f);
                    float ny = (y - size * 0.5f) / (size * 0.5f);

                    bool inside = IsPointInArrow(nx, ny, 1f);
                    bool insideBorder = IsPointInArrow(nx, ny, 1.18f);

                    if (inside)
                    {
                        tex.SetPixel(x, y, arrowFill);
                    }
                    else if (insideBorder)
                    {
                        tex.SetPixel(x, y, arrowBorder);
                    }
                    else
                    {
                        tex.SetPixel(x, y, transparent);
                    }
                }
            }
            tex.Apply();
            _defaultGeneratedArrowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _defaultGeneratedArrowSprite;
        }

        private static bool IsPointInArrow(float x, float y, float scale)
        {
            x /= scale;
            y /= scale;

            // Đỉnh mũi tên hướng lên trên (+Y)
            if (y >= -0.1f && y <= 0.85f)
            {
                float t = (0.85f - y) / 0.95f;
                float halfWidth = t * 0.72f;
                if (Mathf.Abs(x) <= halfWidth) return true;
            }
            // Thân mũi tên
            if (y >= -0.8f && y < -0.1f)
            {
                if (Mathf.Abs(x) <= 0.28f) return true;
            }
            return false;
        }
    }

    /// <summary>
    /// Giữ lại lớp này để bảo đảm tính tương thích nếu có tham chiếu cũ.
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
        }
    }
}
