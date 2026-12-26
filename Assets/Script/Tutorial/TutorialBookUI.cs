using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using OUTBREAK.Core;

namespace Outbreak.Tutorial
{
    /// <summary>
    /// Scene-based, Inspector-wired OUTBREAK Tutorial Book UI (SRP).
    /// No runtime UI creation — edit all visuals directly in Unity Scene View & Inspector.
    /// Press H to toggle, Esc to close.
    /// </summary>
    public sealed class TutorialBookUI : MonoBehaviour
    {
        public static TutorialBookUI Instance { get; private set; }
        public bool IsOpen => rootPanel != null && rootPanel.activeSelf;

        [Header("Data Asset")]
        [SerializeField] private TutorialCatalogSO catalogAsset;

        [Header("Root")]
        [SerializeField] private GameObject rootPanel;
        [SerializeField] private Button closeButton;
        [SerializeField] private GameObject[] extraUiToHide;

        [Header("Top Role Tabs")]
        [SerializeField] private Button survivorTabButton;
        [SerializeField] private Button dcaTabButton;
        [SerializeField] private Button infectedTabButton;

        [Header("Left Sidebar (Topics)")]
        [SerializeField] private Transform topicListContainer;
        [SerializeField] private Button topicButtonTemplate;

        [Header("Right Slide Panel")]
        [SerializeField] private Image slideImage;
        [SerializeField] private TMP_Text slideTitle;
        [SerializeField] private TMP_Text slideDescription;
        [SerializeField] private TMP_Text pageIndicator;
        [SerializeField] private Button prevButton;
        [SerializeField] private Button nextButton;

        private Dictionary<PlayerRole, List<TutorialTopic>> _catalog;
        private ITutorialImageLoader _imageLoader;
        private readonly Dictionary<PlayerRole, Image> _roleTabBgs = new Dictionary<PlayerRole, Image>();
        private readonly List<GameObject> _topicButtons = new List<GameObject>();

        private PlayerRole _currentRole = PlayerRole.Survivor;
        private int _currentTopicIndex;
        private int _currentSlideIndex;
        private CursorLockMode _prevLock;
        private bool _prevVisible;
        private readonly List<Canvas> _hiddenCanvases = new List<Canvas>();
        private readonly List<GameObject> _hiddenExtras = new List<GameObject>();

        private static readonly Color BtnInactive = new Color(0.14f, 0.17f, 0.22f, 1f);

        private static Color GetRoleAccent(PlayerRole role)
        {
            switch (role)
            {
                case PlayerRole.DCA: return new Color(0.16f, 0.82f, 0.72f, 1f);
                case PlayerRole.Infected: return new Color(0.86f, 0.24f, 0.28f, 1f);
                default: return new Color(0.20f, 0.74f, 0.96f, 1f);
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

            _catalog = catalogAsset != null
                ? catalogAsset.ToDictionary()
                : TutorialCatalog.CreateDefault();
            _imageLoader = new ResourcesTutorialImageLoader();

            if (survivorTabButton != null)
            {
                survivorTabButton.onClick.AddListener(() => SelectRole(PlayerRole.Survivor));
                _roleTabBgs[PlayerRole.Survivor] = survivorTabButton.GetComponent<Image>();
            }
            if (dcaTabButton != null)
            {
                dcaTabButton.onClick.AddListener(() => SelectRole(PlayerRole.DCA));
                _roleTabBgs[PlayerRole.DCA] = dcaTabButton.GetComponent<Image>();
            }
            if (infectedTabButton != null)
            {
                infectedTabButton.onClick.AddListener(() => SelectRole(PlayerRole.Infected));
                _roleTabBgs[PlayerRole.Infected] = infectedTabButton.GetComponent<Image>();
            }
            if (prevButton != null) prevButton.onClick.AddListener(() => ChangeSlide(-1));
            if (nextButton != null) nextButton.onClick.AddListener(() => ChangeSlide(1));
            if (closeButton != null) closeButton.onClick.AddListener(Close);

            if (topicButtonTemplate != null)
                topicButtonTemplate.gameObject.SetActive(false);

            if (rootPanel != null)
                rootPanel.SetActive(false);
        }

        private void OnDestroy()
        {
            CursorFocusManager.Pop(this);
            if (Instance == this)
                Instance = null;
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || rootPanel == null) return;

            if (kb.hKey.wasPressedThisFrame)
                Toggle();
            else if (kb.escapeKey.wasPressedThisFrame && rootPanel.activeSelf)
                Close();
        }

        private void LateUpdate() { }

        public void Toggle()
        {
            if (rootPanel == null) return;
            if (rootPanel.activeSelf) Close();
            else Open();
        }

