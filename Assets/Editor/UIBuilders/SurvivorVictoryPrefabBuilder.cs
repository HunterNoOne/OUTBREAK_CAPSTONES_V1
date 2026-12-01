#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Outbreak.UI;

namespace Outbreak.EditorTools
{
    public static class SurvivorVictoryPrefabBuilder
    {
        public const string PrefabPath = "Assets/Resources/UI/SurvivorVictoryScreen.prefab";
        private const string ArtPath = "Assets/Resources/UI/SurvivorVictoryArt.jpg";
        private const string AudioPath = "Assets/Resources/Audio/Heroes Theme.mp3";
        private const string FontPath = "Assets/Fonts/SVN-Avo_Bold_SDF.asset";

        [MenuItem("Outbreak/UI Builders/Build Survivor Victory UI", false, 10)]
        public static void BuildSurvivorVictoryPrefab()
        {
            if (File.Exists(PrefabPath))
            {
                bool overwrite = EditorUtility.DisplayDialog(
                    "Overwrite Survivor Victory Prefab?",
                    $"Prefab already exists at:\n{PrefabPath}\n\nRebuilding will overwrite your manual Unity edits. Continue?",
                    "Overwrite",
                    "Cancel");
                if (!overwrite) return;
            }
            // 1. Root Canvas
            GameObject rootGO = new GameObject("SurvivorVictoryScreen");
            var canvas = rootGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 32000; // Đặt layer cao nhất game để đè sạch UI cũ

            var scaler = rootGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            rootGO.AddComponent<GraphicRaycaster>();
            var cg = rootGO.AddComponent<CanvasGroup>();
            cg.alpha = 1f;

            var audioSource = rootGO.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.loop = true;
            audioSource.volume = 0.85f;

            var victoryUI = rootGO.AddComponent<SurvivorVictoryUI>();

            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            Sprite artSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath);
            AudioClip bgmClip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioPath);

            // 2. Background Art (Toàn màn hình)
            GameObject bgGO = new GameObject("Background_Art");
            bgGO.transform.SetParent(rootGO.transform, false);
            var bgRect = bgGO.AddComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.sizeDelta = Vector2.zero;

            var bgImage = bgGO.AddComponent<Image>();
            bgImage.sprite = artSprite;
            bgImage.color = Color.white;
            bgImage.preserveAspect = false;

            // 3. Nút Cố Định Ẩn/Hiện Bảng (Nằm trên Root Canvas - Không bao giờ bị biến mất!)
            var (btnToggle, txtToggle) = CreateButtonWithLabel("Btn_ToggleHideUI_TopRight", rootGO, font, "👁️ ẨN BẢNG", new Color(0.10f, 0.16f, 0.24f, 0.88f), new Color(0f, 0.95f, 1f, 1f), new Vector2(0.80f, 0.92f), new Vector2(0.97f, 0.97f));

            // 4. Nút Nổi Hình Viên Thuốc (Xuất hiện ở giữa dưới khi bảng đang ẩn)
            var (btnUnhide, _) = CreateButtonWithLabel("Btn_UnhideFloating", rootGO, font, "👁️ NHẤP VÀO ĐÂY HOẶC BẤM [H] ĐỂ HIỆN LẠI BẢNG THÀNH TÍCH", new Color(0f, 0.95f, 1f, 0.95f), Color.black, new Vector2(0.26f, 0.04f), new Vector2(0.74f, 0.10f));
            btnUnhide.gameObject.SetActive(false);

