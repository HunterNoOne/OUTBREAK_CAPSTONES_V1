using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

namespace Outbreak.Minimap
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public class MinimapRoomSlot : MonoBehaviour, IPointerClickHandler
    {
        [Header("Định Danh Phòng")]
        [SerializeField] private string roomId = "Room_01";
        [SerializeField] private string roomName = "New Room";

        [Header("Icon Người Chơi (Tĩnh tại Slot)")]
        [Tooltip("Object icon đại diện người chơi trong phòng")]
        [SerializeField] private GameObject playerMarker;

        [Tooltip("Image của icon người chơi để đổi màu theo nhân vật/vai trò")]
        [SerializeField] private Image playerMarkerImage;

        [Header("Icon Nhiệm Vụ (Chấm than vàng)")]
        [Tooltip("Object đánh dấu điểm nhiệm vụ gắn theo phòng")]
        [SerializeField] private GameObject taskMarker;
        [Tooltip("Text hiển thị dấu ! hoặc số lượng nhiệm vụ song song (!2, !3)")]
        [SerializeField] private TextMeshProUGUI taskMarkerText;

        [Header("Nhãn Tên Phòng (Tùy chọn)")]
        [SerializeField] private TextMeshProUGUI roomLabel;

        [Header("Hiệu Ứng Bật/Tắt")]
        [SerializeField] private CanvasGroup markerCanvasGroup;

        [Header("Pin Visual")]
        [SerializeField] private Color pinnedTaskColor = new Color(0.15f, 1f, 0.85f, 1f);
        [SerializeField, Range(1f, 1.6f)] private float pinnedScaleMultiplier = 1.25f;

        public string RoomId => roomId;
        public string RoomName => roomName;
        public RectTransform RectTransform => (RectTransform)transform;
        public bool HasActiveTask => taskMarker != null && taskMarker.activeSelf;
        public bool IsPlayerPresent { get; private set; }
        public bool IsPinned { get; private set; }

        public static System.Action<string, bool> OnPlayerRoomChanged;

        private static Sprite _circleSprite;
        private Image _taskMarkerImage;
        private Color _defaultTaskImageColor = Color.white;
        private Color _defaultTaskTextColor = new Color(1f, 0.85f, 0.15f, 1f);
        private bool _taskVisualCached;

        private void Awake()
        {
            if (markerCanvasGroup == null && playerMarker != null)
            {
                markerCanvasGroup = playerMarker.GetComponent<CanvasGroup>();
                if (markerCanvasGroup == null)
                {
                    markerCanvasGroup = playerMarker.AddComponent<CanvasGroup>();
                }
            }

            EnsureCircleSprite();

            CacheTaskMarkerVisuals();

            if (playerMarker != null)
            {
                playerMarker.SetActive(false);
            }
            if (taskMarker != null)
            {
                taskMarker.SetActive(false);
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData == null || eventData.button != PointerEventData.InputButton.Left) return;
            if (!HasActiveTask || string.IsNullOrEmpty(roomId)) return;

            MinimapController.Instance?.ToggleRoomTaskPin(roomId);
        }

        public void SetPinned(bool isPinned)
        {
            IsPinned = isPinned;
            CacheTaskMarkerVisuals();
            ApplyPinnedVisual();
        }

        private void CacheTaskMarkerVisuals()
        {
            if (_taskVisualCached || taskMarker == null) return;

            if (taskMarkerText == null)
            {
                taskMarkerText = taskMarker.GetComponentInChildren<TextMeshProUGUI>(true);
            }

            _taskMarkerImage = taskMarker.GetComponent<Image>();
            if (_taskMarkerImage == null)
            {
                _taskMarkerImage = taskMarker.GetComponentInChildren<Image>(true);
            }

            if (_taskMarkerImage != null)
            {
                _defaultTaskImageColor = _taskMarkerImage.color;
            }

            if (taskMarkerText != null)
            {
                _defaultTaskTextColor = taskMarkerText.color;
            }

            _taskVisualCached = true;
        }

        private void ApplyPinnedVisual()
        {
            if (_taskMarkerImage != null)
            {
                _taskMarkerImage.color = IsPinned ? pinnedTaskColor : _defaultTaskImageColor;
            }

            if (taskMarkerText != null)
            {
                taskMarkerText.color = IsPinned ? pinnedTaskColor : _defaultTaskTextColor;
            }
        }

        private void EnsureCircleSprite()
        {
            if (playerMarkerImage != null && playerMarkerImage.sprite == null)
            {
                playerMarkerImage.sprite = GetOrCreateCircleSprite();
            }
        }

        /// <summary>
        /// Bật hoặc tắt icon hiển thị người chơi tại phòng này.
        /// </summary>
        public void SetPlayerPresent(bool isPresent, Color markerColor)
        {
            if (IsPlayerPresent != isPresent)
            {
                IsPlayerPresent = isPresent;
                OnPlayerRoomChanged?.Invoke(roomId, isPresent);
            }

            if (playerMarker == null) return;

            EnsureCircleSprite();

            if (playerMarkerImage != null)
            {
                playerMarkerImage.color = markerColor;
            }

            if (markerCanvasGroup != null)
            {
                markerCanvasGroup.alpha = isPresent ? 1f : 0f;
            }

            playerMarker.SetActive(isPresent);
            if (!isPresent)
            {
                playerMarker.transform.localScale = Vector3.one;
            }
        }

        private void Update()
        {
            if (IsPlayerPresent && playerMarker != null && playerMarker.activeSelf)
            {
                // Hiệu ứng thở nhẹ (breathing pulse) giúp vị trí người chơi nổi bật rõ ràng trên bản đồ
                float s = 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 5f);
                playerMarker.transform.localScale = new Vector3(s, s, 1f);
            }

            if (taskMarker != null && taskMarker.activeSelf)
            {
                float baseScale = IsPinned ? pinnedScaleMultiplier : 1f;
                float ts = baseScale * (1f + 0.1f * Mathf.Sin(Time.unscaledTime * 6f + 1.2f));
                taskMarker.transform.localScale = new Vector3(ts, ts, 1f);
            }
        }

        public void SetTaskActive(bool active, int count = 1)
        {
            if (taskMarker != null)
            {
                taskMarker.SetActive(active);
                if (!active)
                {
                    IsPinned = false;
                    ApplyPinnedVisual();
                    taskMarker.transform.localScale = Vector3.one;
                }
                else
                {
                    CacheTaskMarkerVisuals();
                    if (taskMarkerText != null)
                    {
                        taskMarkerText.text = count > 1 ? $"!{count}" : "!";
                    }
                    ApplyPinnedVisual();
                }
            }
        }

        public void Configure(string id, string name, GameObject markerObj, Image markerImg, GameObject taskObj, TextMeshProUGUI label)
        {
            roomId = id;
            roomName = name;
            playerMarker = markerObj;
            playerMarkerImage = markerImg;
            taskMarker = taskObj;
            roomLabel = label;

            if (taskMarker != null)
            {
                taskMarkerText = taskMarker.GetComponentInChildren<TextMeshProUGUI>(true);
            }

            EnsureCircleSprite();

            if (roomLabel != null)
            {
                roomLabel.text = name;
            }
        }

        public static Sprite GetOrCreateCircleSprite()
        {
            if (_circleSprite != null) return _circleSprite;

            int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color transparent = new Color(0f, 0f, 0f, 0f);

            float center = (size - 1) * 0.5f;
            float radius = size * 0.46f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    if (dist <= radius - 1f)
                    {
                        tex.SetPixel(x, y, Color.white);
                    }
                    else if (dist <= radius)
                    {
                        float alpha = 1f - (dist - (radius - 1f));
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                    else
                    {
                        tex.SetPixel(x, y, transparent);
                    }
                }
            }
            tex.Apply();
            _circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _circleSprite;
        }
    }
}
