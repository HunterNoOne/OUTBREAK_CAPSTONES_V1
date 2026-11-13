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
            if (string.IsNullOrEmpty(username)) username = "Chưa đăng nhập";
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
                    txtGoogleStatus.text = $"<color=#00FFA3>[ĐÃ BẢO VỆ] {linkedEmail}</color>";
                }
                if (btnLinkGoogle != null)
                {
                    btnLinkGoogle.interactable = false;
                    var btnText = btnLinkGoogle.GetComponentInChildren<TextMeshProUGUI>();
                    if (btnText != null) btnText.text = "ĐÃ LIÊN KẾT";
                }
            }
            else
            {
                if (txtGoogleStatus != null)
                {
                    txtGoogleStatus.text = "<color=#FFA07A>[CHƯA LIÊN KẾT] Dễ mất dữ liệu</color>";
                }
                if (btnLinkGoogle != null)
                {
                    btnLinkGoogle.interactable = true;
                    var btnText = btnLinkGoogle.GetComponentInChildren<TextMeshProUGUI>();
                    if (btnText != null) btnText.text = "LIÊN KẾT GOOGLE";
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
                    txtLinkStatus.text = "<color=#00FFA3>Đã sao chép UID vào bộ nhớ tạm!</color>";
                }
            }
        }

        public void LinkGoogle(Button btnLinkGoogle, TextMeshProUGUI txtLinkStatus, Action onComplete)
        {
            if (FirebaseAuthManager.Instance == null) return;

            if (txtLinkStatus != null)
            {
                txtLinkStatus.text = "<color=#00E5FF>Đang mở trình duyệt để liên kết Google...</color>";
            }
            if (btnLinkGoogle != null) btnLinkGoogle.interactable = false;

            FirebaseAuthManager.Instance.LinkGoogleAccount((success, message) =>
            {
                if (success)
                {
                    if (txtLinkStatus != null)
                    {
                        txtLinkStatus.text = $"<color=#00FFA3>Liên kết thành công: {message}</color>";
                    }
                }
                else
                {
                    if (txtLinkStatus != null)
                    {
                        txtLinkStatus.text = $"<color=#FF4444>Liên kết thất bại: {message}</color>";
                    }
                    if (btnLinkGoogle != null) btnLinkGoogle.interactable = true;
                }
                onComplete?.Invoke();
            });
        }
    }
}

