#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;
using Outbreak.UI;

namespace Outbreak.EditorTools
{
    /// <summary>
    /// Công cụ dựng sẵn Prefab và thiết lập UI Tương Tác Vật Phẩm (Item Interaction UI) trong Unity Editor:
    /// 1. ToastItemNotification (Thông báo nổi khi dùng item)
    /// 2. StatusBuffHUD (Dải icon buff + radial cooldown đếm ngược dưới thanh Thể Lực)
    /// 3. ItemTooltip (Bảng chi tiết thông số Dark Glassmorphism khi hover ô đồ)
    /// Đảm bảo chuẩn mỹ thuật Dark Glassmorphism Sci-Fi (#0B0F19, Cyan Neon #00F5FF, TMP SVN-Avo).
    /// </summary>
    public static class UIItemInteractionBuilderEditor
    {
        private const string FONT_PATH = "Assets/Fonts/SVN-Avo_Bold_SDF.asset";
        private const string SPR_PANEL_GLASS = "Assets/Resources/UI/spr_panel_glass_neon.png";
        private const string SPR_PANEL_SLOT = "Assets/Resources/UI/spr_panel_slot_cyan.png";

        private static readonly Color ColorDarkBg = new Color(11f / 255f, 15f / 255f, 25f / 255f, 0.88f); // #0B0F19 E0
        private static readonly Color ColorNeonCyan = new Color(0f / 255f, 245f / 255f, 255f / 255f, 1f); // #00F5FF
        private static readonly Color ColorTextMuted = new Color(148f / 255f, 163f / 255f, 184f / 255f, 1f); // #94A3B8

        [MenuItem("Outbreak/UI/1. Build Item Interaction Prefabs")]
        public static void BuildAllPrefabs()
        {
            BuildToastPrefab();
            BuildStatusBuffHUDPrefab();
            BuildItemTooltipPrefab();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("<color=#00F5FF>[UI Setup] Đã tạo thành công 3 Prefab UI: Toast, Buff Timer và Tooltip!</color>");
        }

        [MenuItem("Outbreak/UI/2. Attach UI to HUD and Inventory Prefabs")]
        public static void AttachToExistingPrefabs()
        {
            AttachToPlayerHUDCanvas();
            AttachToInventoryCanvas();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("<color=#00F5FF>[UI Setup] Đã gắn thành công các thành phần UI vào PlayerHUDCanvas và Canvas_Inventory_HUD!</color>");
        }

        [MenuItem("Outbreak/UI/3. Run Complete Setup (Prefabs + Attach)")]
        public static void RunCompleteSetup()
        {
            BuildAllPrefabs();
            AttachToExistingPrefabs();
        }

        // ────────────────────────────── 1. TOAST ITEM NOTIFICATION PREFAB ──────────────────────────────

        public static GameObject BuildToastPrefab()
        {
            string prefabPath = "Assets/Resources/UI/ToastItemNotification.prefab";

            GameObject root = new GameObject("ToastItemNotification", typeof(RectTransform), typeof(CanvasGroup), typeof(ItemUseToastUI));
            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.sizeDelta = new Vector2(380f, 48f);
            rootRect.anchorMin = new Vector2(0.5f, 0f);
            rootRect.anchorMax = new Vector2(0.5f, 0f);
            rootRect.pivot = new Vector2(0.5f, 0f);
            rootRect.anchoredPosition = new Vector2(0f, 180f);

            CanvasGroup cg = root.GetComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.blocksRaycasts = false;
            cg.interactable = false;

            // Background
            GameObject bgObj = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgObj.transform.SetParent(root.transform, false);
            RectTransform bgRect = bgObj.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.sizeDelta = Vector2.zero;
            Image bgImg = bgObj.GetComponent<Image>();
            Sprite glassSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_PANEL_GLASS);
            if (glassSprite != null)
            {
                bgImg.sprite = glassSprite;
                bgImg.type = Image.Type.Sliced;
                bgImg.color = Color.white;
            }
            else
            {
                bgImg.color = ColorDarkBg;
            }

