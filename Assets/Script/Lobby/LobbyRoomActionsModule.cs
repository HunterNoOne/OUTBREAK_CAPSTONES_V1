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
                net.OnRoomJoined -= HandleNetworkRoomJoined;
                net.OnRoomJoined += HandleNetworkRoomJoined;
            }
        }

        private void OnDisable()
        {
            if (btnCreateRoom != null) btnCreateRoom.onClick.RemoveListener(HandleCreateRoomClicked);
            if (btnJoinRoom != null) btnJoinRoom.onClick.RemoveListener(HandleJoinRoomClicked);

            var net = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
            if (net != null)
            {
                net.OnRoomJoined -= HandleNetworkRoomJoined;
            }
        }

        private void HandleNetworkRoomJoined(string roomCode)
        {
            Debug.Log($"<color=#00F5FF>[RoomActions] OnRoomJoined nhận từ NetWorkManager: {roomCode}</color>");
            OnRoomEntered?.Invoke(roomCode, false);
        }

        public void ResetActionsUI()
        {
            SetButtonsInteractable(true);
            if (inputJoinCode != null)
            {
                inputJoinCode.text = string.Empty;
            }
        }

        public async void HandleCreateRoomClicked()
        {
            SetButtonsInteractable(false);
            string roomCode = GenerateRoomCode(6);
            Debug.Log($"<color=#00F5FF>[RoomActions] Bắt đầu Tạo phòng với mã: {roomCode}</color>");

            var net = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
            if (net != null)
            {
                net.StartHostWithCode(roomCode);
            }

            // Chờ Runner khởi động thành công (tối đa 4 giây)
            float elapsed = 0f;
            bool created = false;
            while (elapsed < 4f)
            {
                if (net != null && net.runner != null && net.runner.IsRunning)
                {
                    created = true;
                    break;
                }
                await System.Threading.Tasks.Task.Delay(100);
                elapsed += 0.1f;
            }

            if (created)
            {
                OnRoomEntered?.Invoke(roomCode, true);
            }
            else
            {
                Debug.LogWarning("[RoomActions] Tạo phòng thất bại hoặc quá thời gian. Đặt lại trạng thái nút bấm.");
                SetButtonsInteractable(true);
            }
        }

        public async void HandleJoinRoomClicked()
        {
            string code = inputJoinCode != null ? inputJoinCode.text.Trim().ToUpperInvariant() : string.Empty;
            if (string.IsNullOrEmpty(code))
            {
                Debug.LogWarning("[RoomActions] Mã phòng trống, không thể vào!");
                SetButtonsInteractable(true);
                return;
            }

            SetButtonsInteractable(false);
            Debug.Log($"<color=#00F5FF>[RoomActions] Tham gia phòng: {code}</color>");

            var net = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
            if (net != null)
            {
                net.JoinRoomWithCode(code);
            }

            // Chờ Client kết nối thành công vào phòng (tối đa 8 giây)
            float elapsed = 0f;
            while (elapsed < 8f)
            {
                if (net != null && net.runner != null && net.runner.IsRunning)
                {
                    OnRoomEntered?.Invoke(code, false);
                    return;
                }
                await System.Threading.Tasks.Task.Delay(100);
                elapsed += 0.1f;
            }

            // Nếu sau 8s chưa vào được thì mở lại tương tác để thử lại
            SetButtonsInteractable(true);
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
