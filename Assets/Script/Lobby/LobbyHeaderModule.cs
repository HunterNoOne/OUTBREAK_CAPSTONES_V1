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
                var settingsTr = transform.parent.Find("Header_TopBar/Btn_Settings") ?? transform.parent.Find("Btn_Settings");
                if (settingsTr != null) btnSettings = settingsTr.GetComponent<Button>();
            }
        }

        private void OnEnable()
        {
            if (btnCopyRoomCode != null) btnCopyRoomCode.onClick.AddListener(HandleCopyClicked);
            if (btnSettings != null) btnSettings.onClick.AddListener(HandleSettingsClicked);
            if (btnExitRoom != null) btnExitRoom.onClick.AddListener(HandleExitClicked);
        }

        private void OnDisable()
        {
            if (btnCopyRoomCode != null) btnCopyRoomCode.onClick.RemoveListener(HandleCopyClicked);
            if (btnSettings != null) btnSettings.onClick.RemoveListener(HandleSettingsClicked);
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
            if (settingsModal != null)
            {
                settingsModal.gameObject.SetActive(!settingsModal.gameObject.activeSelf);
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
