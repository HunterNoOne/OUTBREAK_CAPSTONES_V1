using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

using OUTBREAK.Lobby;

namespace OUTBREAK.Editor
{
    public static class WireLobbyLogicEditor
    {
        // [MenuItem("OUTBREAK/🔗 Cắm Dây Logic Mạng Sang [NEW]_Canvas_Lobby", false, 30)]
        public static void WireLogic()
        {
            // 1. Tìm Canvas mới
            GameObject newCanvas = GameObject.Find("[NEW]_Canvas_Lobby");
            if (newCanvas == null)
            {
                Debug.LogError("<color=red>[WireLobbyLogic] Không tìm thấy [NEW]_Canvas_Lobby trong scene! Hãy dựng UI trước.</color>");
                EditorUtility.DisplayDialog("Lỗi", "Không tìm thấy [NEW]_Canvas_Lobby!\nHãy chạy 'OUTBREAK > 🛠 Dựng Khung UI Lobby Mới' trước.", "OK");
                return;
            }

            // 2. Tắt Canvas cũ để tránh xung đột EventSystem
            GameObject oldCanvas = GameObject.Find("Canvas");
            if (oldCanvas != null && oldCanvas != newCanvas)
            {
                Undo.RecordObject(oldCanvas, "Disable Old Canvas");
                oldCanvas.SetActive(false);
                Debug.Log("<color=yellow>[WireLobbyLogic] Đã tự động tắt (SetActive = false) Canvas cũ để tránh xung đột EventSystem.</color>");
            }

            // 3. Đảm bảo [NEW]_Canvas_Lobby đang Active
            if (!newCanvas.activeSelf)
            {
                Undo.RecordObject(newCanvas, "Activate New Canvas");
                newCanvas.SetActive(true);
            }

            Transform canvasTrans = newCanvas.transform;

            // 4. Tìm Panel_MenuModal và Panel_Room
            Transform menuModalTrans = canvasTrans.Find("Panel_MenuModal");
            Transform roomPanelTrans = canvasTrans.Find("Panel_Room");

            GameObject panelMenuModal = menuModalTrans != null ? menuModalTrans.gameObject : null;
            GameObject panelRoom = roomPanelTrans != null ? roomPanelTrans.gameObject : null;

            // 4.1 Các thành phần trên Panel_MenuModal
            Button btnCreateRoom = null;
            TMP_InputField inputRoomCode = null;
            Button btnJoinRoom = null;
            TextMeshProUGUI txtMenuStatus = null;
            Button btnTestDirectRoom = null;

            if (menuModalTrans != null)
            {
                btnCreateRoom = menuModalTrans.Find("Btn_CreateRoom")?.GetComponent<Button>();
                inputRoomCode = menuModalTrans.Find("JoinGroup/Input_RoomCode")?.GetComponent<TMP_InputField>();
                btnJoinRoom = menuModalTrans.Find("JoinGroup/Btn_JoinRoom")?.GetComponent<Button>();
                txtMenuStatus = menuModalTrans.Find("Txt_MenuStatus")?.GetComponent<TextMeshProUGUI>();
                btnTestDirectRoom = menuModalTrans.Find("Btn_TestDirectRoom")?.GetComponent<Button>();
            }

            // 4.2 Các thành phần trên Panel_Room
            Transform roomSearchRoot = roomPanelTrans != null ? roomPanelTrans : canvasTrans;

            // Direct Room Actions (Panel_RoomActions)
            Transform roomActionsTrans = roomSearchRoot.Find("Panel_RoomActions");
            GameObject panelRoomActions = roomActionsTrans != null ? roomActionsTrans.gameObject : null;
            Button btnCreateRoomAction = roomActionsTrans?.Find("Btn_CreateRoom")?.GetComponent<Button>();
            TMP_InputField inputJoinCode = roomActionsTrans?.Find("Input_JoinCode")?.GetComponent<TMP_InputField>();
            Button btnJoinRoomAction = roomActionsTrans?.Find("Btn_JoinRoom")?.GetComponent<Button>();

            // Area_RoomCode
            Transform areaRoomCodeTrans = roomSearchRoot.Find("Area_RoomCode");
            GameObject areaRoomCode = areaRoomCodeTrans != null ? areaRoomCodeTrans.gameObject : null;

            // Exit Room
            Button btnExitRoom = roomSearchRoot.Find("Header_TopBar/Btn_ExitRoom")?.GetComponent<Button>();

            // Room Code & Copy
            TextMeshProUGUI txtRoomCode = areaRoomCodeTrans?.Find("Txt_RoomCode")?.GetComponent<TextMeshProUGUI>();
            Button btnCopyRoomCode = areaRoomCodeTrans?.Find("Btn_CopyRoomCode")?.GetComponent<Button>();

            // Ready / Start Game
            Transform readyTrans = roomSearchRoot.Find("Btn_Ready");
            Button btnReady = readyTrans?.GetComponent<Button>();
            TextMeshProUGUI txtReady = readyTrans?.Find("Txt_Ready")?.GetComponent<TextMeshProUGUI>();

            // Map Selection
            Transform mapPanel = roomSearchRoot.Find("Panel_MapSelection");
            Button btnMap1 = mapPanel?.Find("Btn_Map_ResearchLab")?.GetComponent<Button>();
            Button btnMap2 = mapPanel?.Find("Btn_Map_School")?.GetComponent<Button>();
            LobbyMapSelectionToggle mapToggle = mapPanel?.GetComponent<LobbyMapSelectionToggle>();

            // Settings
            Button btnSettings = roomSearchRoot.Find("Header_TopBar/RightStatusGroup/Btn_Settings")?.GetComponent<Button>()
                                 ?? roomSearchRoot.Find("Header_TopBar/RightGroup/Btn_Settings")?.GetComponent<Button>();

            LobbySettingsModal modalSettings = newCanvas.transform.Find("Modal_Settings")?.GetComponent<LobbySettingsModal>()
                                            ?? roomSearchRoot.Find("Modal_Settings")?.GetComponent<LobbySettingsModal>()
                                            ?? Object.FindAnyObjectByType<LobbySettingsModal>();

            // Player Slots
            Transform playerList = roomSearchRoot.Find("Panel_PlayerList");
            List<LobbyNetworkUIBridge.PlayerSlotUI> slots = new List<LobbyNetworkUIBridge.PlayerSlotUI>();

            if (playerList != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    Transform slotTrans = playerList.Find($"Slot_{i}");
                    if (slotTrans != null)
                    {
                        var slotUI = new LobbyNetworkUIBridge.PlayerSlotUI
                        {
                            rootSlot = slotTrans.gameObject,
                            txtPlayerName = slotTrans.Find("Txt_PlayerName")?.GetComponent<TextMeshProUGUI>(),
                            txtStatus = slotTrans.Find("Txt_Status")?.GetComponent<TextMeshProUGUI>(),
                            imgAvatar = slotTrans.Find("Img_Avatar")?.GetComponent<Image>(),
                            imgPing = slotTrans.Find("Img_PingIcon")?.GetComponent<Image>(),
                            badgeHost = slotTrans.Find("Badge_Host")?.gameObject
                        };
                        slots.Add(slotUI);
                    }
                }
            }

