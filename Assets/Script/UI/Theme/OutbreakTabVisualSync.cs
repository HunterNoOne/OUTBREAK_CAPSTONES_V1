using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.UI
{
    /// <summary>
    /// Keeps Login / Register tab visuals synced with UI_Kit tab / tab_selected sprites
    /// without modifying LoginUIController logic.
    /// </summary>
    public class OutbreakTabVisualSync : MonoBehaviour
    {
        [SerializeField] private OutbreakUITheme theme;
        [SerializeField] private GameObject loginTab;
        [SerializeField] private GameObject registerTab;
        [SerializeField] private Image loginTabImage;
        [SerializeField] private TextMeshProUGUI loginTabText;
        [SerializeField] private Image registerTabImage;
        [SerializeField] private TextMeshProUGUI registerTabText;

        private bool _lastLoginActive;
        private bool _lastRegisterActive;
        private bool _initialized;

        private void LateUpdate()
        {
            bool loginActive = loginTab != null && loginTab.activeSelf;
            bool registerActive = registerTab != null && registerTab.activeSelf;

            if (_initialized && loginActive == _lastLoginActive && registerActive == _lastRegisterActive)
                return;

            _initialized = true;
            _lastLoginActive = loginActive;
            _lastRegisterActive = registerActive;

            if (theme == null) theme = OutbreakUITheme.Load();
            if (theme == null) return;

            ApplyTabState(loginTabImage, loginTabText, loginActive);
            ApplyTabState(registerTabImage, registerTabText, registerActive);
        }

        private void ApplyTabState(Image img, TextMeshProUGUI txt, bool active)
        {
            if (img != null)
            {
                img.sprite = active ? theme.tabSelected : theme.tab;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
            }
            if (txt != null)
            {
                txt.color = active ? theme.colorPrimary : theme.colorTextMuted;
            }
        }
    }
}
