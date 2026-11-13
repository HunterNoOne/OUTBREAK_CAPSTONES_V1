using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using OUTBREAK.Game; // Namespace chứa PlayerStatusHUD

namespace OUTBREAK.Editor
{
    public class SetupPlayerStatusHUD : EditorWindow
    {
        [MenuItem("Outbreak/Items & Crafting/Create Player Status HUD")]
        public static void CreateHUD()
        {
            // 1. Tạo Canvas
            GameObject canvasGO = new GameObject("PlayerStatusCanvas");
            Canvas canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            
            CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            
            canvasGO.AddComponent<GraphicRaycaster>();

            // 2. Tạo Component HUD chính
            PlayerStatusHUD hudComponent = canvasGO.AddComponent<PlayerStatusHUD>();

            // 3. Tạo Panel Sát thương (Hình Donut ở giữa dưới)
            GameObject damagePanelGO = CreatePanel("DamagePanel", canvasGO.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -220));
            SetRectTransform(damagePanelGO.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(200, 200));
            damagePanelGO.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -220);
            hudComponent.damagePanel = damagePanelGO;
            
            // Tìm sprite tròn có sẵn của Unity
            Sprite circleSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

            // Thanh nền sát thương (vòng tròn ngoài)
            GameObject damageBgGO = new GameObject("DamageBarBackground");
            damageBgGO.transform.SetParent(damagePanelGO.transform, false);
            Image damageBg = damageBgGO.AddComponent<Image>();
            damageBg.sprite = circleSprite;
            damageBg.color = new Color(0.2f, 0.2f, 0.2f, 0.8f);
            SetRectTransform(damageBgGO.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(180, 180));

            // Thanh Fill sát thương (vòng tròn chạy % )
            GameObject damageFillGO = new GameObject("DamageBarFill");
            damageFillGO.transform.SetParent(damageBgGO.transform, false);
            Image damageFill = damageFillGO.AddComponent<Image>();
            damageFill.sprite = circleSprite;
            damageFill.color = Color.green;
            damageFill.type = Image.Type.Filled;
            damageFill.fillMethod = Image.FillMethod.Radial360;
            damageFill.fillOrigin = (int)Image.Origin360.Bottom; // Bắt đầu từ dưới cùng
            damageFill.fillAmount = 0f;
            SetRectTransform(damageFillGO.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(180, 180));
            hudComponent.damageBarFill = damageFill; // Assign reference

            // Lỗ hổng ở giữa để tạo thành hình Donut
            GameObject damageHoleGO = new GameObject("DamageBarHole");
            damageHoleGO.transform.SetParent(damageBgGO.transform, false);
            Image damageHole = damageHoleGO.AddComponent<Image>();
            damageHole.sprite = circleSprite;
            damageHole.color = new Color(0.1f, 0.1f, 0.1f, 1f); // Màu nền tối
            SetRectTransform(damageHoleGO.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(140, 140));

            // --- Icon trạng thái ở giữa (Center State Icon) ---
            GameObject centerIconGO = new GameObject("CenterStateIcon");
            centerIconGO.transform.SetParent(damageHoleGO.transform, false);
            Image centerIcon = centerIconGO.AddComponent<Image>();
            centerIcon.color = Color.clear; // Ẩn ban đầu, code sẽ đổi màu/sprite sau
            // Kích thước bằng một nửa lỗ Donut, nằm mờ phía sau text
            SetRectTransform(centerIconGO.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(80, 80));
            hudComponent.centerStateIcon = centerIcon; // Assign reference

            // Chữ hiển thị % sát thương (nằm đè lên trên Icon)
            GameObject damageTextGO = new GameObject("DamagePercentageText");
            damageTextGO.transform.SetParent(damageHoleGO.transform, false);
            TextMeshProUGUI damageText = damageTextGO.AddComponent<TextMeshProUGUI>();
            damageText.text = "0%";
            damageText.alignment = TextAlignmentOptions.Center;
            damageText.color = Color.white;
            damageText.fontSize = 40;
            damageText.fontStyle = FontStyles.Bold;
            SetRectTransform(damageTextGO.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(140, 140));
            hudComponent.damagePercentageText = damageText; // Assign reference

