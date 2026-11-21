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
        [SerializeField] private TMP_Text txtUsername;
        [SerializeField] private Image imgAvatar;
        [SerializeField] private TextMeshProUGUI txtAccountName;
        [SerializeField] private Button btnEditNickname;
        [SerializeField] private LobbyNicknameModal nicknameModal;

        [Header("Currency Badge")]
        [SerializeField] private TextMeshProUGUI txtCurrencyBadge;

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

            if (txtCurrencyBadge == null)
            {
                var tr = transform.Find("Currency_Badge") ??
                         transform.Find("Header_TopRight_Bar/Currency_Badge") ??
                         (transform.parent != null ? transform.parent.Find("Header_TopRight_Bar/Currency_Badge") ?? transform.parent.Find("Header_TopBar/Header_TopRight_Bar/Currency_Badge") : null);

                if (tr == null && transform.root != null)
                {
                    foreach (var t in transform.root.GetComponentsInChildren<Transform>(true))
                    {
                        if (t != null && t.gameObject.name == "Currency_Badge")
                        {
                            tr = t;
                            break;
                        }
                    }
                }

                if (tr != null)
                {
                    txtCurrencyBadge = tr.GetComponentInChildren<TextMeshProUGUI>(true);
                }
            }

            EnsureAccountNameUI();
            EnsureNicknameModal();
        }

        private void OnEnable()
        {
            if (btnCopyRoomCode != null) btnCopyRoomCode.onClick.AddListener(HandleCopyClicked);
            if (btnExitRoom != null) btnExitRoom.onClick.AddListener(HandleExitClicked);
            if (btnEditNickname != null) btnEditNickname.onClick.AddListener(HandleEditNicknameClicked);

            PlayerProfileManager.OnNicknameChanged -= HandleNicknameChanged;
            PlayerProfileManager.OnNicknameChanged += HandleNicknameChanged;

            LobbyShopManager.OnCoinsChanged -= HandleCoinsChanged;
            LobbyShopManager.OnCoinsChanged += HandleCoinsChanged;

            UpdateAccountProfile();
            UpdateCurrencyBadge();
        }

        private void OnDisable()
        {
            if (btnCopyRoomCode != null) btnCopyRoomCode.onClick.RemoveListener(HandleCopyClicked);
            if (btnExitRoom != null) btnExitRoom.onClick.RemoveListener(HandleExitClicked);
            if (btnEditNickname != null) btnEditNickname.onClick.RemoveListener(HandleEditNicknameClicked);

            PlayerProfileManager.OnNicknameChanged -= HandleNicknameChanged;
            LobbyShopManager.OnCoinsChanged -= HandleCoinsChanged;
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
                if (txtUsername == null && txtAccountName == null)
                {
                    var tr = rightGroup.Find("UserProfile_Panel/Txt_Username") ?? rightGroup.Find("Txt_AccountName");
                    if (tr != null) txtUsername = tr.GetComponent<TMP_Text>();
                }
            }
        }

        public void EnsureNicknameModal()
        {
            if (nicknameModal == null)
            {
                nicknameModal = GetComponentInChildren<LobbyNicknameModal>(true);
                if (nicknameModal == null && transform.parent != null)
                {
                    nicknameModal = transform.parent.GetComponentInChildren<LobbyNicknameModal>(true);
                }
                if (nicknameModal == null)
                {
                    nicknameModal = FindFirstObjectByType<LobbyNicknameModal>(FindObjectsInactive.Include);
                }
            }

            if (btnEditNickname == null && transform.parent != null)
            {
                var profileCard = transform.parent.Find("Header_TopRight_Bar/UserProfile_Card") ?? transform.Find("Header_TopRight_Bar/UserProfile_Card");
                if (profileCard != null)
                {
                    btnEditNickname = profileCard.GetComponent<Button>() ?? profileCard.gameObject.AddComponent<Button>();
                }
            }
        }

        public void HandleEditNicknameClicked()
        {
            EnsureNicknameModal();
            if (nicknameModal != null)
            {
                nicknameModal.Open();
            }
            else if (LobbyNicknameModal.Instance != null)
            {
                LobbyNicknameModal.Instance.Open();
            }
            else
            {
                Debug.LogWarning("[LobbyHeaderModule] Không tìm thấy LobbyNicknameModal trong Scene!");
            }
        }

        private void HandleNicknameChanged(string newName)
        {
            UpdateAccountProfile();
        }

        private void HandleCoinsChanged(int newCoins)
        {
            UpdateCurrencyBadge();
        }

        public void UpdateCurrencyBadge()
        {
            if (txtCurrencyBadge == null)
            {
                var tr = transform.Find("Currency_Badge") ??
                         transform.Find("Header_TopRight_Bar/Currency_Badge") ??
                         (transform.parent != null ? transform.parent.Find("Header_TopRight_Bar/Currency_Badge") ?? transform.parent.Find("Header_TopBar/Header_TopRight_Bar/Currency_Badge") : null);

                if (tr == null && transform.root != null)
                {
                    foreach (var t in transform.root.GetComponentsInChildren<Transform>(true))
                    {
                        if (t != null && t.gameObject.name == "Currency_Badge")
                        {
                            tr = t;
                            break;
                        }
                    }
                }

                if (tr != null) txtCurrencyBadge = tr.GetComponentInChildren<TextMeshProUGUI>(true);
            }

            int coins = LobbyShopManager.GetCoins();
            if (txtCurrencyBadge != null)
            {
                txtCurrencyBadge.text = coins.ToString("N0");
            }
            else
            {
                LobbyShopManager.RefreshCurrencyBadgeDirectly();
            }
        }

        public void UpdateAccountProfile()
        {
            EnsureAccountNameUI();

            string username = PlayerProfileManager.GetNickname();

            if (txtUsername != null)
            {
                txtUsername.text = username;
                txtUsername.overflowMode = TextOverflowModes.Ellipsis;
                txtUsername.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            }
            else if (txtAccountName != null)
            {
                txtAccountName.text = username;
                txtAccountName.overflowMode = TextOverflowModes.Ellipsis;
                txtAccountName.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            }

            UpdateCurrencyBadge();
        }

        public void HandleExitClicked()
        {
            if (LobbyCoordinator.Instance != null && LobbyCoordinator.Instance.IsInRoom)
            {
                LobbyCoordinator.Instance.LeaveRoom();
                return;
            }

            var net = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
            if (net != null && net.runner != null)
            {
                net.runner.Shutdown();
            }
            string loginScene = UnityEngine.Application.CanStreamedLevelBeLoaded("Trieu_Login") ? "Trieu_Login" : "Phuc_Login";
            UnityEngine.SceneManagement.SceneManager.LoadScene(loginScene);
        }
    }
}
