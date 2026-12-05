using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Core
{
    public class AccountSettingsController : MonoBehaviour
    {
        [Header("Account UI")]
        [SerializeField] private TextMeshProUGUI txtUsername;
        [SerializeField] private TextMeshProUGUI txtPlayerUID;
        [SerializeField] private Button btnCopyUID;
        [SerializeField] private TextMeshProUGUI txtNickname;
        [SerializeField] private Button btnEditNickname;
        [SerializeField] private TextMeshProUGUI txtGoogleStatus;
        [SerializeField] private Button btnLinkGoogle;
        [SerializeField] private TextMeshProUGUI txtLinkStatus;

        private Action _onEditNickname;

        public void BindUI(Action onEditNickname)
        {
            UnbindUI();
            _onEditNickname = onEditNickname;

            if (btnCopyUID != null)      btnCopyUID.onClick.AddListener(HandleCopyUIDClicked);
            if (btnEditNickname != null) btnEditNickname.onClick.AddListener(HandleEditNicknameClicked);
            if (btnLinkGoogle != null)   btnLinkGoogle.onClick.AddListener(HandleLinkGoogleClicked);
        }

        public void UnbindUI()
        {
            if (btnCopyUID != null)      btnCopyUID.onClick.RemoveListener(HandleCopyUIDClicked);
            if (btnEditNickname != null) btnEditNickname.onClick.RemoveListener(HandleEditNicknameClicked);
            if (btnLinkGoogle != null)   btnLinkGoogle.onClick.RemoveListener(HandleLinkGoogleClicked);
            _onEditNickname = null;
        }

        public void RefreshAccountUI()
        {
            RefreshAccountUI(txtUsername, txtPlayerUID, txtNickname, txtGoogleStatus, btnLinkGoogle);
        }

        public void RefreshAccountUI(TextMeshProUGUI usernameText, TextMeshProUGUI uidText, TextMeshProUGUI nicknameText,
                                     TextMeshProUGUI googleStatusText, Button linkGoogleButton)
        {
            string username = GameSession.CurrentUser?.username;
            if (string.IsNullOrEmpty(username)) username = "NOT LOGIN YET";
            if (usernameText != null) usernameText.text = username;

            string uid = GameSession.CurrentUser?.uid;
            if (string.IsNullOrEmpty(uid)) uid = "---";
            if (uidText != null) uidText.text = uid;

            string nick = PlayerProfileManager.GetNickname();
            if (string.IsNullOrEmpty(nick)) nick = username;
            if (nicknameText != null) nicknameText.text = nick;

            if (FirebaseAuthManager.Instance != null && FirebaseAuthManager.Instance.IsGoogleLinked(out string linkedEmail))
            {
                if (googleStatusText != null)
                    googleStatusText.text = $"<color=#00FFA3>[SECURED] {linkedEmail}</color>";

                if (linkGoogleButton != null)
                {
                    linkGoogleButton.interactable = false;
                    var btnText = linkGoogleButton.GetComponentInChildren<TextMeshProUGUI>();
                    if (btnText != null) btnText.text = "LINKED";
                }
            }
            else
            {
                if (googleStatusText != null)
                    googleStatusText.text = "<color=#FFA07A>[UNLINKED] Might Lose System</color>";

                if (linkGoogleButton != null)
                {
                    linkGoogleButton.interactable = true;
                    var btnText = linkGoogleButton.GetComponentInChildren<TextMeshProUGUI>();
                    if (btnText != null) btnText.text = "GOOGLE LINK";
                }
            }
        }

        public void CopyUIDToClipboard(TextMeshProUGUI uidText, TextMeshProUGUI statusText)
        {
            string uid = uidText ? uidText.text : "";
            if (!string.IsNullOrEmpty(uid) && uid != "---")
            {
                GUIUtility.systemCopyBuffer = uid;
                if (statusText != null)
                    statusText.text = "<color=#00FFA3>UID copied to clipboard!</color>";
            }
        }

        public void LinkGoogle(Button linkGoogleButton, TextMeshProUGUI statusText, Action onComplete)
        {
            if (FirebaseAuthManager.Instance == null) return;

            if (statusText != null)
                statusText.text = "<color=#00E5FF>Opening browser to follow Google Link...</color>";

            if (linkGoogleButton != null) linkGoogleButton.interactable = false;

            FirebaseAuthManager.Instance.LinkGoogleAccount((success, message) =>
            {
                if (success)
                {
                    if (statusText != null)
                        statusText.text = $"<color=#00FFA3>Linked Successfully: {message}</color>";
                }
                else
                {
                    if (statusText != null)
                        statusText.text = $"<color=#FF4444>Linked Failed: {message}</color>";

                    if (linkGoogleButton != null) linkGoogleButton.interactable = true;
                }
                onComplete?.Invoke();
            });
        }

        private void HandleCopyUIDClicked() => CopyUIDToClipboard(txtPlayerUID, txtLinkStatus);
        private void HandleEditNicknameClicked() => _onEditNickname?.Invoke();
        private void HandleLinkGoogleClicked() => LinkGoogle(btnLinkGoogle, txtLinkStatus, RefreshAccountUI);
    }
}