            // 4. Tạo Panel Bệnh tật — góc trái-dưới màn hình, kích thước nhỏ (32px = 1/4 gốc)
            GameObject diseasePanelGO = CreatePanel("DiseasePanel", canvasGO.transform, new Vector2(0f, 0f), new Vector2(24, 24));
            SetRectTransform(diseasePanelGO.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(32, 32));
            diseasePanelGO.GetComponent<RectTransform>().pivot = new Vector2(0f, 0f);
            diseasePanelGO.GetComponent<RectTransform>().anchoredPosition = new Vector2(24, 24);
            hudComponent.diseasePanel = diseasePanelGO;
            
            // Icon Bệnh
            GameObject diseaseIconGO = new GameObject("DiseaseIcon");
            diseaseIconGO.transform.SetParent(diseasePanelGO.transform, false);
            Image diseaseIcon = diseaseIconGO.AddComponent<Image>();
            diseaseIcon.color = Color.clear; // Ẩn ban đầu
            diseaseIcon.preserveAspect = true;
            SetRectTransform(diseaseIconGO.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(32, 32));
            hudComponent.diseaseIcon = diseaseIcon; // Assign reference

            // Tên Bệnh
            GameObject diseaseNameGO = new GameObject("DiseaseNameText");
            diseaseNameGO.transform.SetParent(diseasePanelGO.transform, false);
            TextMeshProUGUI diseaseNameText = diseaseNameGO.AddComponent<TextMeshProUGUI>();
            diseaseNameText.text = "";
            diseaseNameText.alignment = TextAlignmentOptions.Top;
            diseaseNameText.color = Color.white;
            diseaseNameGO.SetActive(false);
            SetRectTransform(diseaseNameGO.GetComponent<RectTransform>(), new Vector2(0.5f, -0.2f), new Vector2(200, 30));
            hudComponent.diseaseNameText = diseaseNameText; // Assign reference
            hudComponent.showHealthyStatusIcon = true;
            hudComponent.statusIconSize = 32f;
            hudComponent.statusIconOffset = new Vector2(24f, 24f);
            hudComponent.useDamageStatusStages = true;
            hudComponent.weaknessStagePercent = 25f;
            hudComponent.bleedingStagePercent = 50f;
            hudComponent.paralysisStagePercent = 75f;
            hudComponent.healthyStatusIcon = LoadDiseaseIcon("None");
            hudComponent.weaknessStatusIcon = LoadDiseaseIcon("Weakness");
            hudComponent.paralysisStatusIcon = LoadDiseaseIcon("Paralysis");
            hudComponent.bleedingStatusIcon = LoadDiseaseIcon("Bleeding");
            hudComponent.frenzyStatusIcon = LoadDiseaseIcon("Frenzy");
            hudComponent.diseaseDatabase = new System.Collections.Generic.List<PlayerStatusHUD.DiseaseUIDefinition>
            {
                new PlayerStatusHUD.DiseaseUIDefinition
                {
                    disease = DiseaseType.None,
                    displayName = "Khỏe mạnh",
                    icon = hudComponent.healthyStatusIcon
                },
                new PlayerStatusHUD.DiseaseUIDefinition
                {
                    disease = DiseaseType.Weakness,
                    displayName = "Suy nhược",
                    icon = hudComponent.weaknessStatusIcon
                },
                new PlayerStatusHUD.DiseaseUIDefinition
                {
                    disease = DiseaseType.Paralysis,
                    displayName = "Tê liệt",
                    icon = hudComponent.paralysisStatusIcon
                },
                new PlayerStatusHUD.DiseaseUIDefinition
                {
                    disease = DiseaseType.Bleeding,
                    displayName = "Chảy máu",
                    icon = hudComponent.bleedingStatusIcon
                },
                new PlayerStatusHUD.DiseaseUIDefinition
                {
                    disease = DiseaseType.Frenzy,
                    displayName = "Kích động",
                    icon = hudComponent.frenzyStatusIcon
                }
            };

            // 5. Tạo Panel Gục ngã (Incapacitation)
            GameObject incapPanelGO = CreatePanel("IncapacitationPanel", canvasGO.transform, new Vector2(0.5f, 0.8f), new Vector2(0, 0));
            incapPanelGO.SetActive(false); // Ẩn ban đầu
            hudComponent.incapacitatedBanner = incapPanelGO; // Assign reference

