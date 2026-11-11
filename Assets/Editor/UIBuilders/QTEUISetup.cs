using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Outbreak.Interaction.QTE;

namespace Outbreak.EditorTools
{
    public static class QTEUISetup
    {
        [MenuItem("Outbreak/UI Builders/Setup QTE Skill Check HUD")]
        public static void CreateQTEHUD()
        {
            // Tìm Canvas hiện tại hoặc tạo mới
            Canvas canvas = Object.FindFirstObjectByType<Canvas>();
            GameObject canvasGO;

            if (canvas == null)
            {
                canvasGO = new GameObject("Interaction_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                canvas = canvasGO.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;

                var scaler = canvasGO.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
            }
            else
            {
                canvasGO = canvas.gameObject;
            }

            // Kiểm tra xem đã có QTEManager chưa
            var existingQTE = canvasGO.GetComponentInChildren<QTEManager>(true);
            if (existingQTE != null)
            {
                Selection.activeGameObject = existingQTE.gameObject;
                Debug.Log("[QTEUISetup] QTEManager đã tồn tại trong Canvas!");
                return;
            }

            // Tạo Sprite trắng dạng vòng tròn nếu cần
            Texture2D whiteTex = Texture2D.whiteTexture;
            Sprite whiteSprite = Sprite.Create(whiteTex, new Rect(0, 0, whiteTex.width, whiteTex.height), new Vector2(0.5f, 0.5f));

            // Root Container
            GameObject qteRoot = new GameObject("QTESkillCheckHUD", typeof(RectTransform), typeof(QTEManager), typeof(AudioSource));
            qteRoot.transform.SetParent(canvasGO.transform, false);

            RectTransform rootRect = qteRoot.GetComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(0.5f, 0.5f);
            rootRect.anchorMax = new Vector2(0.5f, 0.5f);
            rootRect.sizeDelta = new Vector2(250, 250);

            // Dial Container
            GameObject dialContainer = new GameObject("DialContainer", typeof(RectTransform));
            dialContainer.transform.SetParent(qteRoot.transform, false);
            RectTransform dialRect = dialContainer.GetComponent<RectTransform>();
            dialRect.anchorMin = Vector2.zero;
            dialRect.anchorMax = Vector2.one;
            dialRect.offsetMin = Vector2.zero;
            dialRect.offsetMax = Vector2.zero;

            // Background Ring
            GameObject bgRing = new GameObject("BackgroundRing", typeof(RectTransform), typeof(Image));
            bgRing.transform.SetParent(dialContainer.transform, false);
            Image bgImg = bgRing.GetComponent<Image>();
            bgImg.sprite = whiteSprite;
            bgImg.type = Image.Type.Filled;
            bgImg.fillMethod = Image.FillMethod.Radial360;
            bgImg.fillAmount = 1f;
            bgImg.color = new Color(0.1f, 0.1f, 0.1f, 0.85f);
            RectTransform bgRect = bgRing.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;

            // Good Zone (Trắng)
            GameObject goodZoneGO = new GameObject("GoodZone", typeof(RectTransform), typeof(Image));
            goodZoneGO.transform.SetParent(dialContainer.transform, false);
            Image goodImg = goodZoneGO.GetComponent<Image>();
            goodImg.sprite = whiteSprite;
            goodImg.type = Image.Type.Filled;
            goodImg.fillMethod = Image.FillMethod.Radial360;
            goodImg.fillOrigin = (int)Image.Origin360.Top;
            goodImg.color = new Color(0.9f, 0.9f, 0.9f, 0.9f);
            RectTransform goodRect = goodZoneGO.GetComponent<RectTransform>();
            goodRect.anchorMin = Vector2.zero;
            goodRect.anchorMax = Vector2.one;
            goodRect.offsetMin = Vector2.zero;
            goodRect.offsetMax = Vector2.zero;

            // Great Zone (Vàng)
            GameObject greatZoneGO = new GameObject("GreatZone", typeof(RectTransform), typeof(Image));
            greatZoneGO.transform.SetParent(dialContainer.transform, false);
            Image greatImg = greatZoneGO.GetComponent<Image>();
            greatImg.sprite = whiteSprite;
            greatImg.type = Image.Type.Filled;
            greatImg.fillMethod = Image.FillMethod.Radial360;
            greatImg.fillOrigin = (int)Image.Origin360.Top;
            greatImg.color = new Color(1f, 0.85f, 0.1f, 1f);
            RectTransform greatRect = greatZoneGO.GetComponent<RectTransform>();
            greatRect.anchorMin = Vector2.zero;
            greatRect.anchorMax = Vector2.one;
            greatRect.offsetMin = Vector2.zero;
            greatRect.offsetMax = Vector2.zero;

            // Center Mask Cutout (để tạo hình vành khuyên tròn)
            GameObject innerCutout = new GameObject("CenterCutout", typeof(RectTransform), typeof(Image));
            innerCutout.transform.SetParent(dialContainer.transform, false);
            Image cutImg = innerCutout.GetComponent<Image>();
            cutImg.sprite = whiteSprite;
            cutImg.color = new Color(0.05f, 0.05f, 0.05f, 0.95f);
            RectTransform cutRect = innerCutout.GetComponent<RectTransform>();
            cutRect.anchorMin = new Vector2(0.18f, 0.18f);
            cutRect.anchorMax = new Vector2(0.82f, 0.82f);
            cutRect.offsetMin = Vector2.zero;
            cutRect.offsetMax = Vector2.zero;

            // Center Text [SPACE]
            GameObject spaceTextGO = new GameObject("SpaceHint", typeof(TextMeshProUGUI));
            spaceTextGO.transform.SetParent(innerCutout.transform, false);
            TextMeshProUGUI tmp = spaceTextGO.GetComponent<TextMeshProUGUI>();
            tmp.text = "SPACE";
            tmp.fontSize = 22;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            RectTransform tmpRect = spaceTextGO.GetComponent<RectTransform>();
            tmpRect.anchorMin = Vector2.zero;
            tmpRect.anchorMax = Vector2.one;
            tmpRect.offsetMin = Vector2.zero;
            tmpRect.offsetMax = Vector2.zero;

            // Needle (Kim quay màu đỏ nổi bật)
            GameObject needlePivot = new GameObject("NeedlePivot", typeof(RectTransform));
            needlePivot.transform.SetParent(dialContainer.transform, false);
            RectTransform needlePivotRect = needlePivot.GetComponent<RectTransform>();
            needlePivotRect.anchorMin = new Vector2(0.5f, 0.5f);
            needlePivotRect.anchorMax = new Vector2(0.5f, 0.5f);
            needlePivotRect.sizeDelta = Vector2.zero;

            GameObject needleBar = new GameObject("NeedleBar", typeof(RectTransform), typeof(Image));
            needleBar.transform.SetParent(needlePivot.transform, false);
            Image needleImg = needleBar.GetComponent<Image>();
            needleImg.sprite = whiteSprite;
            needleImg.color = new Color(1f, 0.2f, 0.2f, 1f); // Màu đỏ
            RectTransform needleBarRect = needleBar.GetComponent<RectTransform>();
            needleBarRect.anchorMin = new Vector2(0.5f, 0.5f);
            needleBarRect.anchorMax = new Vector2(0.5f, 0.5f);
            needleBarRect.pivot = new Vector2(0.5f, 0f);
            needleBarRect.anchoredPosition = Vector2.zero;
            needleBarRect.sizeDelta = new Vector2(5, 120);

            // Cài đặt Serialize Fields cho QTEManager
            var qteManager = qteRoot.GetComponent<QTEManager>();
            SerializedObject so = new SerializedObject(qteManager);
            so.FindProperty("qteContainer").objectReferenceValue = dialContainer;
            so.FindProperty("needleTransform").objectReferenceValue = needlePivotRect;
            so.FindProperty("goodZoneImage").objectReferenceValue = goodImg;
            so.FindProperty("greatZoneImage").objectReferenceValue = greatImg;
            so.ApplyModifiedProperties();

            // Tắt container lúc ban đầu
            dialContainer.SetActive(false);

            Undo.RegisterCreatedObjectUndo(qteRoot, "Create QTE HUD");
            Selection.activeGameObject = qteRoot;

            Debug.Log("[QTEUISetup] Đã tạo thành công QTE Skill Check HUD trong Canvas!");
        }
    }
}
