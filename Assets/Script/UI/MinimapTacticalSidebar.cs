using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Outbreak.Minimap;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Outbreak.UI
{
    /// <summary>
    /// Sidebar danh sách 18 phòng và chú giải (Map Legend).
    /// THIẾT KẾ CLEAN & TỐI ƯU HIỆU NĂNG:
    /// - Không chạy vòng lặp Update() tìm kiếm slot hay so sánh chuỗi mỗi frame.
    /// - Không gọi FindObjectsByType hay GetComponent trong gameplay.
    /// - Chỉ cập nhật khi nhận event tĩnh OnPlayerRoomChanged từ MinimapRoomSlot (hoặc gọi thủ công SetRoomActive).
    /// - Toàn bộ UI và references được dựng sẵn (bake) thủ công hoặc 1-click trong Editor.
    /// </summary>
    [DisallowMultipleComponent]
    public class MinimapTacticalSidebar : MonoBehaviour
    {
        [System.Serializable]
        public class RoomDefinition
        {
            public string roomId;
            public string displayName;
        }

        [System.Serializable]
        public class SidebarItemSerialized
        {
            public string roomId;
            public GameObject rootObj;
            public Image backgroundBox;
            public GameObject highlightBorder;
            public TextMeshProUGUI numberText;
            public TextMeshProUGUI nameText;
            public GameObject currentTag;

            public void SetActiveState(bool isActive, Color activeBg, Color normalBg, Color activeTxt, Color normalTxt, Color cyan)
            {
                if (highlightBorder != null) highlightBorder.SetActive(isActive);
                if (backgroundBox != null) backgroundBox.color = isActive ? activeBg : normalBg;
                if (nameText != null)
                {
                    nameText.color = isActive ? activeTxt : normalTxt;
                    nameText.fontStyle = isActive ? FontStyles.Bold : FontStyles.Normal;
                }
                if (numberText != null) numberText.color = isActive ? cyan : normalTxt;
                if (currentTag != null) currentTag.SetActive(isActive);
            }
        }

        [Header("Font chữ TMP")]
        [SerializeField] private TMP_FontAsset fontAsset;

        [Header("Cấu hình màu sắc Tactical")]
        [SerializeField] private Color normalTextColor = new Color(0.57f, 0.66f, 0.72f, 1f); // #91A9B8
        [SerializeField] private Color activeTextColor = new Color(0.92f, 0.96f, 0.97f, 1f); // #EAF4F8
        [SerializeField] private Color cyanAccentColor = new Color(0.22f, 0.74f, 0.97f, 1f); // #38BDF8
        [SerializeField] private Color normalBgColor = new Color(0.06f, 0.18f, 0.26f, 0.35f);
        [SerializeField] private Color activeBgColor = new Color(0.05f, 0.58f, 0.53f, 0.35f); // #0D9488

        [Header("Danh sách 17 Item (Bake sẵn trong Inspector)")]
        [SerializeField] private List<SidebarItemSerialized> bakedItemViews = new List<SidebarItemSerialized>();

        // Cache tra cứu nhanh O(1), không tốn chi phí
        private Dictionary<string, SidebarItemSerialized> _itemLookup;
        private string _currentActiveRoomId = null;

        public static readonly RoomDefinition[] DefinedRooms = new RoomDefinition[]
        {
            new RoomDefinition { roomId = "GEN_MAIN", displayName = "Máy Phát Điện Chính" },
            new RoomDefinition { roomId = "GEN_AUX", displayName = "Máy Phát Điện Phụ" },
            new RoomDefinition { roomId = "ARMORY", displayName = "Kho Vũ Khí (Armory)" },
            new RoomDefinition { roomId = "WORKSHOP", displayName = "Xưởng Kỹ Thuật (Workshop)" },
            new RoomDefinition { roomId = "POI_BETA", displayName = "Khu Thử Nghiệm Beta" },
            new RoomDefinition { roomId = "EQUIPMENT", displayName = "Phòng Thiết Bị (Equipment)" },
            new RoomDefinition { roomId = "SECURITY", displayName = "Phòng An Ninh (Security)" },
            new RoomDefinition { roomId = "QUARANTINE", displayName = "Khu Cách Ly (Quarantine)" },
            new RoomDefinition { roomId = "HUB", displayName = "Phòng Trung Tâm (HUB)" },
            new RoomDefinition { roomId = "STORAGE", displayName = "Kho Lưu Trữ (Storage)" },
            new RoomDefinition { roomId = "MAIN_RESEARCH", displayName = "Nghiên Cứu Chính" },
            new RoomDefinition { roomId = "MEDICAL", displayName = "Phòng Y Tế (Medical)" },
            new RoomDefinition { roomId = "POI_ALPHA", displayName = "Khu Thử Nghiệm Alpha" },
            new RoomDefinition { roomId = "SUPPLY", displayName = "Kho Tiếp Tế (Supply)" },
            new RoomDefinition { roomId = "TECHNOLOGY", displayName = "Phòng Kỹ Thuật" },
            new RoomDefinition { roomId = "BIOLOGY", displayName = "Phòng Sinh Học (Biology)" },
            new RoomDefinition { roomId = "SECRET_LAB", displayName = "Phòng Thí Nghiệm Bí Mật" }
        };

        private CanvasGroup _canvasGroup;

        [Header("Tự động đồng bộ ẩn/hiện theo Minimap Controller")]
        [SerializeField] private bool syncWithMinimapOpenState = true;

        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null)
            {
                _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }

            BuildLookupTable();

            // Mặc định ban đầu nếu minimap chưa mở thì ẩn đi
            if (Application.isPlaying && syncWithMinimapOpenState)
            {
                bool isOpen = MinimapController.Instance != null && MinimapController.Instance.IsMapOpen;
                SetVisible(isOpen);
            }
        }

        private void OnEnable()
        {
            BuildLookupTable();
            MinimapRoomSlot.OnPlayerRoomChanged += HandlePlayerRoomChanged;
            MinimapController.OnMapToggleStateChanged += HandleMapToggleStateChanged;

            if (Application.isPlaying && syncWithMinimapOpenState)
            {
                bool isOpen = MinimapController.Instance != null && MinimapController.Instance.IsMapOpen;
                SetVisible(isOpen);
            }
        }

        private void OnDisable()
        {
            MinimapRoomSlot.OnPlayerRoomChanged -= HandlePlayerRoomChanged;
            MinimapController.OnMapToggleStateChanged -= HandleMapToggleStateChanged;
        }

        private void HandleMapToggleStateChanged(bool isOpen)
        {
            if (syncWithMinimapOpenState)
            {
                SetVisible(isOpen);
            }
        }

        public void SetVisible(bool visible)
        {
            if (_canvasGroup == null)
            {
                _canvasGroup = GetComponent<CanvasGroup>();
                if (_canvasGroup == null) _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }

            _canvasGroup.alpha = visible ? 1f : 0f;
            _canvasGroup.interactable = visible;
            _canvasGroup.blocksRaycasts = visible;
        }

        private void BuildLookupTable()
        {
            if (_itemLookup == null)
            {
                _itemLookup = new Dictionary<string, SidebarItemSerialized>();
            }
            _itemLookup.Clear();

            for (int i = 0; i < bakedItemViews.Count; i++)
            {
                var item = bakedItemViews[i];
                if (item != null && !string.IsNullOrEmpty(item.roomId))
                {
                    _itemLookup[item.roomId] = item;
                }
            }
        }

        /// <summary>
        /// Xử lý hướng sự kiện: chỉ gọi khi người chơi bước vào hoặc rời phòng.
        /// Cực kỳ nhẹ, không có bất kỳ vòng lặp polling nào.
        /// </summary>
        private void HandlePlayerRoomChanged(string roomId, bool isPresent)
        {
            if (isPresent)
            {
                SetRoomActive(roomId);
            }
            else if (_currentActiveRoomId == roomId)
            {
                SetRoomActive(null);
            }
        }

        /// <summary>
        /// Đổi trạng thái highlight của 1 phòng trực tiếp O(1).
        /// </summary>
        public void SetRoomActive(string roomId)
        {
            if (_currentActiveRoomId == roomId) return;

            // Tắt phòng cũ
            if (!string.IsNullOrEmpty(_currentActiveRoomId) && _itemLookup != null && _itemLookup.TryGetValue(_currentActiveRoomId, out var oldItem))
            {
                oldItem?.SetActiveState(false, activeBgColor, normalBgColor, activeTextColor, normalTextColor, cyanAccentColor);
            }

            _currentActiveRoomId = roomId;

            // Bật phòng mới
            if (!string.IsNullOrEmpty(_currentActiveRoomId) && _itemLookup != null && _itemLookup.TryGetValue(_currentActiveRoomId, out var newItem))
            {
                newItem?.SetActiveState(true, activeBgColor, normalBgColor, activeTextColor, normalTextColor, cyanAccentColor);
            }
        }

        /// <summary>
        /// Reset toàn bộ danh sách về trạng thái trung tính.
        /// </summary>
        public void ResetAllHighlights()
        {
            _currentActiveRoomId = null;
            for (int i = 0; i < bakedItemViews.Count; i++)
            {
                bakedItemViews[i]?.SetActiveState(false, activeBgColor, normalBgColor, activeTextColor, normalTextColor, cyanAccentColor);
            }
        }

