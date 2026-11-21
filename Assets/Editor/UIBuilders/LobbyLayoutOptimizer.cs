using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Editor.UIBuilders
{
    /// <summary>
    /// Công cụ sắp xếp lại bố cục (Layout) cho Lobby Canvas hiện tại trong Scene
    /// mà không làm mất các tham chiếu đã gán.
    /// </summary>
    public static class LobbyLayoutOptimizer
    {
        [MenuItem("OUTBREAK/UI/Sắp xếp lại Layout Lobby (Tạo phòng, Vào phòng, Profile, Shop)")]
        public static void OptimizeLobbyLayout()
        {
            var canvasObj = GameObject.Find("[NEW]_Canvas_Lobby");
            if (canvasObj == null)
            {
                EditorUtility.DisplayDialog("Không tìm thấy Canvas", "Không tìm thấy '[NEW]_Canvas_Lobby' trong Scene hiện tại.", "OK");
                return;
            }

            Transform canvasTr = canvasObj.transform;
            int updatedCount = 0;

            // 1. Căn chỉnh Profile Card to hơn ở góc trên bên phải Header_TopBar
            Transform profileCard = canvasTr.Find("Header_TopBar/Profile_Card")
                                 ?? canvasTr.Find("Header_TopBar/LeftProfileGroup")
                                 ?? canvasTr.Find("Profile_Card");
            if (profileCard != null && profileCard.TryGetComponent<RectTransform>(out var profileRt))
            {
                Undo.RecordObject(profileRt, "Align Profile Card TopRight");
                profileRt.anchorMin = new Vector2(1f, 1f);
                profileRt.anchorMax = new Vector2(1f, 1f);
                profileRt.pivot = new Vector2(1f, 1f);
                profileRt.anchoredPosition = new Vector2(-28f, -24f);
                profileRt.localScale = new Vector3(1.2f, 1.2f, 1f);
                updatedCount++;
            }

            // 2. Căn chỉnh Header_TopRight_Bar (Currency_Badge -> Btn_Settings) ngay dưới Profile
            Transform topRight = canvasTr.Find("Header_TopBar/Header_TopRight_Bar")
                              ?? canvasTr.Find("Header_TopBar/RightStatusGroup")
                              ?? canvasTr.Find("Header_TopRight_Bar");
            if (topRight != null && topRight.TryGetComponent<RectTransform>(out var topRightRt))
            {
                Undo.RecordObject(topRightRt, "Align Header TopRight Bar");
                topRightRt.anchorMin = new Vector2(1f, 1f);
                topRightRt.anchorMax = new Vector2(1f, 1f);
                topRightRt.pivot = new Vector2(1f, 1f);
                topRightRt.anchoredPosition = new Vector2(-28f, -110f);

                var hlg = topRight.GetComponent<HorizontalLayoutGroup>();
                if (hlg == null) hlg = Undo.AddComponent<HorizontalLayoutGroup>(topRight.gameObject);
                Undo.RecordObject(hlg, "Configure TopRight Layout");
                hlg.spacing = 14f;
                hlg.childAlignment = TextAnchor.MiddleRight;
                hlg.childControlWidth = false;
                hlg.childControlHeight = false;
                hlg.childForceExpandWidth = false;
                hlg.childForceExpandHeight = false;

                SetSiblingIfFound(topRight, "Currency_Badge", 0);
                SetSiblingIfFound(topRight, "Btn_Settings", 1);
                updatedCount++;
            }

            // 2b. Đưa Btn_Shop xuống góc dưới bên phải
            Transform btnShop = (topRight != null ? topRight.Find("Btn_Shop") : null)
                             ?? canvasTr.Find("Header_TopBar/Btn_Shop")
                             ?? canvasTr.Find("Btn_Shop");
            if (btnShop != null && btnShop.TryGetComponent<RectTransform>(out var shopRt))
            {
                if (btnShop.parent != canvasTr)
                {
                    Undo.SetTransformParent(btnShop, canvasTr, "Move Btn_Shop to Canvas");
                }
                Undo.RecordObject(shopRt, "Align Btn_Shop BottomRight");
                shopRt.anchorMin = new Vector2(1f, 0f);
                shopRt.anchorMax = new Vector2(1f, 0f);
                shopRt.pivot = new Vector2(1f, 0f);
                shopRt.anchoredPosition = new Vector2(-32f, 32f);
                shopRt.localScale = new Vector3(1.15f, 1.15f, 1f);
                updatedCount++;
            }

            // 3. Căn chỉnh cụm Tạo phòng & Vào phòng (Panel_RoomActions) nằm dọc bên trái để không che nhân vật 3D & Shop
            Transform roomActions = canvasTr.Find("Panel_PreRoom_State/Panel_RoomActions")
                                 ?? canvasTr.Find("Panel_RoomActions");
            if (roomActions != null && roomActions.TryGetComponent<RectTransform>(out var actionsRt))
            {
                Undo.RecordObject(actionsRt, "Align Panel RoomActions");
                actionsRt.anchorMin = new Vector2(0f, 0.5f);
                actionsRt.anchorMax = new Vector2(0f, 0.5f);
                actionsRt.pivot = new Vector2(0f, 0.5f);
                actionsRt.anchoredPosition = new Vector2(28f, 0f);

                var oldHlg = roomActions.GetComponent<HorizontalLayoutGroup>();
                if (oldHlg != null) Undo.DestroyObjectImmediate(oldHlg);

                var vlg = roomActions.GetComponent<VerticalLayoutGroup>();
                if (vlg == null) vlg = Undo.AddComponent<VerticalLayoutGroup>(roomActions.gameObject);
                Undo.RecordObject(vlg, "Configure RoomActions Vertical Layout");
                vlg.spacing = 14f;
                vlg.childAlignment = TextAnchor.MiddleLeft;
                vlg.childControlWidth = false;
                vlg.childControlHeight = false;
                vlg.childForceExpandWidth = false;
                vlg.childForceExpandHeight = false;

                SetSiblingIfFound(roomActions, "Btn_CreateRoom", 0);
                SetSiblingIfFound(roomActions, "Input_RoomCode", 1);
                SetSiblingIfFound(roomActions, "Btn_JoinRoom", 2);
                updatedCount++;
            }

            if (updatedCount > 0)
            {
                EditorSceneManager.MarkSceneDirty(canvasObj.scene);
                Debug.Log($"<color=#00FFA3>[LobbyLayoutOptimizer] Đã sắp xếp lại {updatedCount} cụm UI Lobby thành công! Nhấn Ctrl+S để lưu Scene.</color>");
            }
            else
            {
                Debug.LogWarning("[LobbyLayoutOptimizer] Không tìm thấy cụm UI nào khớp tên chuẩn để sắp xếp.");
            }
        }

        private static void SetSiblingIfFound(Transform parent, string childName, int siblingIndex)
        {
            var child = parent.Find(childName);
            if (child != null)
            {
                Undo.SetTransformParent(child, parent, "Reorder Sibling");
                child.SetSiblingIndex(Mathf.Min(siblingIndex, parent.childCount - 1));
            }
        }
    }
}
