using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using OUTBREAK.Game;
using Outbreak.Interaction;

namespace OUTBREAK.UI
{
    /// <summary>
    /// Hệ thống Radar quét vật phẩm mang phong cách Dragon Radar.
    /// Tính toán vị trí của Item trên World và vẽ dấu chấm tương ứng lên lưới 2D Canvas.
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

        [Header("Target Items (Bộ Lọc)")]
        [Tooltip("Để trống (size = 0) thì quét tất cả đồ. Thêm ID vào danh sách để chỉ quét những đồ đó (VD: item_keycard, item_medkit)")]
        public List<string> targetItemIdFilters = new List<string>();

        private float _radarUiRadius;
        private float _timer;
        private bool _isRadarActive = false;
        private Dictionary<ItemPickupInteractable, GameObject> _activeDots = new Dictionary<ItemPickupInteractable, GameObject>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            // Mặc định tắt Radar
            if (radarBackground != null)
            {
                radarBackground.gameObject.SetActive(false);
                _radarUiRadius = radarBackground.rect.width / 2f;
            }
        }

        public void ToggleRadar()
        {
            _isRadarActive = !_isRadarActive;
            if (radarBackground != null)
            {
                radarBackground.gameObject.SetActive(_isRadarActive);
            }
        }

        private void Update()
        {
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
                // Bộ lọc: Chỉ quét các đồ nằm trong danh sách
                if (targetItemIdFilters != null && targetItemIdFilters.Count > 0)
                {
                    bool isMatch = false;
                    string itemID = item.NetworkItemId.ToString();
                    foreach (var filter in targetItemIdFilters)
                    {
                        if (itemID == filter || itemID.Contains(filter))
                        {
                            isMatch = true;
                            break;
                        }
                    }
                    if (!isMatch) continue; // Bỏ qua nếu item này không nằm trong danh sách lọc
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
                dot.SetActive(true);
                
                RectTransform dotRect = dot.GetComponent<RectTransform>();
                dotRect.anchoredPosition = finalAnchoredPos;
            }
        }

        private void FindLocalPlayer()
        {
            var controllers = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            foreach (var pc in controllers)
            {
                // Chọn player của chính máy tính này (Local)
                if (pc.HasInputAuthority)
                {
                    player = pc.transform;
                    break;
                }
            }
        }
    }
}
