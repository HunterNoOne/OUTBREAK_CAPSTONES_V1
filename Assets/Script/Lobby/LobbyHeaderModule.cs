using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
    /// <summary>
    /// Module hiển thị mã phòng, xử lý nút Sao chép mã và nút Cài đặt.
    /// Gắn trực tiếp lên Area_RoomCode hoặc Header_TopBar.
    /// </summary>
    public class LobbyHeaderModule : MonoBehaviour
    {
        [Header("Room Code & Copy")]
        [SerializeField] private TextMeshProUGUI txtRoomCode;
        [SerializeField] private Button btnCopyRoomCode;
        [SerializeField] private TextMeshProUGUI txtCopyFeedback;

        [Header("Settings & Exit")]
        [SerializeField] private Button btnSettings;
        [SerializeField] private LobbySettingsModal settingsModal;
        [SerializeField] private Button btnExitRoom;

        [Header("Player Account Profile")]
        [SerializeField] private TextMeshProUGUI txtAccountName;

        private string currentCode = "OUT-2026";
        private Coroutine feedbackCoroutine;

        private void Reset() => AutoBind();
        private void Awake() => AutoBind();

        private void AutoBind()
        {
            if (txtRoomCode == null)
            {
                var tr = transform.Find("Txt_RoomCode");
                if (tr != null) txtRoomCode = tr.GetComponent<TextMeshProUGUI>();
            }

            if (btnCopyRoomCode == null)
            {
                var tr = transform.Find("Btn_CopyRoomCode");
                if (tr != null) btnCopyRoomCode = tr.GetComponent<Button>();
            }

            if (txtCopyFeedback == null)
            {
                var tr = transform.Find("Txt_CopyFeedback");
                if (tr != null) txtCopyFeedback = tr.GetComponent<TextMeshProUGUI>();
            }

            if (btnSettings == null && transform.parent != null)
            {
                var settingsTr = transform.parent.Find("Header_TopBar/Btn_Settings") ?? transform.parent.Find("Btn_Settings") ?? transform.parent.Find("RightStatusGroup/Btn_Settings");
                if (settingsTr != null) btnSettings = settingsTr.GetComponent<Button>();
            }

            EnsureAccountNameUI();
        }

        private void OnEnable()
        {
            if (btnCopyRoomCode != null) btnCopyRoomCode.onClick.AddListener(HandleCopyClicked);
            if (btnExitRoom != null) btnExitRoom.onClick.AddListener(HandleExitClicked);
            UpdateAccountProfile();
        }

        private void OnDisable()
        {
            if (btnCopyRoomCode != null) btnCopyRoomCode.onClick.RemoveListener(HandleCopyClicked);
            if (btnExitRoom != null) btnExitRoom.onClick.RemoveListener(HandleExitClicked);
        }

        public void SetRoomCode(string code)
        {
            currentCode = code;
            if (txtRoomCode != null)
            {
                txtRoomCode.text = $"MÃ PHÒNG: {code}";
            }
        }

        public void HandleCopyClicked()
        {
            GUIUtility.systemCopyBuffer = currentCode;
            Debug.Log($"<color=#00FF88>[HeaderModule] Đã chép mã phòng: {currentCode}</color>");

            if (txtCopyFeedback != null)
            {
                if (feedbackCoroutine != null) StopCoroutine(feedbackCoroutine);
                feedbackCoroutine = StartCoroutine(ShowFeedbackRoutine());
            }
        }

        private IEnumerator ShowFeedbackRoutine()
        {
            txtCopyFeedback.gameObject.SetActive(true);
            txtCopyFeedback.text = "ĐÃ SAO CHÉP!";
            yield return new WaitForSeconds(1.5f);
            txtCopyFeedback.gameObject.SetActive(false);
            feedbackCoroutine = null;
        }

        public void HandleSettingsClicked()
        {
            if (LobbyCoordinator.Instance != null)
            {
                LobbyCoordinator.Instance.EnsureSettingsModal();
            }
            if (settingsModal != null)
            {
                settingsModal.Open();
            }
        }

        public void EnsureAccountNameUI()
        {
            if (txtAccountName != null) return;

            Transform rightGroup = transform.Find("RightStatusGroup") ?? 
                                   (transform.parent != null ? transform.parent.Find("RightStatusGroup") ?? transform.parent.Find("Header_TopBar/RightStatusGroup") ?? transform.parent.Find("Header_Top/RightStatusGroup") : null);

            if (rightGroup != null)
            {
                var tr = rightGroup.Find("Txt_AccountName");
                if (tr != null)
                {
                    txtAccountName = tr.GetComponent<TextMeshProUGUI>();
                }
                else
                {
                    // Tạo một nhãn TextMeshProUGUI hiển thị tên người chơi ở góc trên bên phải
                    GameObject nameObj = new GameObject("Txt_AccountName");
                    nameObj.transform.SetParent(rightGroup, false);
                    nameObj.transform.SetSiblingIndex(0);

                    var rect = nameObj.AddComponent<RectTransform>();
                    rect.anchorMin = new Vector2(0f, 0.5f);
                    rect.anchorMax = new Vector2(0f, 0.5f);
                    rect.pivot = new Vector2(1f, 0.5f);
                    rect.anchoredPosition = new Vector2(-15f, 0f);
                    rect.sizeDelta = new Vector2(250f, 36f);

                    txtAccountName = nameObj.AddComponent<TextMeshProUGUI>();
                    txtAccountName.fontSize = 18;
                    txtAccountName.fontStyle = FontStyles.Bold;
                    txtAccountName.alignment = TextAlignmentOptions.Right;
                    txtAccountName.color = new Color(0.2f, 0.9f, 1f, 1f); // Neon Cyan
                }
            }
        }

        public void UpdateAccountProfile()
        {
            EnsureAccountNameUI();
            if (txtAccountName != null)
            {
                string username = (GameSession.CurrentUser != null && !string.IsNullOrEmpty(GameSession.CurrentUser.username))
                    ? GameSession.CurrentUser.username
                    : (Application.isEditor ? "Tester_Google" : "Khách");

                txtAccountName.text = $"👤 {username}";
            }
        }

        public void HandleExitClicked()
        {
            var net = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
            if (net != null && net.runner != null)
            {
                net.runner.Shutdown();
            }
            UnityEngine.SceneManagement.SceneManager.LoadScene("Dat_Login");
        }
    }
}
