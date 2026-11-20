#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Outbreak.UI.Editor
{
    /// <summary>
    /// Công cụ 1-Click nâng cấp Player Status HUD (Health & Stamina) theo phong cách Clean Tactical:
    /// - Menu: "Outbreak/UI/Build Tactical Player Status HUD (1-Click)"
    /// - Không sửa trực tiếp StaminaHUD.prefab hay PlayerHUDCanvas.prefab.
    /// - Ẩn hoàn toàn các nhãn chữ và số lớn ([MÁU], [100/100], [THỂ LỰC]) để giữ giao diện tối giản.
    /// - Thay bằng Icon_HP (Emerald #10B981) bên trái thanh Máu và Icon_Stamina (Cyan #38BDF8) bên trái thanh Thể Lực.
    /// - Bọc trong khung Tactical Chamfered Frame (#071522 alpha 0.88, viền #38BDF8, góc cắt Chamfered Top-Left).
    /// </summary>
    public static class TacticalPlayerHUDBuilderEditor
    {
        public const string HpIconPath = "Assets/Textures/UI/Icon_Tactical_HP.png";
        public const string StaminaIconPath = "Assets/Textures/UI/Icon_Tactical_Stamina.png";
        public const string BarTrackBgPath = "Assets/Textures/UI/Tactical_Bar_Track_BG.png";
        public const string BarFillPath = "Assets/Textures/UI/Tactical_Bar_Fill.png";

        // Bảng màu Clean Tactical chuẩn
        public static readonly Color CardBgColor = new Color(0.027f, 0.082f, 0.133f, 0.88f);      // #071522 (88% alpha)
        public static readonly Color BorderCyanColor = new Color(0.220f, 0.741f, 0.973f, 0.45f);  // #38BDF8 (45% alpha)
        public static readonly Color AccentMintColor = new Color(0.063f, 0.725f, 0.506f, 0.95f);  // #10B981 (95% alpha)
        public static readonly Color AccentCyanSolid = new Color(0.220f, 0.741f, 0.973f, 0.90f);  // #38BDF8 (90% alpha)
        public static readonly Color TrackBgColor = new Color(0.059f, 0.129f, 0.196f, 0.75f);     // #0F2132 (75% alpha)
        public static readonly Color HealthFillEmerald = new Color(0.063f, 0.725f, 0.506f, 1f);   // #10B981 Emerald
        public static readonly Color StaminaFillCyan = new Color(0.220f, 0.741f, 0.973f, 1f);     // #38BDF8 Cyan

        [MenuItem("Outbreak/UI/Build Tactical Player Status HUD (1-Click)", false, 21)]
        public static void BuildTacticalPlayerHUDInCurrentScene()
        {
            var activeScene = EditorSceneManager.GetActiveScene();
            Debug.Log($"<color=#38BDF8>[TacticalPlayerHUD] Bắt đầu nâng cấp Clean Tactical Player Status HUD trong scene: {activeScene.name}...</color>");

            StaminaHUD staminaHud = Object.FindFirstObjectByType<StaminaHUD>(FindObjectsInactive.Include);
            if (staminaHud == null)
            {
                GameObject canvasObj = GameObject.Find("PlayerHUDCanvas");
                if (canvasObj != null)
                {
                    staminaHud = canvasObj.GetComponentInChildren<StaminaHUD>(true);
                }
            }

            if (staminaHud == null)
            {
                Debug.LogError("<color=red>[TacticalPlayerHUD] Không tìm thấy StaminaHUD trong scene hiện tại!</color>");
                return;
            }

            Undo.SetCurrentGroupName("Build Tactical Player Status HUD");
            int undoGroup = Undo.GetCurrentGroup();

            ApplyTacticalLayoutToStaminaHUD(staminaHud);

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(activeScene);
            Debug.Log("<color=#10B981>[TacticalPlayerHUD] Hoàn tất 1-Click nâng cấp Clean Tactical Player Status HUD thành công!</color>");
        }

        public static void ApplyTacticalLayoutToStaminaHUD(StaminaHUD staminaHud)
        {
            if (staminaHud == null) return;

            Transform hudTrans = staminaHud.transform;
            RectTransform hudRt = hudTrans as RectTransform;
            if (hudRt != null)
            {
                Undo.RecordObject(hudRt, "Update StaminaHUD RectTransform");
                hudRt.anchorMin = new Vector2(0f, 1f);
                hudRt.anchorMax = new Vector2(0f, 1f);
                hudRt.pivot = new Vector2(0f, 1f);
                hudRt.anchoredPosition = new Vector2(32f, -32f);
                hudRt.sizeDelta = new Vector2(310f, 68f);
            }

            // 1. Nền Card & Viền Tactical
            Image cardBg = staminaHud.GetComponent<Image>();
            if (cardBg != null)
            {
                Undo.RecordObject(cardBg, "Update StaminaHUD Card Background");
                cardBg.color = CardBgColor;
                cardBg.raycastTarget = false;
            }

            Outline cardOutline = staminaHud.GetComponent<Outline>();
            if (cardOutline == null)
            {
                cardOutline = Undo.AddComponent<Outline>(staminaHud.gameObject);
            }
            else
            {
                Undo.RecordObject(cardOutline, "Update StaminaHUD Outline");
            }
            cardOutline.effectColor = BorderCyanColor;
            cardOutline.effectDistance = new Vector2(1.5f, -1.5f);
            cardOutline.useGraphicAlpha = false;

            // 2. Cập nhật Serialized Properties trên StaminaHUD (useTacticalLayout, normalColor, runningColor, recoveryColor)
            SerializedObject hudSo = new SerializedObject(staminaHud);
            SerializedProperty tacticalProp = hudSo.FindProperty("useTacticalLayout");
            if (tacticalProp != null) tacticalProp.boolValue = true;

            SerializedProperty normalColProp = hudSo.FindProperty("normalColor");
            if (normalColProp != null) normalColProp.colorValue = StaminaFillCyan;

            SerializedProperty runningColProp = hudSo.FindProperty("runningColor");
            if (runningColProp != null) runningColProp.colorValue = StaminaFillCyan;

            SerializedProperty recoveryColProp = hudSo.FindProperty("recoveryColor");
            if (recoveryColProp != null) recoveryColProp.colorValue = StaminaFillCyan;

            hudSo.ApplyModifiedProperties();

            // 3. Căn chỉnh VitalsGroup & ẩn các chữ/số cũ
            Transform vitalsGroup = hudTrans.Find("VitalsGroup");
            Transform searchRoot = vitalsGroup != null ? vitalsGroup : hudTrans;
            if (vitalsGroup != null)
            {
                RectTransform vgRt = vitalsGroup.GetComponent<RectTransform>();
                if (vgRt != null)
                {
                    Undo.RecordObject(vgRt, "Update VitalsGroup RectTransform");
                    vgRt.anchorMin = Vector2.zero;
                    vgRt.anchorMax = Vector2.one;
                    vgRt.anchoredPosition = Vector2.zero;
                    vgRt.sizeDelta = Vector2.zero;
                }
            }

            SetChildActiveAndHideText(hudTrans, "AccentLine", false);
            SetChildActiveAndHideText(hudTrans, "ControlHintText", false);
            SetChildActiveAndHideText(searchRoot, "TitleText", false);
            SetChildActiveAndHideText(searchRoot, "ValueText", false);
            SetChildActiveAndHideText(searchRoot, "StateText", false);

            // 4. Thanh Máu (HealthRow -> HealthBarBackground -> HealthBarFill)
            Transform healthRow = searchRoot.Find("HealthRow");
            if (healthRow != null)
            {
                RectTransform hrRt = healthRow.GetComponent<RectTransform>();
                if (hrRt != null)
                {
                    Undo.RecordObject(hrRt, "Update HealthRow RectTransform");
                    hrRt.anchorMin = Vector2.zero;
                    hrRt.anchorMax = Vector2.one;
                    hrRt.anchoredPosition = Vector2.zero;
                    hrRt.sizeDelta = Vector2.zero;
                }

                SetChildActiveAndHideText(healthRow, "HealthLabel", false);
                SetChildActiveAndHideText(healthRow, "HealthValue", false);

                Transform healthBarBg = healthRow.Find("HealthBarBackground");
                if (healthBarBg != null)
                {
                    RectTransform hBgRt = healthBarBg.GetComponent<RectTransform>();
                    if (hBgRt != null)
                    {
                        Undo.RecordObject(hBgRt, "Update HealthBarBackground RectTransform");
                        hBgRt.anchorMin = new Vector2(0f, 0f);
                        hBgRt.anchorMax = new Vector2(0f, 0f);
                        hBgRt.pivot = new Vector2(0f, 0f);
                        hBgRt.anchoredPosition = new Vector2(44f, 38f);
                        hBgRt.sizeDelta = new Vector2(250f, 14f);
                    }

                    Sprite trackSpr = AssetDatabase.LoadAssetAtPath<Sprite>(BarTrackBgPath);
                    Sprite fillSpr = AssetDatabase.LoadAssetAtPath<Sprite>(BarFillPath);

                    Image hBgImg = healthBarBg.GetComponent<Image>();
                    if (hBgImg != null)
                    {
                        Undo.RecordObject(hBgImg, "Update HealthBarBackground Image");
                        if (trackSpr != null)
                        {
                            hBgImg.sprite = trackSpr;
                            hBgImg.type = Image.Type.Sliced;
                        }
                        hBgImg.color = new Color(0.04f, 0.09f, 0.16f, 0.88f);
                        hBgImg.raycastTarget = false;
                    }

                    Transform healthFill = healthBarBg.Find("HealthBarFill");
                    if (healthFill != null)
                    {
                        Image hFillImg = healthFill.GetComponent<Image>();
                        if (hFillImg != null)
                        {
                            Undo.RecordObject(hFillImg, "Update HealthBarFill Image");
                            if (fillSpr != null)
                            {
                                hFillImg.sprite = fillSpr;
                            }
                            hFillImg.type = Image.Type.Filled;
                            hFillImg.fillMethod = Image.FillMethod.Horizontal;
                            hFillImg.fillOrigin = 0;
                            hFillImg.color = HealthFillEmerald;
                            hFillImg.raycastTarget = false;
                        }
                    }
                }
            }

            // 5. Thanh Thể Lực (BarBackground -> BarFill)
            Transform staminaBarBg = searchRoot.Find("BarBackground");
            if (staminaBarBg != null)
            {
                RectTransform sBgRt = staminaBarBg.GetComponent<RectTransform>();
                if (sBgRt != null)
                {
                    Undo.RecordObject(sBgRt, "Update BarBackground RectTransform");
                    sBgRt.anchorMin = new Vector2(0f, 0f);
                    sBgRt.anchorMax = new Vector2(0f, 0f);
                    sBgRt.pivot = new Vector2(0f, 0f);
                    sBgRt.anchoredPosition = new Vector2(44f, 14f);
                    sBgRt.sizeDelta = new Vector2(250f, 10f);
                }

                Sprite sTrackSpr = AssetDatabase.LoadAssetAtPath<Sprite>(BarTrackBgPath);
                Sprite sFillSpr = AssetDatabase.LoadAssetAtPath<Sprite>(BarFillPath);

                Image sBgImg = staminaBarBg.GetComponent<Image>();
                if (sBgImg != null)
                {
                    Undo.RecordObject(sBgImg, "Update BarBackground Image");
                    if (sTrackSpr != null)
                    {
                        sBgImg.sprite = sTrackSpr;
                        sBgImg.type = Image.Type.Sliced;
                    }
                    sBgImg.color = new Color(0.04f, 0.09f, 0.16f, 0.88f);
                    sBgImg.raycastTarget = false;
                }

                Transform staminaFill = staminaBarBg.Find("BarFill");
                if (staminaFill != null)
                {
                    Image sFillImg = staminaFill.GetComponent<Image>();
                    if (sFillImg != null)
                    {
                        Undo.RecordObject(sFillImg, "Update BarFill Image");
                        if (sFillSpr != null)
                        {
                            sFillImg.sprite = sFillSpr;
                        }
                        sFillImg.type = Image.Type.Filled;
                        sFillImg.fillMethod = Image.FillMethod.Horizontal;
                        sFillImg.fillOrigin = 0;
                        sFillImg.color = StaminaFillCyan;
                        sFillImg.raycastTarget = false;
                    }
                }
            }

            // 6. Tạo hoặc cập nhật Tactical_HUD_Overlay (Khung cắt góc + Icon HP + Icon Stamina)
            BuildTacticalOverlayAndIcons(searchRoot, healthRow);

            EditorUtility.SetDirty(staminaHud);
        }

        private static void BuildTacticalOverlayAndIcons(Transform vitalsRoot, Transform healthRow)
        {
            Sprite hpSprite = AssetDatabase.LoadAssetAtPath<Sprite>(HpIconPath);
            Sprite staminaSprite = AssetDatabase.LoadAssetAtPath<Sprite>(StaminaIconPath);

            // Tạo Tactical_Frame_Accents trên vitalsRoot
            Transform frameAccentsTrans = vitalsRoot.Find("Tactical_Frame_Accents");
            GameObject frameAccentsObj;
            if (frameAccentsTrans != null)
            {
                frameAccentsObj = frameAccentsTrans.gameObject;
            }
            else
            {
                frameAccentsObj = new GameObject("Tactical_Frame_Accents", typeof(RectTransform));
                Undo.RegisterCreatedObjectUndo(frameAccentsObj, "Create Tactical_Frame_Accents");
                frameAccentsObj.transform.SetParent(vitalsRoot, false);
            }

            RectTransform faRt = frameAccentsObj.GetComponent<RectTransform>();
            faRt.anchorMin = Vector2.zero;
            faRt.anchorMax = Vector2.one;
            faRt.pivot = new Vector2(0.5f, 0.5f);
            faRt.anchoredPosition = Vector2.zero;
            faRt.sizeDelta = Vector2.zero;

                // Góc cắt Chamfered Top-Left (Thanh ngang + Thanh dọc)
            CreateOrUpdateBar(
                frameAccentsObj.transform,
                "Corner_TL_H",
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 0f),
                new Vector2(28f, 2.5f),
                AccentMintColor);

            CreateOrUpdateBar(
                frameAccentsObj.transform,
                "Corner_TL_V",
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 0f),
                new Vector2(3f, 22f),
                AccentMintColor);

            // Góc cắt Bottom-Right (Thanh ngang + Thanh dọc Cyan)
            CreateOrUpdateBar(
                frameAccentsObj.transform,
                "Corner_BR_H",
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 0f),
                new Vector2(24f, 2f),
                AccentCyanSolid);

            CreateOrUpdateBar(
                frameAccentsObj.transform,
                "Corner_BR_V",
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 0f),
                new Vector2(2.5f, 16f),
                AccentCyanSolid);

            // Icon HP: Đặt trong healthRow (để ẩn tự động khi ở phe Infected giống HealthBar)
            Transform hpParent = healthRow != null ? healthRow : vitalsRoot;
            CreateOrUpdateIcon(
                hpParent,
                "Icon_HP",
                hpSprite,
                new Vector2(22f, 45f),
                new Vector2(22f, 22f),
                HealthFillEmerald);

            // Icon Stamina: Đặt trong vitalsRoot (ngang hàng với BarBackground y=14, h=10 -> center y=19)
            CreateOrUpdateIcon(
                vitalsRoot,
                "Icon_Stamina",
                staminaSprite,
                new Vector2(22f, 19f),
                new Vector2(20f, 20f),
                StaminaFillCyan);
        }

        private static void CreateOrUpdateBar(
            Transform parent,
            string name,
            Vector2 anchor,
            Vector2 pivot,
            Vector2 anchoredPos,
            Vector2 size,
            Color color)
        {
            Transform child = parent.Find(name);
            GameObject obj;
            if (child != null)
            {
                obj = child.gameObject;
            }
            else
            {
                obj = new GameObject(name, typeof(RectTransform));
                Undo.RegisterCreatedObjectUndo(obj, $"Create {name}");
                obj.transform.SetParent(parent, false);
            }

            RectTransform rt = obj.GetComponent<RectTransform>();
            Undo.RecordObject(rt, $"Update {name} RectTransform");
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Image img = obj.GetComponent<Image>();
            if (img == null) img = Undo.AddComponent<Image>(obj);
            else Undo.RecordObject(img, $"Update {name} Image");
            img.color = color;
            img.raycastTarget = false;
        }

        private static void CreateOrUpdateIcon(
            Transform parent,
            string name,
            Sprite sprite,
            Vector2 centerPosFromBottomLeft,
            Vector2 size,
            Color tintColor)
        {
            Transform child = parent.Find(name);
            GameObject obj;
            if (child != null)
            {
                obj = child.gameObject;
            }
            else
            {
                obj = new GameObject(name, typeof(RectTransform));
                Undo.RegisterCreatedObjectUndo(obj, $"Create {name}");
                obj.transform.SetParent(parent, false);
            }

            RectTransform rt = obj.GetComponent<RectTransform>();
            Undo.RecordObject(rt, $"Update {name} RectTransform");
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = centerPosFromBottomLeft;
            rt.sizeDelta = size;

            Image img = obj.GetComponent<Image>();
            if (img == null) img = Undo.AddComponent<Image>(obj);
            else Undo.RecordObject(img, $"Update {name} Image");
            img.sprite = sprite;
            img.color = tintColor;
            img.preserveAspect = true;
            img.raycastTarget = false;
        }

        private static void SetChildActiveAndHideText(Transform parent, string childName, bool active)
        {
            if (parent == null) return;
            Transform child = parent.Find(childName);
            if (child == null) return;

            if (!active)
            {
                TMP_Text tmp = child.GetComponent<TMP_Text>();
                if (tmp != null)
                {
                    Undo.RecordObject(tmp, $"Hide {childName} TMP_Text");
                    tmp.enabled = false;
                    tmp.fontSize = 0f;
                    tmp.alpha = 0f;
                    Color c = tmp.color;
                    c.a = 0f;
                    tmp.color = c;
                    tmp.text = string.Empty;
                }

                Image img = child.GetComponent<Image>();
                if (img != null)
                {
                    Undo.RecordObject(img, $"Hide {childName} Image");
                    img.enabled = false;
                    Color ic = img.color;
                    ic.a = 0f;
                    img.color = ic;
                }
            }

            if (child.gameObject.activeSelf != active)
            {
                Undo.RecordObject(child.gameObject, $"Set {childName} Active {active}");
                child.gameObject.SetActive(active);
            }
        }
    }
}
#endif