            // Banner Gục ngã
            GameObject incapBannerBgGO = new GameObject("BannerBackground");
            incapBannerBgGO.transform.SetParent(incapPanelGO.transform, false);
            Image incapBannerBg = incapBannerBgGO.AddComponent<Image>();
            incapBannerBg.color = new Color(1f, 0f, 0f, 0.5f);
            SetRectTransform(incapBannerBgGO.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(600, 100));

            // Chữ Gục ngã
            GameObject incapTitleGO = new GameObject("IncapTitle");
            incapTitleGO.transform.SetParent(incapPanelGO.transform, false);
            TextMeshProUGUI incapTitleText = incapTitleGO.AddComponent<TextMeshProUGUI>();
            incapTitleText.text = "BẠN ĐANG GỤC NGÃ!";
            incapTitleText.fontSize = 36;
            incapTitleText.alignment = TextAlignmentOptions.Center;
            incapTitleText.color = Color.red;
            SetRectTransform(incapTitleGO.GetComponent<RectTransform>(), new Vector2(0.5f, 0.8f), new Vector2(600, 50));

            // Thanh Fill Gục ngã
            GameObject incapFillBgGO = new GameObject("IncapTimerBg");
            incapFillBgGO.transform.SetParent(incapPanelGO.transform, false);
            Image incapFillBg = incapFillBgGO.AddComponent<Image>();
            incapFillBg.color = Color.black;
            SetRectTransform(incapFillBgGO.GetComponent<RectTransform>(), new Vector2(0.5f, 0.3f), new Vector2(500, 20));

            GameObject incapFillGO = new GameObject("IncapTimerFill");
            incapFillGO.transform.SetParent(incapFillBgGO.transform, false);
            Image incapFill = incapFillGO.AddComponent<Image>();
            incapFill.color = Color.yellow;
            incapFill.type = Image.Type.Filled;
            incapFill.fillMethod = Image.FillMethod.Horizontal;
            SetRectTransform(incapFillGO.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(500, 20));
            hudComponent.incapacitationTimerFill = incapFill; // Assign reference

            // Chữ đếm ngược
            GameObject incapTimerTextGO = new GameObject("IncapTimerText");
            incapTimerTextGO.transform.SetParent(incapPanelGO.transform, false);
            TextMeshProUGUI incapTimerText = incapTimerTextGO.AddComponent<TextMeshProUGUI>();
            incapTimerText.text = "30.0s";
            incapTimerText.alignment = TextAlignmentOptions.Center;
            incapTimerText.color = Color.white;
            SetRectTransform(incapTimerTextGO.GetComponent<RectTransform>(), new Vector2(0.5f, 0.3f), new Vector2(500, 20));
            hudComponent.incapacitationTimerText = incapTimerText; // Assign reference