            // 5. Gắn và cấu hình LobbyNetworkUIBridge
            LobbyNetworkUIBridge bridge = newCanvas.GetComponent<LobbyNetworkUIBridge>() ?? newCanvas.AddComponent<LobbyNetworkUIBridge>();
            Undo.RecordObject(bridge, "Configure LobbyNetworkUIBridge");

            bridge.SetupReferences(
                panelMenuModal,
                panelRoom,
                btnCreateRoom,
                inputRoomCode,
                btnJoinRoom,
                txtMenuStatus,
                btnTestDirectRoom,
                btnExitRoom,
                txtRoomCode,
                btnCopyRoomCode,
                btnReady,
                txtReady,
                btnMap1,
                btnMap2,
                mapToggle,
                btnSettings,
                slots,
                panelRoomActions,
                btnCreateRoomAction,
                inputJoinCode,
                btnJoinRoomAction,
                areaRoomCode,
                modalSettings
            );

            // 6. Cắm lại toàn bộ các tham chiếu trong LobbyUIManager cũ sang UI mới
            LobbyUIManager uiManager = Object.FindAnyObjectByType<LobbyUIManager>();
            if (uiManager != null)
            {
                Undo.RecordObject(uiManager, "Wire LobbyUIManager to New UI");
                SerializedObject so = new SerializedObject(uiManager);
                so.Update();

                // Panels: Không bao giờ gán Canvas vào roomPanel
                SerializedProperty propMenuPanel = so.FindProperty("menuPanel");
                if (propMenuPanel != null) propMenuPanel.objectReferenceValue = (panelMenuModal != null && !panelMenuModal.name.Contains("Canvas")) ? panelMenuModal : null;

                SerializedProperty propRoomPanel = so.FindProperty("roomPanel");
                if (propRoomPanel != null) propRoomPanel.objectReferenceValue = (panelRoom != null && !panelRoom.name.Contains("Canvas")) ? panelRoom : null;

                // Menu UI: Ưu tiên Direct actions nếu có
                Button effectiveBtnCreate = btnCreateRoomAction != null ? btnCreateRoomAction : btnCreateRoom;
                TMP_InputField effectiveInputCode = inputJoinCode != null ? inputJoinCode : inputRoomCode;
                Button effectiveBtnJoin = btnJoinRoomAction != null ? btnJoinRoomAction : btnJoinRoom;

                SerializedProperty propBtnCreate = so.FindProperty("btnCreateRoom");
                if (propBtnCreate != null && effectiveBtnCreate != null) propBtnCreate.objectReferenceValue = effectiveBtnCreate;

                SerializedProperty propInputCode = so.FindProperty("inputRoomCode");
                if (propInputCode != null && effectiveInputCode != null) propInputCode.objectReferenceValue = effectiveInputCode;

                SerializedProperty propBtnJoin = so.FindProperty("btnJoinRoom");
                if (propBtnJoin != null && effectiveBtnJoin != null) propBtnJoin.objectReferenceValue = effectiveBtnJoin;

                // Room UI
                SerializedProperty propTxtCode = so.FindProperty("txtRoomCode");
                if (propTxtCode != null && txtRoomCode != null) propTxtCode.objectReferenceValue = txtRoomCode;

                SerializedProperty propBtnCopy = so.FindProperty("btnCopyCode");
                if (propBtnCopy != null && btnCopyRoomCode != null) propBtnCopy.objectReferenceValue = btnCopyRoomCode;

                SerializedProperty propBtnStart = so.FindProperty("btnStartGame");
                if (propBtnStart != null && btnReady != null) propBtnStart.objectReferenceValue = btnReady;

                SerializedProperty propBtnDisconnect = so.FindProperty("btnDisconnect");
                if (propBtnDisconnect != null && btnExitRoom != null) propBtnDisconnect.objectReferenceValue = btnExitRoom;

                SerializedProperty propTxtStatus = so.FindProperty("txtStatusMessage");
                if (propTxtStatus != null && txtMenuStatus != null) propTxtStatus.objectReferenceValue = txtMenuStatus;

                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(uiManager);
                Debug.Log("<color=#00FFA3>[WireLobbyLogic] Đã liên kết thành công toàn bộ LobbyUIManager với [NEW]_Canvas_Lobby.</color>");
            }