        public void Open()
        {
            if (rootPanel == null) return;

            _prevLock = Cursor.lockState;
            _prevVisible = Cursor.visible;

            var states = FindObjectsByType<OUTBREAK.Game.PlayerState>(FindObjectsSortMode.None);
            foreach (var s in states)
            {
                if (s != null && s.Object != null && s.Object.HasInputAuthority && _catalog.ContainsKey(s.CurrentRole))
                {
                    _currentRole = s.CurrentRole;
                    break;
                }
            }

            HideOtherUI();
            rootPanel.SetActive(true);
            CursorFocusManager.Push(this);

            SelectRole(_currentRole);
        }

        public void Close()
        {
            if (rootPanel == null || !rootPanel.activeSelf) return;
            rootPanel.SetActive(false);
            RestoreOtherUI();
            CursorFocusManager.Pop(this);
        }

        private void HideOtherUI()
        {
            _hiddenCanvases.Clear();
            var selfCanvas = GetComponentInParent<Canvas>();
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (c != null && c.enabled && c != selfCanvas && c.rootCanvas == c)
                {
                    c.enabled = false;
                    _hiddenCanvases.Add(c);
                }
            }

            _hiddenExtras.Clear();
            if (extraUiToHide != null)
            {
                foreach (var go in extraUiToHide)
                {
                    if (go != null && go.activeSelf)
                    {
                        go.SetActive(false);
                        _hiddenExtras.Add(go);
                    }
                }
            }
        }

        private void RestoreOtherUI()
        {
            foreach (var c in _hiddenCanvases)
            {
                if (c != null) c.enabled = true;
            }
            _hiddenCanvases.Clear();

            foreach (var go in _hiddenExtras)
            {
                if (go != null) go.SetActive(true);
            }
            _hiddenExtras.Clear();
        }

        public void SelectRole(PlayerRole role)
        {
            _currentRole = role;
            _currentTopicIndex = 0;
            _currentSlideIndex = 0;

            Color accent = GetRoleAccent(role);
            foreach (var kv in _roleTabBgs)
            {
                if (kv.Value != null)
                    kv.Value.color = (kv.Key == role) ? new Color(accent.r, accent.g, accent.b, 0.35f) : BtnInactive;
            }

            RebuildTopicList();
            RenderSlide();
        }

        private void SelectTopic(int index)
        {
            _currentTopicIndex = index;
            _currentSlideIndex = 0;
            UpdateTopicHighlights();
            RenderSlide();
        }

        private void ChangeSlide(int delta)
        {
            var topic = GetCurrentTopic();
            if (topic == null || topic.slides.Count == 0) return;

            _currentSlideIndex = (_currentSlideIndex + delta + topic.slides.Count) % topic.slides.Count;
            RenderSlide();
        }

        private TutorialTopic GetCurrentTopic()
        {
            if (!_catalog.TryGetValue(_currentRole, out var list)) return null;
            if (_currentTopicIndex < 0 || _currentTopicIndex >= list.Count) return null;
            return list[_currentTopicIndex];
        }

        private void RebuildTopicList()
        {
            foreach (var go in _topicButtons)
                Destroy(go);
            _topicButtons.Clear();

            if (topicListContainer == null || topicButtonTemplate == null) return;
            if (!_catalog.TryGetValue(_currentRole, out var topics)) return;

            for (int i = 0; i < topics.Count; i++)
            {
                int idx = i;
                var btn = Instantiate(topicButtonTemplate, topicListContainer);
                btn.gameObject.SetActive(true);
                btn.name = $"Topic_{i}_{topics[i].topicName}";
                var label = btn.GetComponentInChildren<TMP_Text>();
                if (label != null) label.text = topics[i].topicName;
                btn.onClick.AddListener(() => SelectTopic(idx));
                _topicButtons.Add(btn.gameObject);
            }
            UpdateTopicHighlights();
        }

        private void UpdateTopicHighlights()
        {
            Color accent = GetRoleAccent(_currentRole);
            for (int i = 0; i < _topicButtons.Count; i++)
            {
                var img = _topicButtons[i].GetComponent<Image>();
                if (img != null)
                    img.color = (i == _currentTopicIndex) ? new Color(accent.r, accent.g, accent.b, 0.32f) : BtnInactive;
            }
        }

        private void RenderSlide()
        {
            var topic = GetCurrentTopic();
            if (topic == null || topic.slides.Count == 0) return;

            var slide = topic.slides[Mathf.Clamp(_currentSlideIndex, 0, topic.slides.Count - 1)];
            var sprite = _imageLoader.Load(slide.imageResourceName);

            if (slideImage != null)
            {
                slideImage.sprite = sprite;
                slideImage.enabled = (sprite != null);
            }
            if (slideTitle != null) slideTitle.text = slide.title;
            if (slideDescription != null) slideDescription.text = slide.description;

            bool multi = topic.slides.Count > 1;
            if (prevButton != null) prevButton.gameObject.SetActive(multi);
            if (nextButton != null) nextButton.gameObject.SetActive(multi);
            if (pageIndicator != null) pageIndicator.text = multi ? $"{_currentSlideIndex + 1} / {topic.slides.Count}" : "";
        }
    }
}
