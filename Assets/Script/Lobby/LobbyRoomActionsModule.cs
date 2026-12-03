using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
    public class LobbyRoomActionsModule : MonoBehaviour
    {
        [Header("UI Controls")]
        [SerializeField] private Button btnCreateRoom;
        [SerializeField] private TMP_InputField inputJoinCode;
        [SerializeField] private Button btnJoinRoom;

        public event Action<string, bool> OnRoomEntered;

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
            Debug.LogWarning($"<color=#FF5555>[RoomActions] Timed out waiting for response ({actionName} > 15s). Automatically re-enabling UI interactions.</color>");
            OUTBREAK.Game.LoadingScreenManager.Instance?.HideLoading();
            SetButtonsInteractable(true);
            timeoutRoutine = null;
        }

        private void HandleNetworkRoomCreated(string roomCode)
        {
            StopSafetyTimeout();
            Debug.Log($"<color=#00FFA3>[RoomActions] Successfully created an online room: {roomCode}</color>");
            OnRoomEntered?.Invoke(roomCode, true);
        }

        private void HandleNetworkRoomJoined(string roomCode)
        {
            StopSafetyTimeout();
            Debug.Log($"<color=#00FFA3>[RoomActions] Successfully joined an online room: {roomCode}</color>");
            OnRoomEntered?.Invoke(roomCode, false);
        }

        private void HandleNetworkActionFailed(string reason)
        {
            StopSafetyTimeout();
            Debug.LogWarning($"<color=#FF5555>[RoomActions] Operation failed: {reason}. Re-enabling UI interactions...</color>");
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
            StartSafetyTimeout("Create New Room");
            string roomCode = GenerateRoomCode(6);
            Debug.Log($"<color=#00F5FF>[RoomActions] Begin Creating Room with Code: {roomCode}</color>");

            var net = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
            if (net != null)
            {
                net.StartHostWithCode(roomCode);
            }
            else
            {
                StopSafetyTimeout();
                Debug.LogError("[RoomActions] NetWorkManager not found!");
                SetButtonsInteractable(true);
            }
        }

        public void HandleJoinRoomClicked()
        {
            string code = inputJoinCode != null ? inputJoinCode.text.Trim().ToUpperInvariant() : string.Empty;
            if (string.IsNullOrEmpty(code))
            {
                Debug.LogWarning("[RoomActions] Room code invalid—cannot enter!");
                SetButtonsInteractable(true);
                return;
            }

            SetButtonsInteractable(false);
            StartSafetyTimeout("Join Room");
            Debug.Log($"<color=#00F5FF>[RoomActions] Join Room: {code}</color>");

            var net = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
            if (net != null)
            {
                net.JoinRoomWithCode(code);
            }
            else
            {
                StopSafetyTimeout();
                Debug.LogError("[RoomActions] NetWorkManager not found!");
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