#if UNITY_EDITOR
        /// <summary>
        /// Xây dựng UI tĩnh thủ công trong Scene View (Bake toàn bộ Component & Hierarchy).
        /// </summary>
        public void BuildTacticalUIInEditor()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Undo.DestroyObjectImmediate(transform.GetChild(i).gameObject);
            }
            bakedItemViews.Clear();

            // 1. HEADER
            GameObject headerObj = new GameObject("Header_MapLegend", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(headerObj, "Create Header");
            headerObj.transform.SetParent(transform, false);
            RectTransform headerRt = headerObj.GetComponent<RectTransform>();
            headerRt.anchorMin = new Vector2(0f, 1f);
            headerRt.anchorMax = new Vector2(1f, 1f);
            headerRt.pivot = new Vector2(0f, 1f);
            headerRt.anchoredPosition = new Vector2(12f, -12f);
            headerRt.sizeDelta = new Vector2(-24f, 32f);

            TextMeshProUGUI headerTmp = headerObj.AddComponent<TextMeshProUGUI>();
            if (fontAsset != null) headerTmp.font = fontAsset;
            headerTmp.text = "📍 DANH SÁCH KHU VỰC <color=#38BDF8>/ MAP LEGEND</color>";
            headerTmp.fontSize = 13;
            headerTmp.fontStyle = FontStyles.Bold;
            headerTmp.color = activeTextColor;
            headerTmp.alignment = TextAlignmentOptions.MidlineLeft;
            headerTmp.raycastTarget = false;

            // 2. LIST CONTAINER
            GameObject listContainerObj = new GameObject("Rooms_ScrollList", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(listContainerObj, "Create Rooms List Container");
            listContainerObj.transform.SetParent(transform, false);
            RectTransform listRt = listContainerObj.GetComponent<RectTransform>();
            listRt.anchorMin = new Vector2(0f, 0f);
            listRt.anchorMax = new Vector2(1f, 1f);
            listRt.pivot = new Vector2(0.5f, 0.5f);
            listRt.offsetMin = new Vector2(10f, 120f);
            listRt.offsetMax = new Vector2(-10f, -48f);

            VerticalLayoutGroup vlg = listContainerObj.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 3f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // 3. 18 PHÒNG
            for (int i = 0; i < DefinedRooms.Length; i++)
            {
                var rDef = DefinedRooms[i];
                var itemView = CreateRoomItemInEditor(listContainerObj.transform, i + 1, rDef);
                bakedItemViews.Add(itemView);
            }

            // 4. FOOTER LEGEND
            CreateFooterLegendInEditor(transform);

            EditorUtility.SetDirty(this);
        }

        private SidebarItemSerialized CreateRoomItemInEditor(Transform parent, int index, RoomDefinition rDef)
        {
            GameObject itemObj = new GameObject($"Item_{index:00}_{rDef.roomId}", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(itemObj, "Create Room Item");
            itemObj.transform.SetParent(parent, false);
            RectTransform itemRt = itemObj.GetComponent<RectTransform>();
            itemRt.sizeDelta = new Vector2(0f, 26f);

            Image bgImg = itemObj.AddComponent<Image>();
            bgImg.color = normalBgColor;
            bgImg.raycastTarget = false;

            GameObject borderObj = new GameObject("HighlightBorder", typeof(RectTransform));
            borderObj.transform.SetParent(itemObj.transform, false);
            RectTransform borderRt = borderObj.GetComponent<RectTransform>();
            borderRt.anchorMin = Vector2.zero;
            borderRt.anchorMax = Vector2.one;
            borderRt.sizeDelta = Vector2.zero;
            Outline outline = borderObj.AddComponent<Outline>();
            outline.effectColor = cyanAccentColor;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            borderObj.SetActive(false);

            GameObject numObj = new GameObject("NumberText", typeof(RectTransform));
            numObj.transform.SetParent(itemObj.transform, false);
            RectTransform numRt = numObj.GetComponent<RectTransform>();
            numRt.anchorMin = new Vector2(0f, 0f);
            numRt.anchorMax = new Vector2(0f, 1f);
            numRt.pivot = new Vector2(0f, 0.5f);
            numRt.anchoredPosition = new Vector2(6f, 0f);
            numRt.sizeDelta = new Vector2(26f, 0f);

            TextMeshProUGUI numTmp = numObj.AddComponent<TextMeshProUGUI>();
            if (fontAsset != null) numTmp.font = fontAsset;
            numTmp.text = $"<color=#F59E0B>({index})</color>";
            numTmp.fontSize = 11;
            numTmp.color = cyanAccentColor;
            numTmp.alignment = TextAlignmentOptions.Center;
            numTmp.raycastTarget = false;

            GameObject nameObj = new GameObject("NameText", typeof(RectTransform));
            nameObj.transform.SetParent(itemObj.transform, false);
            RectTransform nameRt = nameObj.GetComponent<RectTransform>();
            nameRt.anchorMin = new Vector2(0f, 0f);
            nameRt.anchorMax = new Vector2(1f, 1f);
            nameRt.offsetMin = new Vector2(34f, 0f);
            nameRt.offsetMax = new Vector2(-68f, 0f);

            TextMeshProUGUI nameTmp = nameObj.AddComponent<TextMeshProUGUI>();
            if (fontAsset != null) nameTmp.font = fontAsset;
            nameTmp.text = rDef.displayName;
            nameTmp.fontSize = 11;
            nameTmp.color = normalTextColor;
            nameTmp.alignment = TextAlignmentOptions.MidlineLeft;
            nameTmp.overflowMode = TextOverflowModes.Ellipsis;
            nameTmp.raycastTarget = false;

            GameObject tagObj = new GameObject("CurrentTag", typeof(RectTransform));
            tagObj.transform.SetParent(itemObj.transform, false);
            RectTransform tagRt = tagObj.GetComponent<RectTransform>();
            tagRt.anchorMin = new Vector2(1f, 0.5f);
            tagRt.anchorMax = new Vector2(1f, 0.5f);
            tagRt.pivot = new Vector2(1f, 0.5f);
            tagRt.anchoredPosition = new Vector2(-6f, 0f);
            tagRt.sizeDelta = new Vector2(64f, 18f);

            Image tagBg = tagObj.AddComponent<Image>();
            tagBg.color = new Color(0.22f, 0.74f, 0.97f, 0.2f);
            tagBg.raycastTarget = false;

            GameObject tagTxtObj = new GameObject("TagText", typeof(RectTransform));
            tagTxtObj.transform.SetParent(tagObj.transform, false);
            RectTransform tagTxtRt = tagTxtObj.GetComponent<RectTransform>();
            tagTxtRt.anchorMin = Vector2.zero;
            tagTxtRt.anchorMax = Vector2.one;
            tagTxtRt.sizeDelta = Vector2.zero;

            TextMeshProUGUI tagTmp = tagTxtObj.AddComponent<TextMeshProUGUI>();
            if (fontAsset != null) tagTmp.font = fontAsset;
            tagTmp.text = "● ĐANG Ở";
            tagTmp.fontSize = 9;
            tagTmp.fontStyle = FontStyles.Bold;
            tagTmp.color = cyanAccentColor;
            tagTmp.alignment = TextAlignmentOptions.Center;
            tagTmp.raycastTarget = false;

            tagObj.SetActive(false);

            return new SidebarItemSerialized
            {
                roomId = rDef.roomId,
                rootObj = itemObj,
                backgroundBox = bgImg,
                highlightBorder = borderObj,
                numberText = numTmp,
                nameText = nameTmp,
                currentTag = tagObj
            };
        }

        private void CreateFooterLegendInEditor(Transform parent)
        {
            GameObject legendBox = new GameObject("Footer_MapLegendBox", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(legendBox, "Create Legend Box");
            legendBox.transform.SetParent(parent, false);
            RectTransform boxRt = legendBox.GetComponent<RectTransform>();
            boxRt.anchorMin = new Vector2(0f, 0f);
            boxRt.anchorMax = new Vector2(1f, 0f);
            boxRt.pivot = new Vector2(0.5f, 0f);
            boxRt.anchoredPosition = new Vector2(0f, 12f);
            boxRt.sizeDelta = new Vector2(-20f, 96f);

            Image boxBg = legendBox.AddComponent<Image>();
            boxBg.color = new Color(0.04f, 0.12f, 0.18f, 0.75f);
            boxBg.raycastTarget = false;

            Outline boxOutline = legendBox.AddComponent<Outline>();
            boxOutline.effectColor = new Color(0.32f, 0.46f, 0.54f, 0.6f);
            boxOutline.effectDistance = new Vector2(1f, -1f);

            GameObject titleObj = new GameObject("LegendTitle", typeof(RectTransform));
            titleObj.transform.SetParent(legendBox.transform, false);
            RectTransform titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0f, 1f);
            titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.pivot = new Vector2(0f, 1f);
            titleRt.anchoredPosition = new Vector2(10f, -6f);
            titleRt.sizeDelta = new Vector2(-20f, 18f);

            TextMeshProUGUI titleTmp = titleObj.AddComponent<TextMeshProUGUI>();
            if (fontAsset != null) titleTmp.font = fontAsset;
            titleTmp.text = "CHÚ GIẢI <color=#38BDF8>[LEGEND]</color>";
            titleTmp.fontSize = 11;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.color = cyanAccentColor;
            titleTmp.alignment = TextAlignmentOptions.MidlineLeft;
            titleTmp.raycastTarget = false;

            GameObject contentObj = new GameObject("LegendContent", typeof(RectTransform));
            contentObj.transform.SetParent(legendBox.transform, false);
            RectTransform contentRt = contentObj.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 0f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.offsetMin = new Vector2(10f, 6f);
            contentRt.offsetMax = new Vector2(-10f, -24f);

            TextMeshProUGUI contentTmp = contentObj.AddComponent<TextMeshProUGUI>();
            if (fontAsset != null) contentTmp.font = fontAsset;
            contentTmp.text = "<color=#38BDF8>● Player:</color> Vị trí người chơi\n" +
                              "<color=#F59E0B>! Objective:</color> Mục tiêu nhiệm vụ\n" +
                              "<color=#EF4444>✖ Danger / Alert:</color> Khu vực cảnh báo";
            contentTmp.fontSize = 10;
            contentTmp.lineSpacing = 15f;
            contentTmp.color = normalTextColor;
            contentTmp.alignment = TextAlignmentOptions.TopLeft;
            contentTmp.raycastTarget = false;
        }
#endif
    }

#if UNITY_EDITOR
    [CustomEditor(typeof(MinimapTacticalSidebar))]
    public class MinimapTacticalSidebarEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            MinimapTacticalSidebar sidebar = (MinimapTacticalSidebar)target;

            GUILayout.Space(12);
            GUI.backgroundColor = new Color(0.22f, 0.74f, 0.97f, 1f);
            if (GUILayout.Button("⚡ Bake Thủ Công Toàn Bộ 18 Phòng Vào Scene (1-Click)", GUILayout.Height(36)))
            {
                sidebar.BuildTacticalUIInEditor();
                EditorUtility.SetDirty(sidebar);
            }
            GUI.backgroundColor = Color.white;
        }
    }
#endif
}