            EditorUtility.SetDirty(bridge);
            EditorUtility.SetDirty(newCanvas);
            EditorSceneManager.MarkSceneDirty(newCanvas.scene);

            Debug.Log("<color=#00F5FF><b>[OUTBREAK] CẮM DÂY LOGIC MẠNG HOÀN TẤT!</b></color>\n" +
                      $" • Menu Modal: {(panelMenuModal != null ? "OK" : "Missing")}\n" +
                      $" • Room Panel: {(panelRoom != null ? "OK" : "Missing")}\n" +
                      $" • Create Room Button: {(btnCreateRoom != null ? "OK" : "Missing")}\n" +
                      $" • Room Code Input: {(inputRoomCode != null ? "OK" : "Missing")}\n" +
                      $" • Join Room Button: {(btnJoinRoom != null ? "OK" : "Missing")}\n" +
                      $" • Exit Room Button: {(btnExitRoom != null ? "OK" : "Missing")}\n" +
                      $" • Room Code Text: {(txtRoomCode != null ? "OK" : "Missing")}\n" +
                      $" • Copy Button: {(btnCopyRoomCode != null ? "OK" : "Missing")}\n" +
                      $" • Ready / Start Button: {(btnReady != null ? "OK" : "Missing")}\n" +
                      $" • Map Selection: {(btnMap1 != null && btnMap2 != null ? "OK" : "Missing")}\n" +
                      $" • Player Slots: {slots.Count}/4 slots wired.");

            EditorUtility.DisplayDialog("Thành công", 
                "Đã cắm dây toàn bộ logic Tạo phòng, Vào phòng & Phòng chờ sang [NEW]_Canvas_Lobby!\n\n" +
                "• Đã tắt Canvas cũ tránh xung đột EventSystem.\n" +
                "• Modal Tạo phòng & Vào phòng đã được liên kết với Fusion NetworkManager.\n" +
                "• Nút Ready/Start, Copy Code, Map Selection và 4 Player Slots đã được liên kết thông suốt.", 
                "OK");
        }
    }
}