            // 5. Content Container (Vùng thông tin & thành tích ở nửa dưới màn hình)
            GameObject contentGO = new GameObject("Content_Container");
            contentGO.transform.SetParent(rootGO.transform, false);
            var contentRect = contentGO.AddComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0.04f, 0.04f);
            contentRect.anchorMax = new Vector2(0.96f, 0.44f);
            contentRect.offsetMin = Vector2.zero;
            contentRect.offsetMax = Vector2.zero;

            // Nền tối mờ của content
            var contentBg = contentGO.AddComponent<Image>();
            contentBg.color = new Color(0.03f, 0.06f, 0.10f, 0.88f);
            var contentOutline = contentGO.AddComponent<Outline>();
            contentOutline.effectColor = new Color(0f, 0.95f, 1f, 0.4f);
            contentOutline.effectDistance = new Vector2(1.5f, -1.5f);

            // 6. Cột 1: Thông số tổng quan (Panel_Overview)
            GameObject ovGO = new GameObject("Panel_Overview");
            ovGO.transform.SetParent(contentGO.transform, false);
            var ovRect = ovGO.AddComponent<RectTransform>();
            ovRect.anchorMin = new Vector2(0.03f, 0.28f);
            ovRect.anchorMax = new Vector2(0.48f, 0.94f);
            ovRect.offsetMin = Vector2.zero;
            ovRect.offsetMax = Vector2.zero;

            var txtLocation = CreateText("Text_MissionLocation", ovGO, font, "ĐIỂM SƠ TÁN: BÃI ĐÁP ALPHA (CỔNG TÂY)", 16, FontStyles.Bold, new Color(0f, 0.95f, 1f, 1f), new Vector2(0, 0.75f), new Vector2(1, 1f));
            var txtTime = CreateText("Text_MissionTime", ovGO, font, "THỜI GIAN HOÀN THÀNH: 08:42", 15, FontStyles.Normal, new Color(1f, 0.85f, 0.2f, 1f), new Vector2(0, 0.50f), new Vector2(1, 0.75f));
            var txtVaccine = CreateText("Text_VaccineStatus", ovGO, font, "MẪU VẬT VẮC-XIN: NGUYÊN VẸN 100%", 15, FontStyles.Normal, new Color(0f, 1f, 0.65f, 1f), new Vector2(0, 0.25f), new Vector2(1, 0.50f));
            var txtTeam = CreateText("Text_TeamStatus", ovGO, font, "TÌNH TRẠNG: TẨU THOÁT THÀNH CÔNG KHỎI TRẠM BIO-LAB", 14, FontStyles.Normal, Color.white, new Vector2(0, 0f), new Vector2(1, 0.25f));

            // 7. Cột 2: Bảng vinh danh người chơi (Panel_Debrief)
            GameObject dbGO = new GameObject("Panel_Debrief");
            dbGO.transform.SetParent(contentGO.transform, false);
            var dbRect = dbGO.AddComponent<RectTransform>();
            dbRect.anchorMin = new Vector2(0.52f, 0.28f);
            dbRect.anchorMax = new Vector2(0.97f, 0.94f);
            dbRect.offsetMin = Vector2.zero;
            dbRect.offsetMax = Vector2.zero;

            var txtSummary = CreateText("Text_PlayerSummary", dbGO, font, "• <b>[DCA Chỉ Huy]</b> Lê Văn Đạt - Tẩu Thoát Thành Công\n• <b>Trạng thái:</b> Sống sót trọn vẹn, giải cứu mẫu vật.", 15, FontStyles.Normal, Color.white, new Vector2(0, 0.50f), new Vector2(1, 1f));
            var txtMvp = CreateText("Text_MvpTitle", dbGO, font, "VINH DANH: <b>KHẮC TINH DỊCH BỆNH (VACCINE DELIVERER)</b>", 16, FontStyles.Bold, new Color(1f, 0.85f, 0.15f, 1f), new Vector2(0, 0.25f), new Vector2(1, 0.50f));
            var txtExp = CreateText("Text_ExpReward", dbGO, font, "ĐIỂM THƯỞNG: +650 EXP (CHIẾN DỊCH XUẤT SẮC - HẠNG S)", 15, FontStyles.Bold, new Color(0f, 0.95f, 1f, 1f), new Vector2(0, 0f), new Vector2(1, 0.25f));

            // 8. Thanh đáy nút bấm (Footer_Buttons)
            GameObject footerGO = new GameObject("Footer_Buttons");
            footerGO.transform.SetParent(contentGO.transform, false);
            var footerRect = footerGO.AddComponent<RectTransform>();
            footerRect.anchorMin = new Vector2(0.03f, 0.04f);
            footerRect.anchorMax = new Vector2(0.97f, 0.24f);
            footerRect.offsetMin = Vector2.zero;
            footerRect.offsetMax = Vector2.zero;

            // Nhãn đồ án bên trái
            CreateText("Text_ProjectBranding", footerGO, font, "OUTBREAK · SU26SE490 · BIO-CONTAINMENT SUCCESS", 13, FontStyles.Normal, new Color(0.6f, 0.7f, 0.8f, 0.8f), new Vector2(0, 0), new Vector2(0.38f, 1f));

            // Nút 1: Về sảnh chờ (Chính, Neon Cyan)
            var btnReturn = CreateButton("Btn_ReturnLobby", footerGO, font, "VỀ SẢNH CHỜ", new Color(0f, 0.95f, 1f, 0.95f), Color.black, new Vector2(0.78f, 0.08f), new Vector2(0.99f, 0.92f));

            // Nút 2: Chi tiết trận đấu (Phụ, Kính mờ)
            var btnDetails = CreateButton("Btn_MatchDetails", footerGO, font, "CHI TIẾT TRẬN ĐẤU", new Color(0.12f, 0.20f, 0.30f, 0.90f), Color.white, new Vector2(0.58f, 0.08f), new Vector2(0.76f, 0.92f));

            // Nút 3: Ẩn/Hiện bảng trong footer
            var btnFooterHide = CreateButton("Btn_FooterHideUI", footerGO, font, "ẨN BẢNG", new Color(0.12f, 0.15f, 0.22f, 0.70f), new Color(0.8f, 0.8f, 0.8f, 0.9f), new Vector2(0.42f, 0.08f), new Vector2(0.56f, 0.92f));

            // 9. Popup Chi tiết (Panel_DetailsPopup)
            GameObject popupGO = new GameObject("Panel_DetailsPopup");
            popupGO.transform.SetParent(rootGO.transform, false);
            var popupRect = popupGO.AddComponent<RectTransform>();
            popupRect.anchorMin = new Vector2(0.25f, 0.25f);
            popupRect.anchorMax = new Vector2(0.75f, 0.75f);
            popupRect.offsetMin = Vector2.zero;
            popupRect.offsetMax = Vector2.zero;

            var popupBg = popupGO.AddComponent<Image>();
            popupBg.color = new Color(0.04f, 0.08f, 0.14f, 0.96f);
            var popupOutline = popupGO.AddComponent<Outline>();
            popupOutline.effectColor = new Color(0f, 0.95f, 1f, 0.8f);
            popupOutline.effectDistance = new Vector2(2f, -2f);

            var txtDetails = CreateText("Text_DetailsContent", popupGO, font, "CHI TIẾT BÁO CÁO NHIỆM VỤ", 15, FontStyles.Normal, Color.white, new Vector2(0.08f, 0.18f), new Vector2(0.92f, 0.92f));
            var btnClose = CreateButton("Btn_CloseDetails", popupGO, font, "ĐÓNG", new Color(0.8f, 0.2f, 0.2f, 0.95f), Color.white, new Vector2(0.38f, 0.04f), new Vector2(0.62f, 0.15f));
            popupGO.SetActive(false);

            // 10. Gán các biến SerializedField vào script SurvivorVictoryUI
            var so = new SerializedObject(victoryUI);
            so.FindProperty("canvasGroup").objectReferenceValue = cg;
            so.FindProperty("backgroundArtImage").objectReferenceValue = bgImage;
            so.FindProperty("contentContainer").objectReferenceValue = contentGO;
            so.FindProperty("textMissionLocation").objectReferenceValue = txtLocation;
            so.FindProperty("textMissionTime").objectReferenceValue = txtTime;
            so.FindProperty("textVaccineStatus").objectReferenceValue = txtVaccine;
            so.FindProperty("textTeamStatus").objectReferenceValue = txtTeam;
            so.FindProperty("textPlayerSummary").objectReferenceValue = txtSummary;
            so.FindProperty("textMvpTitle").objectReferenceValue = txtMvp;
            so.FindProperty("textExpReward").objectReferenceValue = txtExp;
            so.FindProperty("btnReturnLobby").objectReferenceValue = btnReturn;
            so.FindProperty("btnMatchDetails").objectReferenceValue = btnDetails;
            so.FindProperty("btnCloseDetails").objectReferenceValue = btnClose;
            so.FindProperty("btnToggleHideUI").objectReferenceValue = btnToggle;
            so.FindProperty("textToggleHideUI").objectReferenceValue = txtToggle;
            so.FindProperty("btnUnhideFloating").objectReferenceValue = btnUnhide;
            so.FindProperty("btnFooterHideUI").objectReferenceValue = btnFooterHide;
            so.FindProperty("panelDetailsPopup").objectReferenceValue = popupGO;
            so.FindProperty("textDetailsContent").objectReferenceValue = txtDetails;
            so.FindProperty("audioSource").objectReferenceValue = audioSource;
            so.FindProperty("victoryBgm").objectReferenceValue = bgmClip;
            so.ApplyModifiedProperties();

            // 11. Lưu thành Prefab trên đĩa
            string folder = Path.GetDirectoryName(PrefabPath);
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

            PrefabUtility.SaveAsPrefabAsset(rootGO, PrefabPath);
            Object.DestroyImmediate(rootGO);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"<color=#00FFA3>[SurvivorVictoryPrefabBuilder] ĐÃ TẠO THÀNH CÔNG PREFAB: {PrefabPath} (100% Prefab trực quan, SortingOrder = 32000, Ẩn/Hiện Bảng hoàn hảo)!</color>");
        }

        private static TextMeshProUGUI CreateText(string name, GameObject parent, TMP_FontAsset font, string initialText, float fontSize, FontStyles style, Color color, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = initialText;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Left;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            return tmp;
        }

        private static Button CreateButton(string name, GameObject parent, TMP_FontAsset font, string labelText, Color bgColor, Color textColor, Vector2 anchorMin, Vector2 anchorMax)
        {
            var (btn, _) = CreateButtonWithLabel(name, parent, font, labelText, bgColor, textColor, anchorMin, anchorMax);
            return btn;
        }

        private static (Button, TextMeshProUGUI) CreateButtonWithLabel(string name, GameObject parent, TMP_FontAsset font, string labelText, Color bgColor, Color textColor, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var img = go.AddComponent<Image>();
            img.color = bgColor;

            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(bgColor.r * 1.2f, bgColor.g * 1.2f, bgColor.b * 1.2f, 0.9f);
            outline.effectDistance = new Vector2(1f, -1f);

            var btn = go.AddComponent<Button>();
            var colors = btn.colors;
            colors.highlightedColor = new Color(bgColor.r * 1.15f, bgColor.g * 1.15f, bgColor.b * 1.15f, 1f);
            colors.pressedColor = new Color(bgColor.r * 0.8f, bgColor.g * 0.8f, bgColor.b * 0.8f, 1f);
            btn.colors = colors;

            GameObject textGO = new GameObject("Label");
            textGO.transform.SetParent(go.transform, false);
            var textRect = textGO.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            var tmp = textGO.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = labelText;
            tmp.fontSize = 15;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = textColor;
            tmp.alignment = TextAlignmentOptions.Center;

            return (btn, tmp);
        }
    }
}
#endif