            // Icon Image
            GameObject iconObj = new GameObject("Img_Icon", typeof(RectTransform), typeof(Image));
            iconObj.transform.SetParent(root.transform, false);
            RectTransform iconRect = iconObj.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0f, 0.5f);
            iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.anchoredPosition = new Vector2(12f, 0f);
            iconRect.sizeDelta = new Vector2(30f, 30f);
            Image iconImg = iconObj.GetComponent<Image>();
            iconImg.preserveAspect = true;
            iconObj.SetActive(false); // Ẩn mặc định nếu toast chỉ có chữ

            // Text Message
            GameObject txtObj = new GameObject("Txt_Message", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtObj.transform.SetParent(root.transform, false);
            RectTransform txtRect = txtObj.GetComponent<RectTransform>();
            txtRect.anchorMin = Vector2.zero;
            txtRect.anchorMax = Vector2.one;
            txtRect.offsetMin = new Vector2(48f, 0f);
            txtRect.offsetMax = new Vector2(-16f, 0f);

            TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_PATH);
            if (font != null) tmp.font = font;
            tmp.fontSize = 15;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.color = Color.white;
            tmp.text = "Đã sử dụng vật phẩm!";

            // Wire up ItemUseToastUI
            ItemUseToastUI toastUI = root.GetComponent<ItemUseToastUI>();
            SerializedObject so = new SerializedObject(toastUI);
            so.FindProperty("canvasGroup").objectReferenceValue = cg;
            so.FindProperty("iconImage").objectReferenceValue = iconImg;
            so.FindProperty("messageText").objectReferenceValue = tmp;
            so.FindProperty("displayDuration").floatValue = 2.0f;
            so.FindProperty("fadeDuration").floatValue = 0.25f;
            so.ApplyModifiedProperties();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // ────────────────────────────── 2. STATUS BUFF HUD PREFAB ──────────────────────────────

