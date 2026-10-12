using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using OUTBREAK.Game;
using Outbreak.Interaction;
using Outbreak.Interaction.Implementations;

namespace OUTBREAK.UI
{
    /// <summary>
    /// Hệ thống Radar quét vật phẩm mang phong cách Dragon Radar.
    /// Tính toán vị trí của Item trên World và vẽ dấu chấm tương ứng lên lưới 2D Canvas.
    /// Cho phép lọc quét danh sách item chỉ định qua targetItemIdFilters.
    /// </summary>
    public class ItemRadarScanner : MonoBehaviour
    {
        public static ItemRadarScanner Instance { get; private set; }

        [Header("References")]
        [Tooltip("Transform của Local Player (Để trống tự tìm)")]
        public Transform player;

        [Tooltip("UI Image của vòng tròn Radar (dùng để đo kích thước vẽ dấu chấm)")]
        public RectTransform radarBackground;

        [Tooltip("Nơi chứa các dấu chấm sinh ra (thường là con của RadarBackground)")]
        public RectTransform dotContainer;

        [Tooltip("Prefab của dấu chấm (vd: 1 cái Image hình tròn màu vàng)")]
        public GameObject dotPrefab;

        [Tooltip("UI Image của tia quét (vạch sáng xoay vòng quanh Radar)")]
        public RectTransform sweepArm;

        [Header("Radar Settings")]
        [Tooltip("Bán kính quét ngoài đời thực (mét). Đồ nằm ngoài bán kính này sẽ bị loại.")]
        public float radarWorldRadius = 50f;

        [Tooltip("Bản đồ Radar có xoay theo hướng người chơi nhìn không?")]
        public bool rotateWithPlayer = true;

        [Tooltip("Có giữ dấu chấm ở rìa radar nếu vật phẩm nằm xa hơn bán kính không?")]
        public bool clampToEdge = true;

        [Tooltip("Tốc độ cập nhật (giây). Càng thấp radar càng mượt nhưng tốn CPU.")]
        public float updateInterval = 0.1f;

        [Tooltip("Tốc độ xoay của tia quét (độ/giây)")]
        public float sweepSpeed = -180f;

        [Header("Target Items (Bộ Lọc Chỉ Định)")]
        [Tooltip("Để trống (size = 0) thì quét tất cả đồ. Thêm ID hoặc từ khóa vào danh sách để CHỈ quét những món đó (VD: item_medkit, item_flashlight, walking_stick, key...)")]
        public List<string> targetItemIdFilters = new List<string>();

        // Bộ nhớ đệm tĩnh lưu giữ bộ lọc qua các lần nhặt/cầm lên tay
        private static List<string> _persistedFilters = null;

        private float _radarUiRadius;
        private float _timer;
        private bool _isRadarActive = false;
        private Dictionary<ItemPickupInteractable, GameObject> _activeDots = new Dictionary<ItemPickupInteractable, GameObject>();

        public bool IsActive => _isRadarActive;

