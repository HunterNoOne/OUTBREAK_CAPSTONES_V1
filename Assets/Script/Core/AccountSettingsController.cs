using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Core
{
    /// <summary>
    /// Bộ điều khiển giao diện tài khoản (Account Settings Panel):
    /// - Quản lý hiển thị Username, UID, Nickname từ GameSession và PlayerProfileManager.
    /// - Quản lý sao chép UID vào Clipboard.
    /// - Quản lý trạng thái và hành động liên kết Google Account qua FirebaseAuthManager.
    /// - Null-safe đối với UI Buttons và Text labels.
    /// </summary>
    public class AccountSettingsController : MonoBehaviour
    {
        public void RefreshAccountUI(TextMeshProUGUI txtUsername, TextMeshProUGUI txtUID, TextMeshProUGUI txtNickname,
                                     TextMeshProUGUI txtGoogleStatus, Button btnLinkGoogle)
        {
            string username = GameSession.CurrentUser?.username;
            if (string.IsNullOrEmpty(username)) username = "NOT LOGIN YET";
            if (txtUsername != null) txtUsername.text = username;

            string uid = GameSession.CurrentUser?.uid;
            if (string.IsNullOrEmpty(uid)) uid = "---";
            if (txtUID != null) txtUID.text = uid;

            string nick = PlayerProfileManager.GetNickname();
            if (string.IsNullOrEmpty(nick)) nick = username;
            if (txtNickname != null) txtNickname.text = nick;

            if (FirebaseAuthManager.Instance != null && FirebaseAuthManager.Instance.IsGoogleLinked(out string linkedEmail))
            {
                if (txtGoogleStatus != null)
                {
                    txtGoogleStatus.text = $"<color=#00FFA3>[SECURED] {linkedEmail}</color>";
                }
                if (btnLinkGoogle != null)
                {
                    btnLinkGoogle.interactable = false;
                    var btnText = btnLinkGoogle.GetComponentInChildren<TextMeshProUGUI>();
                    if (btnText != null) btnText.text = "LINKED";
                }
            }
            else
            {
                if (txtGoogleStatus != null)
                {
                    txtGoogleStatus.text = "<color=#FFA07A>[UNLINKED] Might Lose System</color>";
                }
                if (btnLinkGoogle != null)
                {
                    btnLinkGoogle.interactable = true;
                    var btnText = btnLinkGoogle.GetComponentInChildren<TextMeshProUGUI>();
                    if (btnText != null) btnText.text = "GOOGLE LINK";
                }
            }
        }

        public void CopyUIDToClipboard(TextMeshProUGUI txtUID, TextMeshProUGUI txtLinkStatus)
        {
            string uid = txtUID ? txtUID.text : "";
            if (!string.IsNullOrEmpty(uid) && uid != "---")
            {
                GUIUtility.systemCopyBuffer = uid;
                if (txtLinkStatus != null)
                {
                    txtLinkStatus.text = "<color=#00FFA3>UID copied to clipboard!</color>";
                }
            }
        }

        public void LinkGoogle(Button btnLinkGoogle, TextMeshProUGUI txtLinkStatus, Action onComplete)
        {
            if (FirebaseAuthManager.Instance == null) return;

            if (txtLinkStatus != null)
            {
                txtLinkStatus.text = "<color=#00E5FF>Opening browser to follow Google Link...</color>";
            }
            if (btnLinkGoogle != null) btnLinkGoogle.interactable = false;

            FirebaseAuthManager.Instance.LinkGoogleAccount((success, message) =>
            {
                if (success)
                {
                    if (txtLinkStatus != null)
                    {
                        txtLinkStatus.text = $"<color=#00FFA3>Linked Successfully: {message}</color>";
                    }
                }
                else
                {
                    if (txtLinkStatus != null)
                    {
                        txtLinkStatus.text = $"<color=#FF4444>Linked Failed: {message}</color>";
                    }
                    if (btnLinkGoogle != null) btnLinkGoogle.interactable = true;
                }
                onComplete?.Invoke();
            });
        }
    }
}

