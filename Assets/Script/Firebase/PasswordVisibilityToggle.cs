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
            if (btn != null)
            {
                btn.onClick.AddListener(ToggleVisibility);
            }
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