        private void Awake()
        {
            Instance = this;

            // Đồng bộ bộ lọc tĩnh:
            // 1. Nếu instance này đã có danh sách thiết lập sẵn -> lưu lại làm bộ nhớ đệm
            if (targetItemIdFilters != null && targetItemIdFilters.Count > 0)
            {
                _persistedFilters = new List<string>(targetItemIdFilters);
            }
            // 2. Nếu instance này sinh ra từ prefab rỗng nhưng trước đó đã có bộ lọc được lưu -> khôi phục lại
            else if (_persistedFilters != null && _persistedFilters.Count > 0)
            {
                targetItemIdFilters = new List<string>(_persistedFilters);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
            ClearAllDots();
        }

        private void Start()
        {
            if (radarBackground != null)
            {
                _radarUiRadius = radarBackground.rect.width / 2f;
                // Nếu được cầm trên tay người chơi, tự động bật sẵn màn hình radar lên
                bool isHeld = GetComponentInParent<Outbreak.Visual.PlayerHeldItemVisual>() != null
                           || GetComponentInParent<PlayerController>() != null;
                SetRadarActive(isHeld);
            }
        }

        public void SetRadarActive(bool active)
        {
            _isRadarActive = active;
            if (radarBackground != null)
            {
                radarBackground.gameObject.SetActive(_isRadarActive);
            }
            if (!_isRadarActive)
            {
                HideAllDots();
            }
        }

        public void ToggleRadar()
        {
            SetRadarActive(!_isRadarActive);
        }


        /// <summary>
        /// Bản dành cho DCA (GDD 6.0 - GĐ 1 Mất điện): Cấu hình Radar quét và ping vị trí Nhiên Liệu (Than).
        /// </summary>
        public void SetupForDCA(bool pingFuelOnly = true)
        {
            if (pingFuelOnly)
            {
                targetItemIdFilters = new List<string> { "item_energy", "than" };
            }
            SetRadarActive(true);
        }

        /// <summary>
        /// Tìm và trả về danh sách vị trí tất cả các thùng Than/Nhiên liệu (item_energy) trên toàn bản đồ.
        /// </summary>
        public int PingFuelPositions(out List<Vector3> fuelPositions)
        {
            fuelPositions = new List<Vector3>();
            var allItems = FindObjectsByType<ItemPickupInteractable>(FindObjectsSortMode.None);
            foreach (var item in allItems)
            {
                if (item == null || !item.gameObject.activeInHierarchy) continue;
                if (MatchItemWithFilter(item, "item_energy") || MatchItemWithFilter(item, "than"))
                {
                    fuelPositions.Add(item.transform.position);
                }
            }
            return fuelPositions.Count;
        }


        private void Update()
        {
            // Cập nhật bộ nhớ đệm nếu danh sách thay đổi trong Inspector lúc runtime
            if (targetItemIdFilters != null && targetItemIdFilters.Count > 0)
            {
                _persistedFilters = targetItemIdFilters;
            }

            if (!_isRadarActive) return;

            // Xoay tia quét (Sweep Arm)
            if (sweepArm != null)
            {
                sweepArm.Rotate(0, 0, sweepSpeed * Time.deltaTime);
            }

            _timer += Time.deltaTime;
            if (_timer >= updateInterval)
            {
                _timer = 0f;
                UpdateRadar();
            }
        }

        private void UpdateRadar()
        {
            if (player == null)
            {
                FindLocalPlayer();
                if (player == null) return;
            }

            if (radarBackground == null || dotPrefab == null || dotContainer == null) return;

            if (_radarUiRadius <= 0f && radarBackground != null)
            {
                _radarUiRadius = radarBackground.rect.width > 0 ? radarBackground.rect.width / 2f : 50f;
            }

            // Tìm tất cả item đang rơi rớt trên map
            var allItems = FindObjectsByType<ItemPickupInteractable>(FindObjectsSortMode.None);
            
            // Xóa các chấm UI của những item đã bị nhặt mất (hoặc biến mất)
            var keysToRemove = new List<ItemPickupInteractable>();
            foreach (var kvp in _activeDots)
            {
                if (kvp.Key == null || !kvp.Key.gameObject.activeInHierarchy)
                {
                    Destroy(kvp.Value);
                    keysToRemove.Add(kvp.Key);
                }
            }
            foreach (var k in keysToRemove) _activeDots.Remove(k);

            // Duyệt qua từng item để vẽ lên Radar
            foreach (var item in allItems)
            {
                if (item == null || item.gameObject == gameObject)
                    continue;

                // Bỏ qua item đang gắn trên người chơi
                if (player != null && (item.transform.IsChildOf(player) || item.transform == player))
                    continue;

                // Bộ lọc chỉ định (targetItemIdFilters):
                // Nếu danh sách có phần tử -> chỉ quét những item khớp với bộ lọc
                if (targetItemIdFilters != null && targetItemIdFilters.Count > 0)
                {
                    bool isMatch = false;
                    foreach (var filter in targetItemIdFilters)
                    {
                        if (string.IsNullOrEmpty(filter)) continue;
                        if (MatchItemWithFilter(item, filter))
                        {
                            isMatch = true;
                            break;
                        }
                    }

                    if (!isMatch)
                    {
                        if (_activeDots.ContainsKey(item) && _activeDots[item] != null)
                        {
                            _activeDots[item].SetActive(false);
                        }
                        continue;
                    }
                }

                // Tính khoảng cách thực tế (bỏ qua trục Y độ cao)
                Vector3 playerPos = player.position;
                Vector3 itemPos = item.transform.position;
                
                Vector3 offset = itemPos - playerPos;
                offset.y = 0; 

                float distance = offset.magnitude;

                // Nếu đồ vật nằm ngoài tầm quét của Radar
                if (distance > radarWorldRadius)
                {
                    if (!clampToEdge)
                    {
                        // Không ghim vào rìa -> Ẩn dấu chấm đi
                        if (_activeDots.ContainsKey(item))
                        {
                            _activeDots[item].SetActive(false);
                        }
                        continue;
                    }
                    else
                    {
                        // Ghim vào rìa radar (cho người chơi biết hướng đi)
                        offset = offset.normalized * radarWorldRadius;
                    }
                }

                // Quy đổi tọa độ World (X, Z) sang tọa độ UI (X, Y)
                Vector2 uiPos = new Vector2(offset.x, offset.z);

                // Xoay Radar theo góc nhìn người chơi
                if (rotateWithPlayer)
                {
                    float angle = -player.eulerAngles.y * Mathf.Deg2Rad;
                    float s = Mathf.Sin(angle);
                    float c = Mathf.Cos(angle);
                    
                    float rotX = uiPos.x * c - uiPos.y * s;
                    float rotY = uiPos.x * s + uiPos.y * c;
                    uiPos = new Vector2(rotX, rotY);
                }

                // Tỉ lệ khoảng cách thực tế so với kích thước Radar trên Canvas
                float scale = _radarUiRadius / radarWorldRadius;
                Vector2 finalAnchoredPos = uiPos * scale;

                // Hiển thị / Tạo mới dấu chấm
                if (!_activeDots.ContainsKey(item))
                {
                    GameObject newDot = Instantiate(dotPrefab, dotContainer);
                    _activeDots.Add(item, newDot);
                }
                
                GameObject dot = _activeDots[item];
                if (dot != null)
                {
                    dot.SetActive(true);
                    RectTransform dotRect = dot.GetComponent<RectTransform>();
                    if (dotRect != null)
                    {
                        dotRect.anchoredPosition = finalAnchoredPos;
                    }
                }
            }
        }

        private static bool MatchItemWithFilter(ItemPickupInteractable item, string filter)
        {
            if (item == null || string.IsNullOrEmpty(filter)) return false;
            filter = filter.Trim().ToLowerInvariant();

            string id = (item.ItemId ?? "").ToLowerInvariant();
            string netId = (item.NetworkItemId.ToString() ?? "").ToLowerInvariant();
            string name = (item.ItemName ?? "").ToLowerInvariant();
            string goName = (item.gameObject != null ? item.gameObject.name : "").ToLowerInvariant();

            return id == filter || id.Contains(filter)
                || netId == filter || netId.Contains(filter)
                || name == filter || name.Contains(filter)
                || goName == filter || goName.Contains(filter);
        }

        private void HideAllDots()
        {
            if (_activeDots == null) return;
            foreach (var dot in _activeDots.Values)
            {
                if (dot != null) dot.SetActive(false);
            }
        }

        private void ClearAllDots()
        {
            if (_activeDots == null) return;
            foreach (var dot in _activeDots.Values)
            {
                if (dot != null) Destroy(dot);
            }
            _activeDots.Clear();
        }

        private void FindLocalPlayer()
        {
            var parentController = GetComponentInParent<PlayerController>();
            if (parentController != null)
            {
                player = parentController.transform;
                return;
            }

            var localPlayerState = PlayerState.FindLocalPlayer();
            if (localPlayerState != null)
            {
                player = localPlayerState.transform;
                return;
            }

            var controllers = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            foreach (var pc in controllers)
            {
                // Chọn player của chính máy tính này (Local)
                if (pc.HasInputAuthority || controllers.Length == 1)
                {
                    player = pc.transform;
                    break;
                }
            }
        }
    }
}