            // Hoàn tất
            Selection.activeGameObject = canvasGO;
            Debug.Log("<color=green>Tạo thành công PlayerStatusCanvas!</color> Vui lòng kéo Icon các bệnh vào component PlayerStatusHUD.");
        }

        [MenuItem("Outbreak/Items & Crafting/Create Combat Status Canvas")]
        public static void CreateCombatStatusIconCanvas()
        {
            GameObject canvasGO = new GameObject("CombatStatusIconCanvas");
            Canvas canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;

            CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGO.AddComponent<GraphicRaycaster>();

            PlayerStatusHUD hudComponent = canvasGO.AddComponent<PlayerStatusHUD>();
            hudComponent.showHealthyStatusIcon = true;
            hudComponent.statusIconSize = 32f;
            hudComponent.statusIconOffset = new Vector2(24f, 24f);
            hudComponent.useDamageStatusStages = true;
            hudComponent.weaknessStagePercent = 25f;
            hudComponent.bleedingStagePercent = 50f;
            hudComponent.paralysisStagePercent = 75f;
            hudComponent.healthyStatusIcon = LoadDiseaseIcon("None");
            hudComponent.weaknessStatusIcon = LoadDiseaseIcon("Weakness");
            hudComponent.paralysisStatusIcon = LoadDiseaseIcon("Paralysis");
            hudComponent.bleedingStatusIcon = LoadDiseaseIcon("Bleeding");
            hudComponent.frenzyStatusIcon = LoadDiseaseIcon("Frenzy");

            GameObject diseasePanelGO = CreatePanel("DiseasePanel", canvasGO.transform, new Vector2(0f, 0f), hudComponent.statusIconOffset);
            RectTransform diseasePanelRect = diseasePanelGO.GetComponent<RectTransform>();
            diseasePanelRect.pivot = new Vector2(0f, 0f);
            diseasePanelRect.sizeDelta = new Vector2(hudComponent.statusIconSize, hudComponent.statusIconSize);
            hudComponent.diseasePanel = diseasePanelGO;

            GameObject diseaseIconGO = new GameObject("DiseaseIcon");
            diseaseIconGO.transform.SetParent(diseasePanelGO.transform, false);
            Image diseaseIcon = diseaseIconGO.AddComponent<Image>();
            diseaseIcon.enabled = false;
            diseaseIcon.color = Color.clear;
            diseaseIcon.preserveAspect = true;
            SetRectTransform(diseaseIconGO.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(hudComponent.statusIconSize, hudComponent.statusIconSize));
            hudComponent.diseaseIcon = diseaseIcon;

            GameObject diseaseNameGO = new GameObject("DiseaseNameText");
            diseaseNameGO.transform.SetParent(diseasePanelGO.transform, false);
            TextMeshProUGUI diseaseNameText = diseaseNameGO.AddComponent<TextMeshProUGUI>();
            diseaseNameText.text = "";
            diseaseNameText.alignment = TextAlignmentOptions.Left;
            diseaseNameText.color = Color.white;
            diseaseNameText.fontSize = 18;
            diseaseNameGO.SetActive(false);
            SetRectTransform(diseaseNameGO.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(180, 32));
            diseaseNameGO.GetComponent<RectTransform>().anchoredPosition = new Vector2(96, 0);
            hudComponent.diseaseNameText = diseaseNameText;

            hudComponent.diseaseDatabase = new System.Collections.Generic.List<PlayerStatusHUD.DiseaseUIDefinition>
            {
                new PlayerStatusHUD.DiseaseUIDefinition
                {
                    disease = DiseaseType.None,
                    displayName = "Khỏe mạnh",
                    icon = hudComponent.healthyStatusIcon
                },
                new PlayerStatusHUD.DiseaseUIDefinition
                {
                    disease = DiseaseType.Weakness,
                    displayName = "Suy nhược",
                    icon = hudComponent.weaknessStatusIcon
                },
                new PlayerStatusHUD.DiseaseUIDefinition
                {
                    disease = DiseaseType.Paralysis,
                    displayName = "Tê liệt",
                    icon = hudComponent.paralysisStatusIcon
                },
                new PlayerStatusHUD.DiseaseUIDefinition
                {
                    disease = DiseaseType.Bleeding,
                    displayName = "Chảy máu",
                    icon = hudComponent.bleedingStatusIcon
                },
                new PlayerStatusHUD.DiseaseUIDefinition
                {
                    disease = DiseaseType.Frenzy,
                    displayName = "Kích động",
                    icon = hudComponent.frenzyStatusIcon
                }
            };

            diseasePanelGO.SetActive(false);
            Selection.activeGameObject = canvasGO;
            Debug.Log("<color=green>Tạo thành công CombatStatusIconCanvas ở góc trái.</color> Gán sprite vào các field Status Icons trên PlayerStatusHUD nếu muốn đổi icon.");
        }

        private static Sprite LoadDiseaseIcon(string iconName)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Prefab/CombatProfile/{iconName}.jpeg");
        }

        private static GameObject CreatePanel(string name, Transform parent, Vector2 anchor, Vector2 anchoredPosition)
        {
            GameObject panel = new GameObject(name);
            panel.transform.SetParent(parent, false);
            RectTransform rect = panel.AddComponent<RectTransform>();
            SetRectTransform(rect, anchor, new Vector2(0, 0)); // Size 0 cho panel container
            rect.anchoredPosition = anchoredPosition;
            return panel;
        }

        private static void SetRectTransform(RectTransform rect, Vector2 anchor, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;
        }
    }
}
