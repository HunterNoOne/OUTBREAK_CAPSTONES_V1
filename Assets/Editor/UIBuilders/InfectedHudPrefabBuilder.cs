using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Editor
{
    public static class InfectedHudPrefabBuilder
    {
        public const string PrefabPath = "Assets/Resources/UI/InfectedAbilityHUD.prefab";
        private const string SlotFramePath = "Assets/UI/Infected V2/HUD UI Infected V2/Empty_Slot_Skill_Infected.png";

        [MenuItem("Outbreak/Infected/Rebuild Infected HUD Prefab")]
        public static void Build()
        {
            Directory.CreateDirectory("Assets/Resources/UI");
            AssetDatabase.Refresh();
            GameObject root = new GameObject("InfectedAbilityHUD", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup), typeof(InfectedAbilityHUD));
            root.layer = 5;
            try
            {
                Canvas canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 82;
                CanvasScaler scaler = root.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
                CanvasGroup group = root.GetComponent<CanvasGroup>();
                group.interactable = false;
                group.blocksRaycasts = false;
                RectTransform safe = Node("SafeArea", root.transform, Vector2.zero, Vector2.zero, Vector2.zero);
                Stretch(safe);
                RectTransform panel = Node("AbilityPanel", safe, new Vector2(-32f, 32f), new Vector2(664f, 242f), new Vector2(1f, 0f));
                panel.pivot = new Vector2(1f, 0f);
                Image panelBackground = panel.gameObject.AddComponent<Image>();
                panelBackground.color = new Color(0.025f, 0.035f, 0.045f, 0.86f);
                panelBackground.raycastTarget = false;
                Label("Role", panel, "INFECTED", new Vector2(16f, -10f), new Vector2(118f, 28f), 18, TextAnchor.MiddleLeft);
                Text scent = Label("ScentStatus", panel, "KHỨU GIÁC", new Vector2(146f, -10f), new Vector2(498f, 28f), 16, TextAnchor.MiddleRight);
                scent.color = new Color(0.45f, 0.95f, 0.72f);
                InfectedAbilitySlotUI[] slots = new InfectedAbilitySlotUI[4];
                string[] keys = { "1", "NỘI TẠI", "3", "4" };
                string[] names = { "CƠN SỐT", "Ủ BỆNH", "TÊ LIỆT", "BÙNG PHÁT" };
                Color[] colors = { new Color(1f, 0.3f, 0.16f), new Color(0.5f, 0.9f, 0.25f), new Color(0.5f, 0.6f, 1f), new Color(1f, 0.65f, 0.15f) };
                string[] icons = { "Skill1", "Skill2", "Skill3", "UltimateSkill" };
                for (int i = 0; i < 4; i++)
                    slots[i] = Slot(panel, 18f + i * 160f, keys[i], names[i], colors[i],
                        AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Resources/UI/InfectedIcons/{icons[i]}.png"));

                SerializedObject hud = new SerializedObject(root.GetComponent<InfectedAbilityHUD>());
                Reference(hud, "canvasGroup", group);
                Reference(hud, "safeArea", safe);
                Reference(hud, "scentText", scent);
                Reference(hud, "feverSlot", slots[0]);
                Reference(hud, "incubationSlot", slots[1]);
                Reference(hud, "paralysisSlot", slots[2]);
                Reference(hud, "outbreakSlot", slots[3]);
                SerializedProperty edges = hud.FindProperty("outbreakEdges");
                edges.arraySize = 2;
                for (int i = 0; i < 2; i++)
                {
                    RectTransform edge = Node("OutbreakEdge" + i, safe, Vector2.zero, Vector2.zero, Vector2.zero);
                    edge.anchorMin = new Vector2(i, 0f);
                    edge.anchorMax = new Vector2(i, 1f);
                    edge.pivot = new Vector2(i, 0.5f);
                    edge.sizeDelta = new Vector2(10f, 0f);
                    Image image = edge.gameObject.AddComponent<Image>();
                    image.color = new Color(1f, 0.45f, 0.1f, 0f);
                    image.raycastTarget = false;
                    edges.GetArrayElementAtIndex(i).objectReferenceValue = image;
                }
                hud.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log("[Infected QA] HUD prefab generated: " + PrefabPath);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static InfectedAbilitySlotUI Slot(Transform parent, float x, string key, string title, Color accent, Sprite sprite)
        {
            RectTransform rect = Node("Slot_" + title, parent, new Vector2(x, 16f), new Vector2(148f, 176f), Vector2.zero);
            RectTransform frame = Node("IconFrame", rect, new Vector2(0f, 28f), new Vector2(148f, 148f), Vector2.zero);
            Image background = frame.gameObject.AddComponent<Image>();
            background.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SlotFramePath);
            background.color = Color.white;
            background.preserveAspect = true;
            background.raycastTarget = false;
            Outline border = frame.gameObject.AddComponent<Outline>();
            border.effectColor = new Color(0.52f, 0.56f, 0.6f); border.effectDistance = Vector2.one * 1.5f;
            Image icon = Image("Icon", frame, Vector2.zero, new Vector2(136f, 136f), new Vector2(0.5f, 0.5f), Color.white);
            icon.sprite = sprite; icon.preserveAspect = true;
            RectTransform shade = Node("CooldownShade", frame, Vector2.zero, Vector2.zero, Vector2.zero); Stretch(shade);
            Image shadeImage = shade.gameObject.AddComponent<Image>();
            shadeImage.color = new Color(0f, 0f, 0f, 0.55f); shadeImage.raycastTarget = false; shade.gameObject.SetActive(false);
            Text keyText = Label("Key", frame, key, new Vector2(8f, -5f), new Vector2(126f, 25f), key.Length > 1 ? 15 : 22, TextAnchor.MiddleLeft);
            keyText.color = accent; keyText.gameObject.AddComponent<Outline>().effectColor = Color.black;
            Label("Title", rect, title, new Vector2(4f, -151f), new Vector2(140f, 24f), 18, TextAnchor.MiddleCenter);
            Text cooldown = Label("Cooldown", frame, "", new Vector2(4f, -55f), new Vector2(140f, 38f), 32, TextAnchor.MiddleCenter);
            Outline textOutline = cooldown.gameObject.AddComponent<Outline>(); textOutline.effectColor = Color.black;
            Image flash = Image("ActivationFlash", frame, Vector2.zero, Vector2.zero, Vector2.zero, Color.clear); Stretch(flash.rectTransform);
            Image active = Image("ActiveDuration", frame, Vector2.zero, new Vector2(0f, 4f), Vector2.zero, accent);
            active.rectTransform.pivot = Vector2.zero;
            InfectedAbilitySlotUI component = rect.gameObject.AddComponent<InfectedAbilitySlotUI>();
            SerializedObject slot = new SerializedObject(component);
            Reference(slot, "icon", icon); Reference(slot, "background", background); Reference(slot, "border", border);
            Reference(slot, "flash", flash); Reference(slot, "cooldownShade", shade); Reference(slot, "cooldownText", cooldown);
            Reference(slot, "activeBar", active.rectTransform); slot.FindProperty("accent").colorValue = accent;
            slot.ApplyModifiedPropertiesWithoutUndo(); return component;
        }
        private static RectTransform Node(string name, Transform parent, Vector2 position, Vector2 size, Vector2 anchor)
        {
            GameObject result = new GameObject(name, typeof(RectTransform));
            result.layer = 5;
            RectTransform rect = result.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static Image Image(string name, Transform parent, Vector2 position, Vector2 size, Vector2 anchor, Color color)
        {
            Image image = Node(name, parent, position, size, anchor).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Text Label(string name, Transform parent, string value, Vector2 position, Vector2 size, int fontSize, TextAnchor alignment)
        {
            Text text = Node(name, parent, position, size, new Vector2(0f, 1f)).gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.alignment = alignment;
            text.text = value;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }

        private static void Reference(SerializedObject target, string field, Object value)
            => target.FindProperty(field).objectReferenceValue = value;
    }
}
