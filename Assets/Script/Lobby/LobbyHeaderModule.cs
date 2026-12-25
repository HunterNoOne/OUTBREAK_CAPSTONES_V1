using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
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

        [Header("Character Select")]
        [SerializeField] private Button btnCharacterSelect;
        [SerializeField] private LobbyCharacterSelectModal characterSelectModal;

        private string currentCode = "OUT-2026";
        private Coroutine feedbackCoroutine;

        private void OnEnable()
        {
            if (btnCopyRoomCode != null) btnCopyRoomCode.onClick.AddListener(HandleCopyClicked);
            if (btnExitRoom != null) btnExitRoom.onClick.AddListener(HandleExitClicked);
            if (btnEditNickname != null) btnEditNickname.onClick.AddListener(HandleEditNicknameClicked);
            if (btnCharacterSelect != null) btnCharacterSelect.onClick.AddListener(HandleCharacterSelectClicked);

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
            if (btnCharacterSelect != null) btnCharacterSelect.onClick.RemoveListener(HandleCharacterSelectClicked);

            PlayerProfileManager.OnNicknameChanged -= HandleNicknameChanged;
            LobbyShopManager.OnCoinsChanged -= HandleCoinsChanged;
        }

        public void SetRoomCode(string code)
        {
            currentCode = code;
            if (txtRoomCode != null)
            {
                txtRoomCode.text = $"ROOM CODE: {code}";
            }
        }

        public void HandleCopyClicked()
        {
            GUIUtility.systemCopyBuffer = currentCode;
            Debug.Log($"<color=#00FF88>[HeaderModule] Copied Room Code: {currentCode}</color>");

            if (txtCopyFeedback != null)
            {
                if (feedbackCoroutine != null) StopCoroutine(feedbackCoroutine);
                feedbackCoroutine = StartCoroutine(ShowFeedbackRoutine());
            }
        }

        private IEnumerator ShowFeedbackRoutine()
        {
            txtCopyFeedback.gameObject.SetActive(true);
            txtCopyFeedback.text = "COPIED!";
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

        public void HandleEditNicknameClicked()
        {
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

        public void HandleCharacterSelectClicked()
        {
            if (characterSelectModal != null)
            {
                characterSelectModal.Open();
            }
            else if (LobbyCharacterSelectModal.Instance != null)
            {
                LobbyCharacterSelectModal.Instance.Open();
            }
            else
            {
                Debug.LogWarning("[LobbyHeaderModule] Không tìm thấy LobbyCharacterSelectModal trong Scene!");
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

        public async void HandleExitClicked()
        {
            if (LobbyCoordinator.Instance != null && LobbyCoordinator.Instance.IsInRoom)
            {
                LobbyCoordinator.Instance.LeaveRoom();
                return;
            }

            var net = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
            if (net != null && net.runner != null)
            {
                await net.ShutdownRunnerSafe();
            }
            string loginScene = FirebaseAuthManager.ResolveLoginSceneName();
            OUTBREAK.Game.LoadingScreenManager.LoadSceneAsyncSafe(loginScene);
        }
    }
}
