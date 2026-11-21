using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using OUTBREAK.Lobby;

namespace OUTBREAK.EditorTools
{
    /// <summary>
    /// Tool 1-click để copy toàn bộ UI Shop (Btn_Shop, Currency_Badge & Panel_Shop_Modal) từ Khoa_Lobby_V2 sang Trieu_Lobby_V2.
    /// </summary>
    public static class TransferShopToTrieuV3
    {
        private const string KhoaLobbyPath = "Assets/Scenes/Khoa/Khoa_Lobby_V2.unity";
        private const string TrieuLobbyPath = "Assets/Scenes/Trieu/V3/Trieu_Lobby_V2.unity";

        [MenuItem("Tools/OUTBREAK/Transfer Shop UI to Trieu_Lobby_V2")]
        public static void TransferShopUI()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Scene trieuScene = EditorSceneManager.OpenScene(TrieuLobbyPath, OpenSceneMode.Single);
            Scene khoaScene = EditorSceneManager.OpenScene(KhoaLobbyPath, OpenSceneMode.Additive);

            GameObject khoaBtnShop = FindInScene(khoaScene, "Btn_Shop");
            GameObject khoaShopModal = FindInScene(khoaScene, "Panel_Shop_Modal");
            GameObject khoaCurrencyBadge = FindInScene(khoaScene, "Currency_Badge");

            if (khoaBtnShop == null || khoaShopModal == null)
            {
                Debug.LogError("[TransferShopToTrieuV3] Không tìm thấy Btn_Shop hoặc Panel_Shop_Modal trong Khoa_Lobby_V2!");
                EditorSceneManager.CloseScene(khoaScene, true);
                return;
            }

            LobbyCoordinator trieuCoordinator = Object.FindFirstObjectByType<LobbyCoordinator>(FindObjectsInactive.Include);
            if (trieuCoordinator == null)
            {
                Debug.LogError("[TransferShopToTrieuV3] Không tìm thấy LobbyCoordinator trong Trieu_Lobby_V2!");
                EditorSceneManager.CloseScene(khoaScene, true);
                return;
            }

            Transform canvasRoot = trieuCoordinator.transform;
            Transform topRightBar = canvasRoot.Find("Header_TopBar/Header_TopRight_Bar")
                                 ?? canvasRoot.Find("Header_TopRight_Bar")
                                 ?? FindChildByName(canvasRoot, "Header_TopRight_Bar");
            Transform headerParent = topRightBar != null ? topRightBar : canvasRoot;

            // 1. Copy Currency_Badge vào Header_TopRight_Bar (icon + số dư)
            if (khoaCurrencyBadge != null)
            {
                GameObject existingBadge = FindInScene(trieuScene, "Currency_Badge");
                if (existingBadge == null)
                {
                    GameObject newBadge = Object.Instantiate(khoaCurrencyBadge, headerParent);
                    newBadge.name = "Currency_Badge";
                    newBadge.SetActive(true);
                    newBadge.transform.SetAsFirstSibling();
                    Undo.RegisterCreatedObjectUndo(newBadge, "Copy Currency_Badge");
                    Debug.Log("[TransferShopToTrieuV3] Đã copy Currency_Badge sang Trieu_Lobby_V2.");
                }
                else
                {
                    existingBadge.SetActive(true);
                }
            }

            // 2. Copy Btn_Shop vào Header_TopRight_Bar nếu chưa có
            if (FindInScene(trieuScene, "Btn_Shop") == null)
            {
                GameObject newBtn = Object.Instantiate(khoaBtnShop, headerParent);
                newBtn.name = "Btn_Shop";
                Undo.RegisterCreatedObjectUndo(newBtn, "Copy Btn_Shop");
                Debug.Log("[TransferShopToTrieuV3] Đã copy Btn_Shop sang Trieu_Lobby_V2.");
            }

            // 3. Copy Panel_Shop_Modal vào Canvas nếu chưa có
            if (FindInScene(trieuScene, "Panel_Shop_Modal") == null)
            {
                GameObject newModal = Object.Instantiate(khoaShopModal, canvasRoot);
                newModal.name = "Panel_Shop_Modal";
                Undo.RegisterCreatedObjectUndo(newModal, "Copy Panel_Shop_Modal");
                Debug.Log("[TransferShopToTrieuV3] Đã copy Panel_Shop_Modal sang Trieu_Lobby_V2.");
            }

            EditorSceneManager.CloseScene(khoaScene, true);

            // 4. Tự động liên kết lại toàn bộ reference trên LobbyCoordinator
            trieuCoordinator.AutoSetupAll();
            EditorUtility.SetDirty(trieuCoordinator);
            EditorSceneManager.MarkSceneDirty(trieuScene);
            EditorSceneManager.SaveScene(trieuScene);

            Debug.Log("<color=#00FFA3>[TransferShopToTrieuV3] Chuyển giao UI Shop sang Trieu_Lobby_V2 hoàn tất!</color>");
        }

        private static GameObject FindInScene(Scene scene, string objName)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == objName) return root;
                Transform found = FindChildByName(root.transform, objName);
                if (found != null) return found.gameObject;
            }
            return null;
        }

        private static Transform FindChildByName(Transform parent, string targetName)
        {
            foreach (Transform child in parent)
            {
                if (child.name == targetName) return child;
                Transform found = FindChildByName(child, targetName);
                if (found != null) return found;
            }
            return null;
        }
    }
}
