using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.UI
{
    public class PasswordVisibilityToggle : MonoBehaviour
    {
        [SerializeField] private TMP_InputField targetPasswordField;
        [SerializeField] private Image eyeIcon;

        private bool _isShowingPassword = false;

        private void Start()
        {
            var btn = GetComponent<Button>();
            if (btn != null && !HasPersistentToggleListener(btn))
            {
                btn.onClick.RemoveListener(ToggleVisibility);
                btn.onClick.AddListener(ToggleVisibility);
            }

            if (targetPasswordField != null)
                _isShowingPassword = targetPasswordField.contentType != TMP_InputField.ContentType.Password;
        }

        private bool HasPersistentToggleListener(Button btn)
        {
            int count = btn.onClick.GetPersistentEventCount();
            for (int i = 0; i < count; i++)
            {
                if (btn.onClick.GetPersistentTarget(i) == this &&
                    btn.onClick.GetPersistentMethodName(i) == nameof(ToggleVisibility))
                {
                    return true;
                }
            }
            return false;
        }

        public void SetTarget(TMP_InputField field, Image icon)
        {
            targetPasswordField = field;
            eyeIcon = icon;
        }

        public void ToggleVisibility()
        {
            if (targetPasswordField == null) return;

            _isShowingPassword = !_isShowingPassword;
            targetPasswordField.contentType = _isShowingPassword 
                ? TMP_InputField.ContentType.Standard 
                : TMP_InputField.ContentType.Password;

            targetPasswordField.ForceLabelUpdate();

            if (eyeIcon != null)
            {
                eyeIcon.color = _isShowingPassword 
                    ? new Color(0.2f, 0.85f, 0.95f, 1f) 
                    : new Color(0.92f, 0.95f, 0.98f, 0.95f);
            }
        }
    }
}
