using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
    /// <summary>
    /// Module xử lý hành động Tạo Phòng và Vào Phòng ở sảnh ngoài.
    /// Gắn trực tiếp lên Panel_RoomActions hoặc GameObject tương đương.
    /// </summary>
    public class LobbyRoomActionsModule : MonoBehaviour
    {
        [Header("UI Controls")]
        [SerializeField] private Button btnCreateRoom;
        [SerializeField] private TMP_InputField inputJoinCode;
        [SerializeField] private Button btnJoinRoom;

        public event Action<string, bool> OnRoomEntered;

        private void Reset() => AutoBind();
        private void Awake() => AutoBind();

        private void AutoBind()
        {
            if (btnCreateRoom == null)
            {
                var tr = transform.Find("Card_Create_Room/Btn_CreateRoom") ??
                         transform.Find("Card_Create_Room/Button") ??
                         transform.Find("Card_Create_Room") ??
                         transform.Find("Btn_CreateRoom");
                if (tr != null) btnCreateRoom = tr.GetComponent<Button>();
            }

            if (inputJoinCode == null)
            {
                var tr = transform.Find("Card_Join_Room/Input_JoinCode") ??
                         transform.Find("Card_Join_Room/InputField") ??
                         transform.Find("Input_JoinCode");
                if (tr != null) inputJoinCode = tr.GetComponent<TMP_InputField>();
            }

            if (btnJoinRoom == null)
            {
                var tr = transform.Find("Card_Join_Room/Btn_JoinRoom") ??
                         transform.Find("Card_Join_Room/Btn_Join") ??
                         transform.Find("Card_Join_Room/Button") ??
                         transform.Find("Btn_JoinRoom");
                if (tr != null) btnJoinRoom = tr.GetComponent<Button>();
            }
        }

        private void OnEnable()
        {
            ResetActionsUI();
            if (btnCreateRoom != null)
            {
                btnCreateRoom.onClick.RemoveListener(HandleCreateRoomClicked);
                btnCreateRoom.onClick.AddListener(HandleCreateRoomClicked);
            }
            if (btnJoinRoom != null)
            {
                btnJoinRoom.onClick.RemoveListener(HandleJoinRoomClicked);
                btnJoinRoom.onClick.AddListener(HandleJoinRoomClicked);
            }

            var net = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
            if (net != null)
            {
                net.OnRoomCreated -= HandleNetworkRoomCreated;
                net.OnRoomCreated += HandleNetworkRoomCreated;
                net.OnRoomJoined -= HandleNetworkRoomJoined;
                net.OnRoomJoined += HandleNetworkRoomJoined;
                net.OnHostFailed -= HandleNetworkActionFailed;
                net.OnHostFailed += HandleNetworkActionFailed;
                net.OnJoinFailed -= HandleNetworkActionFailed;
                net.OnJoinFailed += HandleNetworkActionFailed;
            }
        }

        private void OnDisable()
        {
            StopSafetyTimeout();
            if (btnCreateRoom != null) btnCreateRoom.onClick.RemoveListener(HandleCreateRoomClicked);
            if (btnJoinRoom != null) btnJoinRoom.onClick.RemoveListener(HandleJoinRoomClicked);

            var net = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
            if (net != null)
            {
                net.OnRoomCreated -= HandleNetworkRoomCreated;
                net.OnRoomJoined -= HandleNetworkRoomJoined;
                net.OnHostFailed -= HandleNetworkActionFailed;
                net.OnJoinFailed -= HandleNetworkActionFailed;
            }
        }

        private Coroutine timeoutRoutine;

        private void StartSafetyTimeout(string actionName)
        {
            if (timeoutRoutine != null) StopCoroutine(timeoutRoutine);
            timeoutRoutine = StartCoroutine(RoutineSafetyTimeout(actionName));
        }

        private void StopSafetyTimeout()
        {
            if (timeoutRoutine != null)
            {
                StopCoroutine(timeoutRoutine);
                timeoutRoutine = null;
            }
        }

        private System.Collections.IEnumerator RoutineSafetyTimeout(string actionName)
        {
            yield return new WaitForSeconds(15f);
            Debug.LogWarning($"<color=#FF5555>[RoomActions] Quá thời gian chờ phản hồi ({actionName} > 15s). Tự động mở lại tương tác UI.</color>");
            OUTBREAK.Game.LoadingScreenManager.Instance?.HideLoading();
            SetButtonsInteractable(true);
            timeoutRoutine = null;
        }

        private void HandleNetworkRoomCreated(string roomCode)
        {
            StopSafetyTimeout();
            Debug.Log($"<color=#00FFA3>[RoomActions] Tạo phòng thành công qua mạng: {roomCode}</color>");
            OnRoomEntered?.Invoke(roomCode, true);
        }

        private void HandleNetworkRoomJoined(string roomCode)
        {
            StopSafetyTimeout();
            Debug.Log($"<color=#00FFA3>[RoomActions] Vào phòng thành công qua mạng: {roomCode}</color>");
            OnRoomEntered?.Invoke(roomCode, false);
        }

        private void HandleNetworkActionFailed(string reason)
        {
            StopSafetyTimeout();
            Debug.LogWarning($"<color=#FF5555>[RoomActions] Thao tác thất bại: {reason}. Mở lại tương tác UI...</color>");
            SetButtonsInteractable(true);
        }

        public void ResetActionsUI()
        {
            StopSafetyTimeout();
            SetButtonsInteractable(true);
            if (inputJoinCode != null)
            {
                inputJoinCode.text = string.Empty;
            }
        }

        public void HandleCreateRoomClicked()
        {
            SetButtonsInteractable(false);
            StartSafetyTimeout("Tạo phòng");
            string roomCode = GenerateRoomCode(6);
            Debug.Log($"<color=#00F5FF>[RoomActions] Bắt đầu Tạo phòng với mã: {roomCode}</color>");

            var net = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
            if (net != null)
            {
                net.StartHostWithCode(roomCode);
            }
            else
            {
                StopSafetyTimeout();
                Debug.LogError("[RoomActions] Không tìm thấy NetWorkManager!");
                SetButtonsInteractable(true);
            }
        }

        public void HandleJoinRoomClicked()
        {
            string code = inputJoinCode != null ? inputJoinCode.text.Trim().ToUpperInvariant() : string.Empty;
            if (string.IsNullOrEmpty(code))
            {
                Debug.LogWarning("[RoomActions] Mã phòng trống, không thể vào!");
                SetButtonsInteractable(true);
                return;
            }

            SetButtonsInteractable(false);
            StartSafetyTimeout("Vào phòng");
            Debug.Log($"<color=#00F5FF>[RoomActions] Tham gia phòng: {code}</color>");

            var net = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
            if (net != null)
            {
                net.JoinRoomWithCode(code);
            }
            else
            {
                StopSafetyTimeout();
                Debug.LogError("[RoomActions] Không tìm thấy NetWorkManager!");
                SetButtonsInteractable(true);
            }
        }

        public void SetButtonsInteractable(bool interactable)
        {
            if (btnCreateRoom != null) btnCreateRoom.interactable = interactable;
            if (btnJoinRoom != null) btnJoinRoom.interactable = interactable;
            if (inputJoinCode != null) inputJoinCode.interactable = interactable;
        }

        private string GenerateRoomCode(int length)
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            var rnd = new System.Random();
            var res = new char[length];
            for (int i = 0; i < length; i++) res[i] = chars[rnd.Next(chars.Length)];
            return new string(res);
        }
    }
}
