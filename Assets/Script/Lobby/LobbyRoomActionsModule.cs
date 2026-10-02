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
                var tr = transform.Find("Btn_CreateRoom");
                if (tr != null) btnCreateRoom = tr.GetComponent<Button>();
            }

            if (inputJoinCode == null)
            {
                var tr = transform.Find("Input_JoinCode");
                if (tr != null) inputJoinCode = tr.GetComponent<TMP_InputField>();
            }

            if (btnJoinRoom == null)
            {
                var tr = transform.Find("Btn_JoinRoom");
                if (tr != null) btnJoinRoom = tr.GetComponent<Button>();
            }

            if (btnCreateRoom == null || inputJoinCode == null || btnJoinRoom == null)
            {
                BuildProceduralUI();
            }
        }

        private void BuildProceduralUI()
        {
            RectTransform rootRect = GetComponent<RectTransform>();
            if (rootRect == null) rootRect = gameObject.AddComponent<RectTransform>();

            rootRect.anchorMin = new Vector2(0f, 1f);
            rootRect.anchorMax = new Vector2(0f, 1f);
            rootRect.pivot = new Vector2(0f, 1f);
            rootRect.anchoredPosition = new Vector2(60f, -95f);
            rootRect.sizeDelta = new Vector2(360f, 42f);
            transform.SetSiblingIndex(2);

            var bg = GetComponent<Image>();
            if (bg == null) bg = gameObject.AddComponent<Image>();
            bg.color = new Color(0.027f, 0.082f, 0.125f, 0.90f);

            // Nút Tạo Phòng
            if (btnCreateRoom == null)
            {
                var cbObj = new GameObject("Btn_CreateRoom", typeof(RectTransform), typeof(Image), typeof(Button));
                cbObj.transform.SetParent(transform, false);
                var cbRect = cbObj.GetComponent<RectTransform>();
                cbRect.anchorMin = new Vector2(0f, 0.5f);
                cbRect.anchorMax = new Vector2(0f, 0.5f);
                cbRect.pivot = new Vector2(0f, 0.5f);
                cbRect.anchoredPosition = new Vector2(6f, 0f);
                cbRect.sizeDelta = new Vector2(105f, 30f);

                cbObj.GetComponent<Image>().color = new Color(0.12f, 0.72f, 0.48f, 0.95f);
                btnCreateRoom = cbObj.GetComponent<Button>();

                var txtObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
                txtObj.transform.SetParent(cbObj.transform, false);
                var trRect = txtObj.GetComponent<RectTransform>();
                trRect.anchorMin = Vector2.zero;
                trRect.anchorMax = Vector2.one;
                trRect.sizeDelta = Vector2.zero;
                var tmp = txtObj.GetComponent<TextMeshProUGUI>();
                tmp.text = "TẠO PHÒNG";
                tmp.fontSize = 12f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.color = Color.white;
                tmp.alignment = TextAlignmentOptions.Center;
            }

            // Input Join Code
            if (inputJoinCode == null)
            {
                var inObj = new GameObject("Input_JoinCode", typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
                inObj.transform.SetParent(transform, false);
                var inRect = inObj.GetComponent<RectTransform>();
                inRect.anchorMin = new Vector2(0f, 0.5f);
                inRect.anchorMax = new Vector2(0f, 0.5f);
                inRect.pivot = new Vector2(0f, 0.5f);
                inRect.anchoredPosition = new Vector2(120f, 0f);
                inRect.sizeDelta = new Vector2(175f, 30f);

                inObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.4f);
                inputJoinCode = inObj.GetComponent<TMP_InputField>();
                inputJoinCode.characterLimit = 8;

                var txtObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
                txtObj.transform.SetParent(inObj.transform, false);
                var trRect = txtObj.GetComponent<RectTransform>();
                trRect.anchorMin = Vector2.zero;
                trRect.anchorMax = Vector2.one;
                trRect.sizeDelta = Vector2.zero;
                var tmp = txtObj.GetComponent<TextMeshProUGUI>();
                tmp.fontSize = 13f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.color = new Color(0f, 0.9f, 1f, 1f);
                tmp.alignment = TextAlignmentOptions.Center;
                inputJoinCode.textComponent = tmp;

                var phObj = new GameObject("Placeholder", typeof(RectTransform), typeof(TextMeshProUGUI));
                phObj.transform.SetParent(inObj.transform, false);
                var phRect = phObj.GetComponent<RectTransform>();
                phRect.anchorMin = Vector2.zero;
                phRect.anchorMax = Vector2.one;
                phRect.sizeDelta = Vector2.zero;
                var phTmp = phObj.GetComponent<TextMeshProUGUI>();
                phTmp.text = "NHẬP MÃ...";
                phTmp.fontSize = 11.5f;
                phTmp.color = new Color(0.5f, 0.7f, 0.8f, 0.6f);
                phTmp.alignment = TextAlignmentOptions.Center;
                inputJoinCode.placeholder = phTmp;
            }

            // Nút Vào Phòng
            if (btnJoinRoom == null)
            {
                var jbObj = new GameObject("Btn_JoinRoom", typeof(RectTransform), typeof(Image), typeof(Button));
                jbObj.transform.SetParent(transform, false);
                var jbRect = jbObj.GetComponent<RectTransform>();
                jbRect.anchorMin = new Vector2(1f, 0.5f);
                jbRect.anchorMax = new Vector2(1f, 0.5f);
                jbRect.pivot = new Vector2(1f, 0.5f);
                jbRect.anchoredPosition = new Vector2(-6f, 0f);
                jbRect.sizeDelta = new Vector2(50f, 30f);

                jbObj.GetComponent<Image>().color = new Color(0f, 0.72f, 0.85f, 0.95f);
                btnJoinRoom = jbObj.GetComponent<Button>();

                var txtObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
                txtObj.transform.SetParent(jbObj.transform, false);
                var trRect = txtObj.GetComponent<RectTransform>();
                trRect.anchorMin = Vector2.zero;
                trRect.anchorMax = Vector2.one;
                trRect.sizeDelta = Vector2.zero;
                var tmp = txtObj.GetComponent<TextMeshProUGUI>();
                tmp.text = "VÀO";
                tmp.fontSize = 12f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.color = Color.white;
                tmp.alignment = TextAlignmentOptions.Center;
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
        }

        private void OnDisable()
        {
            if (btnCreateRoom != null) btnCreateRoom.onClick.RemoveListener(HandleCreateRoomClicked);
            if (btnJoinRoom != null) btnJoinRoom.onClick.RemoveListener(HandleJoinRoomClicked);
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

            // Chờ Client kết nối thành công vào phòng (tối đa 6 giây)
            float elapsed = 0f;
            while (elapsed < 6f)
            {
                if (net != null && net.runner != null && net.runner.IsRunning && net.runner.IsCloudReady)
                {
                    OnRoomEntered?.Invoke(code, false);
                    return;
                }
                await System.Threading.Tasks.Task.Delay(100);
                elapsed += 0.1f;
            }

            // Nếu sau 6s chưa vào được thì mở lại tương tác để thử lại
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