        public static GameObject BuildStatusBuffHUDPrefab()
        {
            string prefabPath = "Assets/UI/Player/Prefabs/StatusBuffHUD.prefab";

            GameObject root = new GameObject("StatusBuffHUD", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(StatusBuffHUD));
            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.sizeDelta = new Vector2(260f, 44f);
            rootRect.anchorMin = new Vector2(0f, 1f);
            rootRect.anchorMax = new Vector2(0f, 1f);
            rootRect.pivot = new Vector2(0f, 1f);
            rootRect.anchoredPosition = new Vector2(32f, -100f);

            HorizontalLayoutGroup hlg = root.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8f;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            hlg.childAlignment = TextAnchor.MiddleLeft;

            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_PATH);
            Sprite slotSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_PANEL_SLOT);
            Sprite glassSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_PANEL_GLASS);

            StatusBuffSlotUI[] slots = new StatusBuffSlotUI[5];
            for (int i = 0; i < 5; i++)
            {
                slots[i] = CreateBuffSlot(root.transform, $"Slot_Buff_{i}", font, slotSprite, glassSprite);
            }

            // Gán dữ liệu cho StatusBuffHUD
            StatusBuffHUD buffHUD = root.GetComponent<StatusBuffHUD>();
            SerializedObject so = new SerializedObject(buffHUD);
            SerializedProperty propSlots = so.FindProperty("buffSlots");
            propSlots.arraySize = 5;
            for (int i = 0; i < 5; i++)
            {
                propSlots.GetArrayElementAtIndex(i).objectReferenceValue = slots[i];
            }

            // Tìm và gắn icon Adrenaline / Gloves mặc định
            Sprite adrIcon = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath("d1a7b003a1b2c3d4e5f6000000000003"));
            Sprite glvIcon = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath("7a8b9c0d1e2f3a4b5c6d7e8f90123404"));
            if (adrIcon != null) so.FindProperty("adrenalineIcon").objectReferenceValue = adrIcon;
            if (glvIcon != null) so.FindProperty("glovesIcon").objectReferenceValue = glvIcon;

            so.ApplyModifiedProperties();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static StatusBuffSlotUI CreateBuffSlot(Transform parent, string name, TMP_FontAsset font, Sprite slotSprite, Sprite glassSprite)
        {
            GameObject slotObj = new GameObject(name, typeof(RectTransform), typeof(StatusBuffSlotUI));
            slotObj.transform.SetParent(parent, false);
            RectTransform slotRect = slotObj.GetComponent<RectTransform>();
            slotRect.sizeDelta = new Vector2(40f, 40f);

            // 1. Slot Background
            GameObject bgObj = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgObj.transform.SetParent(slotObj.transform, false);
            RectTransform bgRect = bgObj.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.sizeDelta = Vector2.zero;
            Image bgImg = bgObj.GetComponent<Image>();
            bgImg.color = ColorDarkBg;

            // 2. Icon Image
            GameObject iconObj = new GameObject("Img_Icon", typeof(RectTransform), typeof(Image));
            iconObj.transform.SetParent(slotObj.transform, false);
            RectTransform iconRect = iconObj.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.sizeDelta = new Vector2(28f, 28f);
            Image iconImg = iconObj.GetComponent<Image>();
            iconImg.preserveAspect = true;

            // 3. Radial Cooldown Overlay (Đổ mờ theo góc đồng hồ)
            GameObject cdObj = new GameObject("CooldownOverlay", typeof(RectTransform), typeof(Image));
            cdObj.transform.SetParent(slotObj.transform, false);
            RectTransform cdRect = cdObj.GetComponent<RectTransform>();
            cdRect.anchorMin = Vector2.zero;
            cdRect.anchorMax = Vector2.one;
            cdRect.sizeDelta = Vector2.zero;
            Image cdImg = cdObj.GetComponent<Image>();
            cdImg.color = new Color(0f, 0f, 0f, 0.65f);
            cdImg.type = Image.Type.Filled;
            cdImg.fillMethod = Image.FillMethod.Radial360;
            cdImg.fillOrigin = (int)Image.Origin360.Top;
            cdImg.fillClockwise = true;
            cdImg.fillAmount = 0f;

            // 4. Border Cyan Neon
            GameObject borderObj = new GameObject("Border", typeof(RectTransform), typeof(Image));
            borderObj.transform.SetParent(slotObj.transform, false);
            RectTransform borderRect = borderObj.GetComponent<RectTransform>();
            borderRect.anchorMin = Vector2.zero;
            borderRect.anchorMax = Vector2.one;
            borderRect.sizeDelta = Vector2.zero;
            Image borderImg = borderObj.GetComponent<Image>();
            if (slotSprite != null)
            {
                borderImg.sprite = slotSprite;
                borderImg.type = Image.Type.Sliced;
                borderImg.color = ColorNeonCyan;
            }
            else
            {
                borderImg.color = ColorNeonCyan;
            }

            // 5. Text Timer (Đếm ngược)
            GameObject txtTimerObj = new GameObject("Txt_Timer", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtTimerObj.transform.SetParent(slotObj.transform, false);
            RectTransform ttRect = txtTimerObj.GetComponent<RectTransform>();
            ttRect.anchorMin = Vector2.zero;
            ttRect.anchorMax = Vector2.one;
            ttRect.sizeDelta = Vector2.zero;
            TextMeshProUGUI timerTmp = txtTimerObj.GetComponent<TextMeshProUGUI>();
            if (font != null) timerTmp.font = font;
            timerTmp.fontSize = 11;
            timerTmp.alignment = TextAlignmentOptions.Center;
            timerTmp.color = Color.white;
            timerTmp.textWrappingMode = TextWrappingModes.NoWrap;

            // 6. Text Label (Nhãn chữ phụ)
            GameObject txtLabelObj = new GameObject("Txt_Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtLabelObj.transform.SetParent(slotObj.transform, false);
            RectTransform tlRect = txtLabelObj.GetComponent<RectTransform>();
            tlRect.anchorMin = new Vector2(0f, 0f);
            tlRect.anchorMax = new Vector2(1f, 0f);
            tlRect.pivot = new Vector2(0.5f, 0f);
            tlRect.anchoredPosition = new Vector2(0f, -14f);
            tlRect.sizeDelta = new Vector2(0f, 14f);
            TextMeshProUGUI labelTmp = txtLabelObj.GetComponent<TextMeshProUGUI>();
            if (font != null) labelTmp.font = font;
            labelTmp.fontSize = 9;
            labelTmp.alignment = TextAlignmentOptions.Center;
            labelTmp.color = ColorNeonCyan;

            StatusBuffSlotUI slotUI = slotObj.GetComponent<StatusBuffSlotUI>();
            SerializedObject so = new SerializedObject(slotUI);
            so.FindProperty("iconImage").objectReferenceValue = iconImg;
            so.FindProperty("cooldownOverlay").objectReferenceValue = cdImg;
            so.FindProperty("borderImage").objectReferenceValue = borderImg;
            so.FindProperty("timerText").objectReferenceValue = timerTmp;
            so.FindProperty("labelText").objectReferenceValue = labelTmp;
            so.ApplyModifiedProperties();

            slotObj.SetActive(false); // Ẩn mặc định khi chưa có buff
            return slotUI;
        }

        // ────────────────────────────── 3. ITEM TOOLTIP PREFAB ──────────────────────────────

        public static GameObject BuildItemTooltipPrefab()
        {
            string prefabPath = "Assets/Resources/UI/ItemTooltip.prefab";

            GameObject root = new GameObject("Panel_ItemTooltip", typeof(RectTransform), typeof(CanvasGroup), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter), typeof(ItemTooltipUI));
            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.sizeDelta = new Vector2(240f, 140f);
            rootRect.pivot = new Vector2(0f, 1f);

            CanvasGroup cg = root.GetComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.blocksRaycasts = false;

            VerticalLayoutGroup vlg = root.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(12, 12, 10, 10);
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = root.GetComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Background
            GameObject bgObj = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgObj.transform.SetParent(root.transform, false);
            RectTransform bgRect = bgObj.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.sizeDelta = Vector2.zero;
            Image bgImg = bgObj.GetComponent<Image>();
            Sprite glassSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_PANEL_GLASS);
            if (glassSprite != null)
            {
                bgImg.sprite = glassSprite;
                bgImg.type = Image.Type.Sliced;
                bgImg.color = Color.white;
            }
            else
            {
                bgImg.color = ColorDarkBg;
            }

            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_PATH);

            // Title Text
            TextMeshProUGUI titleTmp = CreateTMPText(root.transform, "Txt_Title", font, 15, Color.white, FontStyles.Bold);
            // Type Text
            TextMeshProUGUI typeTmp = CreateTMPText(root.transform, "Txt_Type", font, 11, ColorNeonCyan, FontStyles.Normal);
            // Amount Text
            TextMeshProUGUI amountTmp = CreateTMPText(root.transform, "Txt_Amount", font, 11, ColorTextMuted, FontStyles.Normal);

            // Divider Line
            GameObject divObj = new GameObject("Divider", typeof(RectTransform), typeof(Image));
            divObj.transform.SetParent(root.transform, false);
            RectTransform divRect = divObj.GetComponent<RectTransform>();
            divRect.sizeDelta = new Vector2(0f, 1f);
            Image divImg = divObj.GetComponent<Image>();
            divImg.color = new Color(0f, 245f / 255f, 255f / 255f, 0.35f);

            // Description Text
            TextMeshProUGUI descTmp = CreateTMPText(root.transform, "Txt_Desc", font, 12, new Color(203f / 255f, 213f / 255f, 225f / 255f), FontStyles.Normal);
            descTmp.textWrappingMode = TextWrappingModes.Normal;

            // Action Hint Text
            TextMeshProUGUI hintTmp = CreateTMPText(root.transform, "Txt_Hint", font, 10, new Color(100f / 255f, 116f / 255f, 139f / 255f), FontStyles.Italic);

            ItemTooltipUI tooltipUI = root.GetComponent<ItemTooltipUI>();
            SerializedObject so = new SerializedObject(tooltipUI);
            so.FindProperty("canvasGroup").objectReferenceValue = cg;
            so.FindProperty("tooltipRect").objectReferenceValue = rootRect;
            so.FindProperty("backgroundPanelImage").objectReferenceValue = bgImg;
            so.FindProperty("txtItemName").objectReferenceValue = titleTmp;
            so.FindProperty("txtItemType").objectReferenceValue = typeTmp;
            so.FindProperty("txtItemDesc").objectReferenceValue = descTmp;
            so.FindProperty("txtItemStack").objectReferenceValue = amountTmp;
            so.ApplyModifiedProperties();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static TextMeshProUGUI CreateTMPText(Transform parent, string name, TMP_FontAsset font, float size, Color color, FontStyles style)
        {
            GameObject txtObj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            txtObj.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.fontStyle = style;
            return tmp;
        }

        // ────────────────────────────── GẮN VÀO PREFAB CÓ SẴN ──────────────────────────────

        private static void AttachToPlayerHUDCanvas()
        {
            string hudPrefabPath = "Assets/UI/Player/Prefabs/PlayerHUDCanvas.prefab";
            GameObject hudRoot = PrefabUtility.LoadPrefabContents(hudPrefabPath);
            if (hudRoot == null)
            {
                Debug.LogWarning("[UI Setup] Không tìm thấy PlayerHUDCanvas.prefab!");
                return;
            }

            Transform uiPlayer = hudRoot.transform.Find("UI_Player");
            Transform parentTarget = uiPlayer != null ? uiPlayer : hudRoot.transform;

            // 1. Gắn Toast Notification nếu chưa có
            if (parentTarget.Find("ToastItemNotification") == null)
            {
                GameObject toastPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/UI/ToastItemNotification.prefab");
                if (toastPrefab != null)
                {
                    GameObject toastInstance = (GameObject)PrefabUtility.InstantiatePrefab(toastPrefab, parentTarget);
                    toastInstance.name = "ToastItemNotification";
                }
            }

            // 2. Gắn StatusBuffHUD ngay dưới StaminaHUD nếu chưa có
            if (parentTarget.Find("StatusBuffHUD") == null)
            {
                GameObject buffPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UI/Player/Prefabs/StatusBuffHUD.prefab");
                if (buffPrefab != null)
                {
                    GameObject buffInstance = (GameObject)PrefabUtility.InstantiatePrefab(buffPrefab, parentTarget);
                    buffInstance.name = "StatusBuffHUD";
                    RectTransform rt = buffInstance.GetComponent<RectTransform>();
                    if (rt != null)
                    {
                        rt.anchorMin = new Vector2(0f, 0f);
                        rt.anchorMax = new Vector2(0f, 0f);
                        rt.pivot = new Vector2(0f, 0f);
                        rt.anchoredPosition = new Vector2(32f, 925f); // Ngay dưới StaminaHUD (ở 984)
                    }
                }
            }

            PrefabUtility.SaveAsPrefabAsset(hudRoot, hudPrefabPath);
            PrefabUtility.UnloadPrefabContents(hudRoot);
        }

        private static void AttachToInventoryCanvas()
        {
            string invPrefabPath = "Assets/Resources/UI/Canvas_Inventory_HUD.prefab";
            GameObject invRoot = PrefabUtility.LoadPrefabContents(invPrefabPath);
            if (invRoot == null)
            {
                Debug.LogWarning("[UI Setup] Không tìm thấy Canvas_Inventory_HUD.prefab!");
                return;
            }

            ItemTooltipUI tooltipComp = invRoot.GetComponentInChildren<ItemTooltipUI>(true);
            if (tooltipComp == null)
            {
                GameObject tooltipPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/UI/ItemTooltip.prefab");
                if (tooltipPrefab != null)
                {
                    GameObject tooltipInstance = (GameObject)PrefabUtility.InstantiatePrefab(tooltipPrefab, invRoot.transform);
                    tooltipInstance.name = "Panel_ItemTooltip";
                    tooltipComp = tooltipInstance.GetComponent<ItemTooltipUI>();
                }
            }

            InventoryUIManager invMgr = invRoot.GetComponentInChildren<InventoryUIManager>(true);
            if (invMgr != null && tooltipComp != null)
            {
                SerializedObject so = new SerializedObject(invMgr);
                so.FindProperty("customTooltipUI").objectReferenceValue = tooltipComp;
                so.ApplyModifiedProperties();
            }

            PrefabUtility.SaveAsPrefabAsset(invRoot, invPrefabPath);
            PrefabUtility.UnloadPrefabContents(invRoot);
        }
    }
}
#endif
