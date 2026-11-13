using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.UI
{
    /// <summary>
    /// Component điều khiển chuyển đổi mượt mà giữa Tab Đăng Nhập và Tab Đăng Ký,
    /// cập nhật màu sắc Tab và ẩn/hiện các Form tương ứng.
    /// </summary>
    [DisallowMultipleComponent]
    public class LoginTabSwitcher : MonoBehaviour
    {
        [Header("Tab Buttons")]
        [SerializeField] private Button tabLoginBtn;
        [SerializeField] private Button tabRegisterBtn;

        [Header("Tab Visuals")]
        [SerializeField] private Image tabLoginImg;
        [SerializeField] private Image tabRegisterImg;
        [SerializeField] private TextMeshProUGUI tabLoginText;
        [SerializeField] private TextMeshProUGUI tabRegisterText;

        [Header("Forms")]
        [SerializeField] private GameObject loginForm;
        [SerializeField] private GameObject registerForm;

        [Header("Visual Colors")]
        [SerializeField] private Color activeBgColor = new Color(0.055f, 0.227f, 0.271f, 1f); // Xanh ngọc đậm #0E3A45
        [SerializeField] private Color activeTextColor = Color.white;
        [SerializeField] private Color inactiveBgColor = Color.clear; // Nền trong suốt
        [SerializeField] private Color inactiveTextColor = new Color(0.392f, 0.455f, 0.545f, 1f); // Xám #64748B

        private void Awake()
        {
            if (tabLoginBtn != null)
            {
                tabLoginBtn.onClick.RemoveListener(SelectLoginTab);
                tabLoginBtn.onClick.AddListener(SelectLoginTab);
            }

            if (tabRegisterBtn != null)
            {
                tabRegisterBtn.onClick.RemoveListener(SelectRegisterTab);
                tabRegisterBtn.onClick.AddListener(SelectRegisterTab);
            }
        }

        private void Start()
        {
            SelectLoginTab();
        }

        [ContextMenu("Chuyển sang Tab Đăng Nhập")]
        public void SelectLoginTab()
        {
            if (loginForm != null) loginForm.SetActive(true);
            if (registerForm != null) registerForm.SetActive(false);

            if (tabLoginImg != null) tabLoginImg.color = activeBgColor;
            if (tabLoginText != null)
            {
                tabLoginText.color = activeTextColor;
                tabLoginText.fontSize = 18;
                tabLoginText.fontStyle = FontStyles.Bold;
            }

            if (tabRegisterImg != null) tabRegisterImg.color = inactiveBgColor;
            if (tabRegisterText != null)
            {
                tabRegisterText.color = inactiveTextColor;
                tabRegisterText.fontSize = 18;
                tabRegisterText.fontStyle = FontStyles.Bold;
            }
        }

        [ContextMenu("Chuyển sang Tab Đăng Ký")]
        public void SelectRegisterTab()
        {
            if (loginForm != null) loginForm.SetActive(false);
            if (registerForm != null)
            {
                registerForm.SetActive(true);
                var emailTr = registerForm.transform.Find("Input_RegEmail");
                if (emailTr != null) emailTr.gameObject.SetActive(false);
            }

            if (tabLoginImg != null) tabLoginImg.color = inactiveBgColor;
            if (tabLoginText != null)
            {
                tabLoginText.color = inactiveTextColor;
                tabLoginText.fontSize = 18;
                tabLoginText.fontStyle = FontStyles.Bold;
            }

            if (tabRegisterImg != null) tabRegisterImg.color = activeBgColor;
            if (tabRegisterText != null)
            {
                tabRegisterText.color = activeTextColor;
                tabRegisterText.fontSize = 18;
                tabRegisterText.fontStyle = FontStyles.Bold;
            }
        }

        public void Setup(
            Button btnLogin, Button btnReg,
            Image imgLogin, Image imgReg,
            TextMeshProUGUI txtLogin, TextMeshProUGUI txtReg,
            GameObject formLogin, GameObject formReg)
        {
            tabLoginBtn = btnLogin;
            tabRegisterBtn = btnReg;
            tabLoginImg = imgLogin;
            tabRegisterImg = imgReg;
            tabLoginText = txtLogin;
            tabRegisterText = txtReg;
            loginForm = formLogin;
            registerForm = formReg;
        }
    }
}
