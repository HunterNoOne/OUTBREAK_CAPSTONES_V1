#if UNITY_EDITOR
using OUTBREAK.Lobby.QuizBattle;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Editor.UIBuilders
{
    /// <summary>
    /// Builds the Full-Screen Age of War x Quiz Battle prefab (70% Battlefield / 30% Command & Compact Quiz Popup).
    /// Menu: Outbreak/UI Builders/Create Quiz Battle Modal Prefab
    /// </summary>
    public static class QuizBattleUIBuilder
    {
        private const string PrefabPath = "Assets/Prefabs/UI/Panel_QuizBattle.prefab";
        private const string HeaderFontPath = "Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Roboto-Bold SDF.asset";
        private const string BodyFontPath = "Assets/Fonts/Nunito-VariableFont_wght SDF.asset";

        [MenuItem("Outbreak/UI Builders/Create Quiz Battle Modal Prefab", false, 30)]
        public static void CreatePrefab()
        {
            var headerFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(HeaderFontPath);
            var bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BodyFontPath) ?? headerFont;

            var sprFrame = Resources.Load<Sprite>("UI/spr_panel_glass_neon");
            var sprCyan = Resources.Load<Sprite>("UI/spr_panel_slot_cyan");
            var sprSlate = Resources.Load<Sprite>("UI/spr_panel_slot_slate");
            var sprOrange = Resources.Load<Sprite>("UI/spr_panel_slot_orange");

            var root = new GameObject("Panel_QuizBattle", typeof(RectTransform), typeof(Image));
            Stretch(root.GetComponent<RectTransform>());
            root.GetComponent<Image>().color = new Color(0.02f, 0.04f, 0.07f, 0.92f);

            var controller = root.AddComponent<QuizBattleController>();
            var visuals = root.AddComponent<QuizBattleArenaVisuals>();

            // Full-Screen Frame
            var card = CreatePanel("Card_Frame", root.transform, sprFrame, new Color(0.04f, 0.09f, 0.15f, 0.98f));
            SetRect(card.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, new Vector2(18f, 18f), new Vector2(-18f, -18f));

            // Header
            var header = CreateText("Txt_Header", card.transform, "OUTBREAK // AGE OF WAR QUIZ", headerFont, 24f, new Color(0f, 0.92f, 1f));
            SetRect(header.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(22, -52), new Vector2(-80, -10));
            var btnClose = CreateButton("Btn_Close", card.transform, "X", headerFont, sprSlate, new Color(0.9f, 0.25f, 0.3f));
            SetRect(btnClose.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-58, -50), new Vector2(-16, -10));

            // 1. Setup View
            var setupView = CreateEmpty("View_Setup", card.transform);
            SetRect(setupView.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, new Vector2(36, 60), new Vector2(-36, -64));
            var setupLayout = setupView.AddComponent<VerticalLayoutGroup>();
            setupLayout.spacing = 16f;
            setupLayout.childAlignment = TextAnchor.MiddleCenter;
            setupLayout.childControlHeight = false;
            setupLayout.childControlWidth = false;

            var btnBotEasy = CreateButton("Btn_BotEasy", setupView.transform, "SOLO VS BOT (EASY)", headerFont, sprCyan, Color.white, 360, 56);
            var btnBotMed = CreateButton("Btn_BotMedium", setupView.transform, "SOLO VS BOT (MEDIUM)", headerFont, sprCyan, Color.white, 360, 56);
            var btnBotHard = CreateButton("Btn_BotHard", setupView.transform, "SOLO VS BOT (HARD)", headerFont, sprOrange, Color.white, 360, 56);
            var btnPvp = CreateButton("Btn_StartPvP", setupView.transform, "1V1 ROOM PVP", headerFont, sprSlate, Color.white, 360, 56);

            // 2. Battle View (70% Battlefield + 30% Command Bar / Compact Quiz Popup)
            var battleView = CreateEmpty("View_Battle", card.transform);
            SetRect(battleView.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, new Vector2(20, 44), new Vector2(-20, -58));

            // Top HUD Bar (Base HP + XP Bars + Match Timer)
            var hudBar = CreateBorderedBox("HUD_TopBar", battleView.transform, sprSlate, new Color(0.06f, 0.12f, 0.20f, 0.96f), new Color(0f, 0.85f, 1f, 0.55f));
            SetRect(hudBar.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -78), Vector2.zero);

            var txtSelf = CreateText("Txt_SelfStats", hudBar.transform, "YOU (LEVEL 1) | HP 350/350 | 30 BP | 0 XP", headerFont, 16f, new Color(0.2f, 0.98f, 0.68f));
            SetRect(txtSelf.rectTransform, new Vector2(0, 0.54f), new Vector2(0.43f, 1), new Vector2(14, 0), new Vector2(0, -4));
            var (imgSelfHp, imgSelfXp) = CreateHpXpBars("Self_Bars", hudBar.transform, new Vector2(0, 0), new Vector2(0.43f, 0.52f), new Vector2(14, 8), new Vector2(-6, -4), new Color(0.14f, 0.92f, 0.52f), false);

            var txtTimer = CreateText("Txt_MatchTimer", hudBar.transform, "03:00", headerFont, 26f, Color.white);
            txtTimer.alignment = TextAlignmentOptions.Center;
            SetRect(txtTimer.rectTransform, new Vector2(0.43f, 0), new Vector2(0.57f, 1), Vector2.zero, Vector2.zero);

            var txtOpp = CreateText("Txt_OppStats", hudBar.transform, "BOT (LV.1) | HP 350/350", headerFont, 16f, new Color(1f, 0.45f, 0.45f));
            txtOpp.alignment = TextAlignmentOptions.Right;
            SetRect(txtOpp.rectTransform, new Vector2(0.57f, 0.54f), new Vector2(1, 1), Vector2.zero, new Vector2(-14, -4));
            var (imgOppHp, imgOppXp) = CreateHpXpBars("Opp_Bars", hudBar.transform, new Vector2(0.57f, 0), new Vector2(1, 0.52f), new Vector2(6, 8), new Vector2(-14, -4), new Color(0.96f, 0.27f, 0.34f), true);

            // 70% BATTLEFIELD (Sky Falling Cards + Ground Lane + Left/Right Bases + Turrets)
            var battlefield = CreateBorderedBox("Battlefield_70", battleView.transform, sprSlate, new Color(0.03f, 0.08f, 0.14f, 0.97f), new Color(0f, 0.92f, 1f, 0.7f));
            battlefield.AddComponent<RectMask2D>();
            SetRect(battlefield.GetComponent<RectTransform>(), new Vector2(0, 0.16f), new Vector2(1, 1), new Vector2(0, 10), new Vector2(0, -86));

            // Sky zone for falling question cards
            var skyZone = CreateEmpty("Sky_DropZone", battlefield.transform);
            SetRect(skyZone.GetComponent<RectTransform>(), new Vector2(0, 0.32f), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            var skyHint = CreateText("Txt_SkyHint", skyZone.transform, "CLICK FALLING QUESTION CARDS TO EARN BP & XP", headerFont, 14f, new Color(1f, 0.88f, 0.4f, 0.55f));
            skyHint.alignment = TextAlignmentOptions.Top;
            SetRect(skyHint.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -28), new Vector2(0, -8));

            // Ground strip
            var groundStrip = CreatePanel("Ground_Floor", battlefield.transform, null, new Color(0.08f, 0.16f, 0.22f, 0.95f));
            SetRect(groundStrip.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(1, 0.32f), Vector2.zero, Vector2.zero);

            // Ground Lane (units march & fight here)
            var groundLane = CreateEmpty("Ground_BattleLane", groundStrip.transform);
            Stretch(groundLane.GetComponent<RectTransform>());

            // Left Base (YOU) + Turret
            var selfBaseGo = CreatePanel("Base_Self", battlefield.transform, Resources.Load<Sprite>("UI/QuizBattle/spr_base_self_closed"), Color.white);
            selfBaseGo.GetComponent<Image>().preserveAspect = true;
            SetRect(selfBaseGo.GetComponent<RectTransform>(), new Vector2(0, 0.04f), new Vector2(0, 0.04f), new Vector2(14, 0), new Vector2(190, 185));
            var selfTurret = CreatePanel("Turret_Self", selfBaseGo.transform, null, new Color(0f, 1f, 0.85f));
            SetRect(selfTurret.GetComponent<RectTransform>(), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-24, -6), new Vector2(24, 34));
            selfTurret.SetActive(false);

            // Right Base (BOT/RIVAL) + Turret
            var oppBaseGo = CreatePanel("Base_Opponent", battlefield.transform, Resources.Load<Sprite>("UI/QuizBattle/spr_base_enemy_closed"), Color.white);
            oppBaseGo.GetComponent<Image>().preserveAspect = true;
            SetRect(oppBaseGo.GetComponent<RectTransform>(), new Vector2(1, 0.04f), new Vector2(1, 0.04f), new Vector2(-190, 0), new Vector2(-14, 185));
            var oppTurret = CreatePanel("Turret_Opponent", oppBaseGo.transform, null, new Color(1f, 0.6f, 0.2f));
            SetRect(oppTurret.GetComponent<RectTransform>(), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-24, -6), new Vector2(24, 34));
            oppTurret.SetActive(false);

            // Special AoE Flash Overlay
            var specialFlash = CreatePanel("Special_Flash", battlefield.transform, null, new Color(0f, 0.95f, 1f, 0f));
            specialFlash.GetComponent<Image>().raycastTarget = false;
            Stretch(specialFlash.GetComponent<RectTransform>());
            specialFlash.SetActive(false);

            // Compact Quiz Popup (appears at bottom of battlefield when catching a card)
            var questionPopup = CreateBorderedBox("Compact_QuizPopup", battleView.transform, sprSlate, new Color(0.05f, 0.11f, 0.19f, 0.98f), new Color(1f, 0.82f, 0.25f, 0.9f));
            SetRect(questionPopup.GetComponent<RectTransform>(), new Vector2(0.08f, 0.17f), new Vector2(0.92f, 0.48f), Vector2.zero, Vector2.zero);
            var txtQTimer = CreateText("Txt_QTimer", questionPopup.transform, "15s", headerFont, 18f, new Color(1f, 0.82f, 0.2f));
            txtQTimer.alignment = TextAlignmentOptions.Right;
            SetRect(txtQTimer.rectTransform, new Vector2(0.85f, 1), new Vector2(1, 1), new Vector2(0, -30), new Vector2(-14, -4));
            var txtQuestion = CreateText("Txt_Question", questionPopup.transform, "Question...", bodyFont, 18f, Color.white);
            txtQuestion.textWrappingMode = TextWrappingModes.Normal;
            SetRect(txtQuestion.rectTransform, new Vector2(0, 0.56f), new Vector2(0.86f, 1), new Vector2(16, 4), new Vector2(-8, -8));

            var optGrid = CreateEmpty("Options_Grid", questionPopup.transform);
            SetRect(optGrid.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(1, 0.55f), new Vector2(14, 8), new Vector2(-14, -2));
            var grid = optGrid.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(700f, 52f);
            grid.spacing = new Vector2(16f, 8f);
            grid.childAlignment = TextAnchor.MiddleCenter;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;

            var optButtons = new Button[4];
            var optLabels = new TMP_Text[4];
            for (int i = 0; i < 4; i++)
            {
                optButtons[i] = CreateButton($"Btn_Opt{i}", optGrid.transform, $"Option {(char)('A' + i)}", bodyFont, sprSlate, Color.white, 700, 52);
                optLabels[i] = optButtons[i].GetComponentInChildren<TMP_Text>();
            }
            questionPopup.SetActive(false);

            // Bottom Command Bar (3 Units + Turret + Evolve + Special)
            var cmdBar = CreateBorderedBox("Command_Bar", battleView.transform, sprSlate, new Color(0.06f, 0.12f, 0.20f, 0.96f), new Color(0f, 0.85f, 1f, 0.55f));
            SetRect(cmdBar.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(1, 0.16f), Vector2.zero, Vector2.zero);
            var cmdLayout = cmdBar.AddComponent<HorizontalLayoutGroup>();
            cmdLayout.spacing = 14f;
            cmdLayout.padding = new RectOffset(14, 14, 8, 8);
            cmdLayout.childAlignment = TextAnchor.MiddleCenter;
            cmdLayout.childControlHeight = false;
            cmdLayout.childControlWidth = false;

            var btnNurse = CreateUnitButton("Btn_Unit_Nurse", cmdBar.transform, "NURSE\n25 BP (HEAL)", headerFont, sprCyan, Color.white, Resources.Load<Sprite>("UI/QuizBattle/spr_unit_nurse_walk_0"), 240, 74);
            var btnSoldier = CreateUnitButton("Btn_Unit_Soldier", cmdBar.transform, "SOLDIER\n35 BP (TANK)", headerFont, sprCyan, Color.white, Resources.Load<Sprite>("UI/QuizBattle/spr_unit_soldier_walk_0"), 240, 74);
            var btnOutbreak = CreateUnitButton("Btn_Unit_Outbreak", cmdBar.transform, "OUTBREAK\n50 BP (DPS)", headerFont, sprOrange, Color.white, Resources.Load<Sprite>("UI/QuizBattle/spr_unit_outbreak_walk_0"), 240, 74);
            var btnTurret = CreateButton("Btn_Upgrade_Turret", cmdBar.transform, "TURRET LV.1\n45 BP", headerFont, sprSlate, new Color(0.3f, 0.9f, 1f), 220, 74);
            var btnEvolve = CreateButton("Btn_Evolve_Age", cmdBar.transform, "LEVEL UP 2\n0/120 XP", headerFont, sprOrange, new Color(1f, 0.85f, 0.25f), 220, 74);
            var btnSpecial = CreateButton("Btn_Special", cmdBar.transform, "BIO-SANITIZE\nREADY", headerFont, sprSlate, new Color(0.85f, 0.4f, 1f), 220, 74);

            // 3. Result View
            var resultView = CreateEmpty("View_Result", card.transform);
            SetRect(resultView.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, new Vector2(40, 60), new Vector2(-40, -64));
            var resLayout = resultView.AddComponent<VerticalLayoutGroup>();
            resLayout.spacing = 16f;
            resLayout.childAlignment = TextAnchor.MiddleCenter;
            resLayout.childControlHeight = false;
            resLayout.childControlWidth = false;
            var txtResTitle = CreateText("Txt_ResultTitle", resultView.transform, "VICTORY", headerFont, 36f, new Color(0f, 1f, 0.65f));
            txtResTitle.rectTransform.sizeDelta = new Vector2(440, 54);
            txtResTitle.alignment = TextAlignmentOptions.Center;
            var txtResSummary = CreateText("Txt_ResultSummary", resultView.transform, "Summary", bodyFont, 20f, Color.white);
            txtResSummary.rectTransform.sizeDelta = new Vector2(560, 120);
            txtResSummary.alignment = TextAlignmentOptions.Center;
            var btnPlayAgain = CreateButton("Btn_PlayAgain", resultView.transform, "PLAY AGAIN", headerFont, sprCyan, Color.white, 260, 52);

            // Status Bar
            var txtStatus = CreateText("Txt_Status", card.transform, "Ready", bodyFont, 15f, new Color(0.8f, 0.92f, 1f));
            txtStatus.alignment = TextAlignmentOptions.Center;
            SetRect(txtStatus.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(20, 8), new Vector2(-20, 38));

            // Wire Controller
            var soCtrl = new SerializedObject(controller);
            soCtrl.FindProperty("modalRoot").objectReferenceValue = root;
            soCtrl.FindProperty("setupView").objectReferenceValue = setupView;
            soCtrl.FindProperty("battleView").objectReferenceValue = battleView;
            soCtrl.FindProperty("resultView").objectReferenceValue = resultView;
            soCtrl.FindProperty("btnStartBotEasy").objectReferenceValue = btnBotEasy;
            soCtrl.FindProperty("btnStartBotMedium").objectReferenceValue = btnBotMed;
            soCtrl.FindProperty("btnStartBotHard").objectReferenceValue = btnBotHard;
            soCtrl.FindProperty("btnStartPvp").objectReferenceValue = btnPvp;
            soCtrl.FindProperty("btnClose").objectReferenceValue = btnClose;
            soCtrl.FindProperty("txtMatchTimer").objectReferenceValue = txtTimer;
            soCtrl.FindProperty("txtSelfStats").objectReferenceValue = txtSelf;
            soCtrl.FindProperty("txtOpponentStats").objectReferenceValue = txtOpp;
            soCtrl.FindProperty("imgSelfHpFill").objectReferenceValue = imgSelfHp;
            soCtrl.FindProperty("imgSelfXpFill").objectReferenceValue = imgSelfXp;
            soCtrl.FindProperty("imgOpponentHpFill").objectReferenceValue = imgOppHp;
            soCtrl.FindProperty("imgOpponentXpFill").objectReferenceValue = imgOppXp;
            soCtrl.FindProperty("txtStatus").objectReferenceValue = txtStatus;
            soCtrl.FindProperty("questionPopup").objectReferenceValue = questionPopup;
            soCtrl.FindProperty("txtQuestionTimer").objectReferenceValue = txtQTimer;
            soCtrl.FindProperty("txtQuestion").objectReferenceValue = txtQuestion;
            SetArray(soCtrl.FindProperty("optionButtons"), optButtons);
            SetArray(soCtrl.FindProperty("optionLabels"), optLabels);
            soCtrl.FindProperty("btnSpawnNurse").objectReferenceValue = btnNurse;
            soCtrl.FindProperty("btnSpawnSoldier").objectReferenceValue = btnSoldier;
            soCtrl.FindProperty("btnSpawnOutbreak").objectReferenceValue = btnOutbreak;
            soCtrl.FindProperty("btnUpgradeTurret").objectReferenceValue = btnTurret;
            soCtrl.FindProperty("txtTurretBtn").objectReferenceValue = btnTurret.GetComponentInChildren<TMP_Text>();
            soCtrl.FindProperty("btnEvolveAge").objectReferenceValue = btnEvolve;
            soCtrl.FindProperty("txtEvolveBtn").objectReferenceValue = btnEvolve.GetComponentInChildren<TMP_Text>();
            soCtrl.FindProperty("btnSpecial").objectReferenceValue = btnSpecial;
            soCtrl.FindProperty("txtSpecialBtn").objectReferenceValue = btnSpecial.GetComponentInChildren<TMP_Text>();
            soCtrl.FindProperty("txtResultTitle").objectReferenceValue = txtResTitle;
            soCtrl.FindProperty("txtResultSummary").objectReferenceValue = txtResSummary;
            soCtrl.FindProperty("btnPlayAgain").objectReferenceValue = btnPlayAgain;
            soCtrl.ApplyModifiedPropertiesWithoutUndo();

            // Wire Visuals
            var soVis = new SerializedObject(visuals);
            soVis.FindProperty("controller").objectReferenceValue = controller;
            soVis.FindProperty("skyDropZone").objectReferenceValue = skyZone.GetComponent<RectTransform>();
            soVis.FindProperty("groundLane").objectReferenceValue = groundLane.GetComponent<RectTransform>();
            soVis.FindProperty("imgSelfBase").objectReferenceValue = selfBaseGo.GetComponent<Image>();
            soVis.FindProperty("imgOpponentBase").objectReferenceValue = oppBaseGo.GetComponent<Image>();
            soVis.FindProperty("selfTurretIcon").objectReferenceValue = selfTurret;
            soVis.FindProperty("opponentTurretIcon").objectReferenceValue = oppTurret;
            soVis.FindProperty("specialFlashOverlay").objectReferenceValue = specialFlash.GetComponent<Image>();
            soVis.FindProperty("cardFont").objectReferenceValue = headerFont;
            soVis.ApplyModifiedPropertiesWithoutUndo();

            EnsureFolder("Assets/Prefabs/UI");
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"<color=#00FFA3>[QuizBattleUIBuilder] Created Age of War Quiz Battle prefab at {PrefabPath}</color>");
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs/UI")) AssetDatabase.CreateFolder("Assets/Prefabs", "UI");
        }

        private static GameObject CreateEmpty(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static GameObject CreateBorderedBox(string name, Transform parent, Sprite sprite, Color fillColor, Color borderColor)
        {
            var go = CreatePanel(name, parent, sprite, fillColor);
            var outline = go.AddComponent<Outline>();
            outline.effectColor = borderColor;
            outline.effectDistance = new Vector2(2f, -2f);
            return go;
        }

        private static (Image hpFill, Image xpFill) CreateHpXpBars(
            string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax, Color hpColor, bool rightToLeft)
        {
            var box = CreateEmpty(name, parent);
            SetRect(box.GetComponent<RectTransform>(), anchorMin, anchorMax, offsetMin, offsetMax);

            var hpBg = CreatePanel("HP_Bg", box.transform, null, new Color(0.08f, 0.12f, 0.18f, 1f));
            SetRect(hpBg.GetComponent<RectTransform>(), new Vector2(0, 0.36f), new Vector2(1, 1f), Vector2.zero, Vector2.zero);
            var hpFillGo = CreatePanel("HP_Fill", hpBg.transform, null, hpColor);
            Stretch(hpFillGo.GetComponent<RectTransform>());
            var hpFill = hpFillGo.GetComponent<Image>();
            hpFill.type = Image.Type.Filled;
            hpFill.fillMethod = Image.FillMethod.Horizontal;
            hpFill.fillOrigin = rightToLeft ? (int)Image.OriginHorizontal.Right : (int)Image.OriginHorizontal.Left;
            hpFill.fillAmount = 1f;

            var xpBg = CreatePanel("XP_Bg", box.transform, null, new Color(0.06f, 0.10f, 0.15f, 1f));
            SetRect(xpBg.GetComponent<RectTransform>(), new Vector2(0, 0f), new Vector2(1, 0.28f), Vector2.zero, Vector2.zero);
            var xpFillGo = CreatePanel("XP_Fill", xpBg.transform, null, new Color(1f, 0.82f, 0.2f, 1f));
            Stretch(xpFillGo.GetComponent<RectTransform>());
            var xpFill = xpFillGo.GetComponent<Image>();
            xpFill.type = Image.Type.Filled;
            xpFill.fillMethod = Image.FillMethod.Horizontal;
            xpFill.fillOrigin = rightToLeft ? (int)Image.OriginHorizontal.Right : (int)Image.OriginHorizontal.Left;
            xpFill.fillAmount = 0f;

            return (hpFill, xpFill);
        }

        private static GameObject CreatePanel(string name, Transform parent, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            img.color = color;
            return go;
        }

        private static TMP_Text CreateText(string name, Transform parent, string text, TMP_FontAsset font, float size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<TextMeshProUGUI>();
            t.text = text;
            if (font != null) t.font = font;
            t.fontSize = size;
            t.color = color;
            return t;
        }

        private static Button CreateUnitButton(string name, Transform parent, string label, TMP_FontAsset font, Sprite bg, Color tint, Sprite icon, float w, float h)
        {
            var btn = CreateButton(name, parent, label, font, bg, tint, w, h);
            if (icon == null) return btn;

            var lbl = btn.GetComponentInChildren<TMP_Text>();
            if (lbl != null)
            {
                lbl.alignment = TextAlignmentOptions.MidlineLeft;
                SetRect(lbl.rectTransform, Vector2.zero, Vector2.one, new Vector2(68f, 4f), new Vector2(-8f, -4f));
            }

            var iconGo = CreatePanel("Icon", btn.transform, icon, Color.white);
            var img = iconGo.GetComponent<Image>();
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.raycastTarget = false;
            SetRect(iconGo.GetComponent<RectTransform>(), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(8f, -28f), new Vector2(64f, 28f));
            return btn;
        }

        private static Button CreateButton(string name, Transform parent, string label, TMP_FontAsset font, Sprite sprite, Color tint, float w = 0, float h = 0)
        {
            var go = CreatePanel(name, parent, sprite, tint);
            if (w > 0 && h > 0) go.GetComponent<RectTransform>().sizeDelta = new Vector2(w, h);
            var btn = go.AddComponent<Button>();
            var txt = CreateText("Label", go.transform, label, font, 15f, Color.white);
            txt.alignment = TextAlignmentOptions.Center;
            Stretch(txt.rectTransform);
            return btn;
        }

        private static void Stretch(RectTransform rt) => SetRect(rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        private static void SetRect(RectTransform rt, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        private static void SetArray(SerializedProperty prop, Object[] values)
        {
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
#endif
