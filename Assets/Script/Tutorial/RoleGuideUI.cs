using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using OUTBREAK.Core;

namespace Outbreak.Tutorial
{
    /// <summary>
    /// Concrete View (SRP / ISP) that renders the 4-tab Field Guide (Notebook or Bio-Overlay theme).
    /// </summary>
    public class RoleGuideUI : MonoBehaviour, IRoleGuideView
    {
        public static RoleGuideUI Instance { get; private set; }

        [Header("Root & Theme")]
        [SerializeField] private GameObject rootPanel;
        [SerializeField] private Image panelBackground;
        [SerializeField] private Color notebookBgColor = new Color(0.11f, 0.12f, 0.14f, 0.96f);
        [SerializeField] private Color bioOverlayBgColor = new Color(0.06f, 0.11f, 0.08f, 0.96f);

        [Header("Header")]
        [SerializeField] private TMP_Text headerTitleText;
        [SerializeField] private TMP_Text subtitleText;
        [SerializeField] private Image accentBar;

        [Header("Tabs (4 tabs)")]
        [SerializeField] private Button[] tabButtons = new Button[4];
        [SerializeField] private TMP_Text[] tabLabels = new TMP_Text[4];

        [Header("Body")]
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private Image illustrationImage;

        [Header("Controls")]
        [SerializeField] private Toggle dontShowAgainToggle;
        [SerializeField] private Button closeButton;

        public event Action<PlayerRole, bool> OnDontShowAgainChanged;

        public bool IsOpen => rootPanel != null && rootPanel.activeSelf;

        private RoleGuideContentSO _currentContent;
        private CursorLockMode _previousLockMode;
        private bool _previousCursorVisible;

        private void LateUpdate()
        {
            if (IsOpen)
            {
                if (Cursor.lockState != CursorLockMode.None)
                    Cursor.lockState = CursorLockMode.None;
                if (!Cursor.visible)
                    Cursor.visible = true;
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (closeButton != null)
                closeButton.onClick.AddListener(Close);

            if (dontShowAgainToggle != null)
                dontShowAgainToggle.onValueChanged.AddListener(HandleDontShowChanged);

            for (int i = 0; i < tabButtons.Length; i++)
            {
                int index = i;
                if (tabButtons[i] != null)
                    tabButtons[i].onClick.AddListener(() => SelectTab(index));
            }

            if (rootPanel != null)
                rootPanel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void Open(RoleGuideContentSO content, bool isAlreadySeen)
        {
            if (content == null || rootPanel == null) return;

            _currentContent = content;
            ApplyTheme(content);
            BindHeaderAndTabs(content);

            if (dontShowAgainToggle != null)
                dontShowAgainToggle.SetIsOnWithoutNotify(isAlreadySeen);

            if (!IsOpen)
            {
                _previousLockMode = Cursor.lockState;
                _previousCursorVisible = Cursor.visible;
            }

            rootPanel.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            SelectTab(0);
        }

        public void Close()
        {
            if (!IsOpen) return;

            rootPanel.SetActive(false);
            Cursor.lockState = _previousLockMode;
            Cursor.visible = _previousCursorVisible;
        }

        public void Toggle(RoleGuideContentSO content, bool isAlreadySeen)
        {
            if (IsOpen) Close();
            else Open(content, isAlreadySeen);
        }

        public void SelectTab(int index)
        {
            if (_currentContent == null || _currentContent.tabs == null) return;
            if (index < 0 || index >= _currentContent.tabs.Length) return;

            var tab = _currentContent.tabs[index];
            if (bodyText != null)
                bodyText.text = tab.bodyText;

            if (illustrationImage != null)
            {
                bool hasSprite = tab.illustration != null;
                illustrationImage.gameObject.SetActive(hasSprite);
                if (hasSprite)
                    illustrationImage.sprite = tab.illustration;
            }

            HighlightActiveTab(index);
        }

        private void HighlightActiveTab(int activeIndex)
        {
            Color activeColor = _currentContent != null
                ? _currentContent.accentColor
                : new Color(0.22f, 0.78f, 0.96f, 1f);
            Color inactiveColor = new Color(0.2f, 0.23f, 0.27f, 1f);

            for (int i = 0; i < tabButtons.Length; i++)
            {
                if (tabButtons[i] == null) continue;
                var img = tabButtons[i].GetComponent<Image>();
                if (img != null)
                    img.color = (i == activeIndex) ? new Color(activeColor.r, activeColor.g, activeColor.b, 0.35f) : inactiveColor;
            }
        }

        private void ApplyTheme(RoleGuideContentSO content)
        {
            if (panelBackground != null)
            {
                panelBackground.color = content.theme == RoleGuideTheme.BioOverlay
                    ? bioOverlayBgColor
                    : notebookBgColor;
            }

            if (accentBar != null)
                accentBar.color = content.accentColor;
        }

        private void BindHeaderAndTabs(RoleGuideContentSO content)
        {
            if (headerTitleText != null)
                headerTitleText.text = content.headerTitle;

            if (subtitleText != null)
                subtitleText.text = content.subtitle;

            int count = Mathf.Min(tabLabels.Length, content.tabs != null ? content.tabs.Length : 0);
            for (int i = 0; i < count; i++)
            {
                if (tabLabels[i] != null)
                    tabLabels[i].text = content.tabs[i].tabTitle;
            }
        }

        private void HandleDontShowChanged(bool isOn)
        {
            if (_currentContent != null)
                OnDontShowAgainChanged?.Invoke(_currentContent.role, isOn);
        }
    }
}
