using System.Collections.Generic;
using OUTBREAK.Lobby;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OUTBREAK.EditorTools
{
    public static class SetupSquadScrollViewEditor
    {
        private const int TargetSlotCount = 6;
        private const string ScrollViewName = "Squad_ScrollView";
        private const string ViewportName = "Viewport";
        private const string ContentName = "Content";

        [MenuItem("Tools/OUTBREAK/Setup 6-Slot Squad ScrollView")]
        public static void SetupSquadScrollView()
        {
            LobbyPlayerRosterModule roster = FindRosterInOpenScenes();
            if (roster == null)
            {
                Debug.LogError("[SetupSquadScrollView] Could not find LobbyPlayerRosterModule in any open scene.");
                return;
            }

            Transform panelTr = roster.transform;
            Undo.RegisterCompleteObjectUndo(panelTr.gameObject, "Setup 6-Slot Squad ScrollView");

            float spacing = 14f;
            RectOffset padding = new RectOffset(0, 0, 0, 0);
            VerticalLayoutGroup existingVlg = panelTr.GetComponent<VerticalLayoutGroup>();
            if (existingVlg != null)
            {
                spacing = existingVlg.spacing;
                padding = new RectOffset(existingVlg.padding.left, existingVlg.padding.right, existingVlg.padding.top, existingVlg.padding.bottom);
            }

            List<Transform> looseSlots = CollectSlotChildren(panelTr);
            bool hasOtherNonScrollChildren = HasNonSlotNonScrollChildren(panelTr);

            RectTransform contentRT = EnsureScrollViewHierarchy(panelTr, spacing, padding, hasOtherNonScrollChildren);

            if (!hasOtherNonScrollChildren && existingVlg != null)
            {
                Undo.DestroyObjectImmediate(existingVlg);
            }

            foreach (Transform slot in looseSlots)
            {
                Undo.SetTransformParent(slot, contentRT, "Move Slot into Squad ScrollView Content");
            }

            List<Transform> slots = CollectSlotChildren(contentRT);
            if (slots.Count == 0)
            {
                Debug.LogError("[SetupSquadScrollView] No existing Slot_* children found under Right_Squad_Panel to use as template.");
                return;
            }

            int createdCount = 0;
            Transform template = slots[slots.Count - 1];
            while (slots.Count < TargetSlotCount)
            {
                int nextIdx = slots.Count;
                GameObject clone = Object.Instantiate(template.gameObject, contentRT);
                clone.name = $"Slot_{nextIdx}";
                clone.transform.localScale = Vector3.one;
                clone.SetActive(true);
                Undo.RegisterCreatedObjectUndo(clone, $"Create Slot_{nextIdx}");
                slots.Add(clone.transform);
                createdCount++;
            }

            for (int i = 0; i < slots.Count; i++)
            {
                slots[i].SetSiblingIndex(i);
            }

            WireSlotsSerialized(roster, slots);

            EditorUtility.SetDirty(roster);
            EditorSceneManager.MarkSceneDirty(roster.gameObject.scene);

            Debug.Log($"[SetupSquadScrollView] Complete on '{roster.gameObject.name}': {slots.Count} slots wired ({createdCount} created). Press Ctrl+S to save the scene.");
        }

        private static LobbyPlayerRosterModule FindRosterInOpenScenes()
        {
            LobbyPlayerRosterModule fallback = null;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) continue;

                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (var roster in root.GetComponentsInChildren<LobbyPlayerRosterModule>(true))
                    {
                        if (roster.gameObject.name == "Right_Squad_Panel")
                            return roster;
                        if (fallback == null)
                            fallback = roster;
                    }
                }
            }
            return fallback;
        }

        private static bool HasNonSlotNonScrollChildren(Transform parent)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                string childName = parent.GetChild(i).name;
                if (childName == ScrollViewName || childName.StartsWith("Slot_")) continue;
                return true;
            }
            return false;
        }

        private static List<Transform> CollectSlotChildren(Transform parent)
        {
            var list = new List<Transform>();
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child.name.StartsWith("Slot_"))
                    list.Add(child);
            }

            list.Sort((a, b) => ExtractSlotIndex(a.name).CompareTo(ExtractSlotIndex(b.name)));
            return list;
        }

        private static int ExtractSlotIndex(string name)
        {
            int underscore = name.LastIndexOf('_');
            if (underscore >= 0 && int.TryParse(name.Substring(underscore + 1), out int idx))
                return idx;
            return int.MaxValue;
        }

        private static RectTransform EnsureScrollViewHierarchy(Transform panelTr, float spacing, RectOffset padding, bool useLayoutElement)
        {
            Transform scrollTr = panelTr.Find(ScrollViewName);
            if (scrollTr == null)
            {
                GameObject scrollGO = new GameObject(ScrollViewName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(ScrollRect));
                scrollGO.transform.SetParent(panelTr, false);
                Undo.RegisterCreatedObjectUndo(scrollGO, "Create Squad_ScrollView");
                scrollTr = scrollGO.transform;
            }

            RectTransform scrollRT = scrollTr.GetComponent<RectTransform>();
            StretchFull(scrollRT);

            Image scrollImg = scrollTr.GetComponent<Image>() ?? Undo.AddComponent<Image>(scrollTr.gameObject);
            scrollImg.color = Color.clear;
            scrollImg.raycastTarget = true;

            if (useLayoutElement)
            {
                LayoutElement le = scrollTr.GetComponent<LayoutElement>() ?? Undo.AddComponent<LayoutElement>(scrollTr.gameObject);
                le.flexibleHeight = 1f;
                le.flexibleWidth = 1f;
            }

            Transform viewportTr = scrollTr.Find(ViewportName);
            if (viewportTr == null)
            {
                GameObject vpGO = new GameObject(ViewportName, typeof(RectTransform), typeof(RectMask2D));
                vpGO.transform.SetParent(scrollTr, false);
                Undo.RegisterCreatedObjectUndo(vpGO, "Create Viewport");
                viewportTr = vpGO.transform;
            }

            RectTransform viewportRT = viewportTr.GetComponent<RectTransform>();
            StretchFull(viewportRT);
            if (viewportTr.GetComponent<RectMask2D>() == null)
                Undo.AddComponent<RectMask2D>(viewportTr.gameObject);

            Transform contentTr = viewportTr.Find(ContentName);
            if (contentTr == null)
            {
                GameObject contentGO = new GameObject(ContentName, typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
                contentGO.transform.SetParent(viewportTr, false);
                Undo.RegisterCreatedObjectUndo(contentGO, "Create Content");
                contentTr = contentGO.transform;
            }

            RectTransform contentRT = contentTr.GetComponent<RectTransform>();
            contentRT.anchorMin = new Vector2(0f, 1f);
            contentRT.anchorMax = new Vector2(1f, 1f);
            contentRT.pivot = new Vector2(0.5f, 1f);
            contentRT.anchoredPosition = Vector2.zero;
            contentRT.sizeDelta = Vector2.zero;

            VerticalLayoutGroup contentVlg = contentTr.GetComponent<VerticalLayoutGroup>() ?? Undo.AddComponent<VerticalLayoutGroup>(contentTr.gameObject);
            contentVlg.padding = padding;
            contentVlg.spacing = spacing;
            contentVlg.childAlignment = TextAnchor.UpperCenter;
            contentVlg.childControlWidth = true;
            contentVlg.childControlHeight = false;
            contentVlg.childForceExpandWidth = true;
            contentVlg.childForceExpandHeight = false;

            ContentSizeFitter csf = contentTr.GetComponent<ContentSizeFitter>() ?? Undo.AddComponent<ContentSizeFitter>(contentTr.gameObject);
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect scrollRect = scrollTr.GetComponent<ScrollRect>() ?? Undo.AddComponent<ScrollRect>(scrollTr.gameObject);
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 25f;
            scrollRect.viewport = viewportRT;
            scrollRect.content = contentRT;

            return contentRT;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;
        }

        private static void WireSlotsSerialized(LobbyPlayerRosterModule roster, List<Transform> slots)
        {
            var so = new SerializedObject(roster);
            so.Update();

            SerializedProperty slotsProp = so.FindProperty("playerSlots");
            slotsProp.arraySize = slots.Count;

            for (int i = 0; i < slots.Count; i++)
            {
                Transform slotTr = slots[i];
                SerializedProperty elem = slotsProp.GetArrayElementAtIndex(i);

                elem.FindPropertyRelative("rootSlot").objectReferenceValue = slotTr.gameObject;
                elem.FindPropertyRelative("txtPlayerName").objectReferenceValue = slotTr.Find("Txt_PlayerName")?.GetComponent<TextMeshProUGUI>();
                elem.FindPropertyRelative("txtStatus").objectReferenceValue = slotTr.Find("Txt_Status")?.GetComponent<TextMeshProUGUI>();
                elem.FindPropertyRelative("imgAvatar").objectReferenceValue = slotTr.Find("Img_Avatar")?.GetComponent<Image>();
                elem.FindPropertyRelative("txtPlus").objectReferenceValue = (slotTr.Find("Img_Avatar/Txt_Plus") ?? slotTr.Find("Txt_Plus"))?.GetComponent<TextMeshProUGUI>();
                elem.FindPropertyRelative("imgPing").objectReferenceValue = (slotTr.Find("Img_PingIcon") ?? slotTr.Find("Img_Ping"))?.GetComponent<Image>();
                elem.FindPropertyRelative("badgeHost").objectReferenceValue = slotTr.Find("Badge_Host")?.gameObject;
            }

            so.ApplyModifiedProperties();
        }
    }
}
