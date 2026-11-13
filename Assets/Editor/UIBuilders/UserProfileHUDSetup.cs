using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UserProfileHUDSetup : EditorWindow
{
    [MenuItem("Outbreak/UI Builders/Setup User Profile HUD", false, 10)]
    public static void SetupProfileHUD()
    {
        // 1. Find or create Canvas
        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObj = new GameObject("Canvas");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObj.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasObj.AddComponent<GraphicRaycaster>();
        }

        // 2. Create the main HUD Panel
        GameObject hudObj = new GameObject("UserProfileHUD");
        hudObj.transform.SetParent(canvas.transform, false);

        RectTransform hudRect = hudObj.AddComponent<RectTransform>();
        hudRect.anchorMin = new Vector2(1, 1); // Top-Right
        hudRect.anchorMax = new Vector2(1, 1);
        hudRect.pivot = new Vector2(1, 1);
        hudRect.anchoredPosition = new Vector2(-20, -20);
        hudRect.sizeDelta = new Vector2(260, 80);

        Image hudBg = hudObj.AddComponent<Image>();
        hudBg.color = new Color(0.1f, 0.1f, 0.1f, 0.8f); // Dark translucent background

        UserProfileHUD hudScript = hudObj.AddComponent<UserProfileHUD>();

        // 3. Create Avatar Background/Mask (Left side)
        GameObject avatarMaskObj = new GameObject("AvatarMask");
        avatarMaskObj.transform.SetParent(hudObj.transform, false);
        RectTransform maskRect = avatarMaskObj.AddComponent<RectTransform>();
        maskRect.anchorMin = new Vector2(0, 0.5f);
        maskRect.anchorMax = new Vector2(0, 0.5f);
        maskRect.pivot = new Vector2(0, 0.5f);
        maskRect.anchoredPosition = new Vector2(10, 0);
        maskRect.sizeDelta = new Vector2(60, 60);

        Image maskBg = avatarMaskObj.AddComponent<Image>();
        maskBg.color = Color.white;
        Mask mask = avatarMaskObj.AddComponent<Mask>();
        mask.showMaskGraphic = false;

        // 4. Create Avatar RawImage (Child of Mask)
        GameObject avatarImgObj = new GameObject("AvatarImage");
        avatarImgObj.transform.SetParent(avatarMaskObj.transform, false);
        RectTransform imgRect = avatarImgObj.AddComponent<RectTransform>();
        imgRect.anchorMin = Vector2.zero;
        imgRect.anchorMax = Vector2.one;
        imgRect.offsetMin = Vector2.zero;
        imgRect.offsetMax = Vector2.zero;

        RawImage avatarRawImage = avatarImgObj.AddComponent<RawImage>();
        avatarRawImage.color = new Color(0.2f, 0.2f, 0.2f, 1f);

        // 5. Create Fallback Text (Child of AvatarImage)
        GameObject fallbackTextObj = new GameObject("FallbackText");
        fallbackTextObj.transform.SetParent(avatarImgObj.transform, false);
        RectTransform fallbackRect = fallbackTextObj.AddComponent<RectTransform>();
        fallbackRect.anchorMin = Vector2.zero;
        fallbackRect.anchorMax = Vector2.one;
        fallbackRect.offsetMin = Vector2.zero;
        fallbackRect.offsetMax = Vector2.zero;

        TextMeshProUGUI fallbackText = fallbackTextObj.AddComponent<TextMeshProUGUI>();
        fallbackText.text = "U";
        fallbackText.fontSize = 32;
        fallbackText.fontStyle = FontStyles.Bold;
        fallbackText.alignment = TextAlignmentOptions.CenterGeoAligned;
        fallbackText.color = Color.white;

        // 6. Create Info Layout (Right side)
        GameObject infoObj = new GameObject("InfoLayout");
        infoObj.transform.SetParent(hudObj.transform, false);
        RectTransform infoRect = infoObj.AddComponent<RectTransform>();
        infoRect.anchorMin = new Vector2(0, 0);
        infoRect.anchorMax = new Vector2(1, 1);
        infoRect.offsetMin = new Vector2(80, 5); // 80 from left (avatar is 60 + 10 margin + 10 gap)
        infoRect.offsetMax = new Vector2(-5, -5);

        VerticalLayoutGroup vLayout = infoObj.AddComponent<VerticalLayoutGroup>();
        vLayout.childAlignment = TextAnchor.MiddleLeft;
        vLayout.childControlHeight = true;
        vLayout.childControlWidth = true;
        vLayout.childForceExpandHeight = false;
        vLayout.childForceExpandWidth = true;
        vLayout.spacing = -5;

        // 7. Create Username Text
        GameObject usernameObj = new GameObject("UsernameText");
        usernameObj.transform.SetParent(infoObj.transform, false);
        TextMeshProUGUI usernameText = usernameObj.AddComponent<TextMeshProUGUI>();
        usernameText.text = "PlayerName";
        usernameText.fontSize = 18;
        usernameText.fontStyle = FontStyles.Bold;
        usernameText.color = Color.white;
        usernameText.alignment = TextAlignmentOptions.Left;

        // 8. Create ELO Rating Text
        GameObject eloObj = new GameObject("EloRatingText");
        eloObj.transform.SetParent(infoObj.transform, false);
        TextMeshProUGUI eloText = eloObj.AddComponent<TextMeshProUGUI>();
        eloText.text = "ELO: 1000";
        eloText.fontSize = 14;
        eloText.color = new Color(1f, 0.84f, 0f, 1f); // Gold
        eloText.alignment = TextAlignmentOptions.Left;

        // 9. Create Logout Button (Bottom Right)
        GameObject logoutBtnObj = new GameObject("LogoutButton");
        logoutBtnObj.transform.SetParent(hudObj.transform, false);
        RectTransform logoutRect = logoutBtnObj.AddComponent<RectTransform>();
        logoutRect.anchorMin = new Vector2(1, 0);
        logoutRect.anchorMax = new Vector2(1, 0);
        logoutRect.pivot = new Vector2(1, 1);
        logoutRect.anchoredPosition = new Vector2(0, -5); // Just below the HUD
        logoutRect.sizeDelta = new Vector2(80, 25);

        Image btnImg = logoutBtnObj.AddComponent<Image>();
        btnImg.color = new Color(0.8f, 0.2f, 0.2f, 1f); // Red
        Button logoutBtn = logoutBtnObj.AddComponent<Button>();
        logoutBtn.targetGraphic = btnImg;

        GameObject btnTextObj = new GameObject("Text");
        btnTextObj.transform.SetParent(logoutBtnObj.transform, false);
        RectTransform btnTextRect = btnTextObj.AddComponent<RectTransform>();
        btnTextRect.anchorMin = Vector2.zero;
        btnTextRect.anchorMax = Vector2.one;
        btnTextRect.offsetMin = Vector2.zero;
        btnTextRect.offsetMax = Vector2.zero;

        TextMeshProUGUI btnText = btnTextObj.AddComponent<TextMeshProUGUI>();
        btnText.text = "Đăng Xuất";
        btnText.fontSize = 12;
        btnText.fontStyle = FontStyles.Bold;
        btnText.alignment = TextAlignmentOptions.Center;
        btnText.color = Color.white;

        // 10. Assign references to UserProfileHUD script automatically
        SerializedObject so = new SerializedObject(hudScript);
        so.Update();
        so.FindProperty("usernameText").objectReferenceValue = usernameText;
        so.FindProperty("eloRatingText").objectReferenceValue = eloText;
        so.FindProperty("avatarImage").objectReferenceValue = avatarRawImage;
        so.FindProperty("avatarFallbackText").objectReferenceValue = fallbackText;
        so.FindProperty("logoutBtn").objectReferenceValue = logoutBtn;
        so.ApplyModifiedProperties();

        // Select the newly created HUD in Hierarchy
        Selection.activeGameObject = hudObj;
        EditorGUIUtility.PingObject(hudObj);

        Debug.Log("[OUTBREAK] Setup Profile HUD thành công! Hãy xem trong Hierarchy.");
    }
}
