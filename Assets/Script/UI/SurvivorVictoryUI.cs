using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using OUTBREAK.Game;
using Outbreak.Game;

namespace Outbreak.UI
{
    public class SurvivorVictoryUI : MonoBehaviour
    {
        public static SurvivorVictoryUI Instance { get; private set; }

        [Header("Root & Visibility")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Image backgroundArtImage;
        [SerializeField] private GameObject contentContainer;

        [Header("Mission Overview Texts")]
        [SerializeField] private TextMeshProUGUI textMissionLocation;
        [SerializeField] private TextMeshProUGUI textMissionTime;
        [SerializeField] private TextMeshProUGUI textVaccineStatus;
        [SerializeField] private TextMeshProUGUI textTeamStatus;

        [Header("Player & Performance Texts")]
        [SerializeField] private TextMeshProUGUI textPlayerSummary;
        [SerializeField] private TextMeshProUGUI textMvpTitle;
        [SerializeField] private TextMeshProUGUI textExpReward;

        [Header("Interactive Buttons")]
        [SerializeField] private Button btnReturnLobby;
        [SerializeField] private Button btnMatchDetails;
        [SerializeField] private Button btnCloseDetails;
        [SerializeField] private Button btnToggleHideUI;
        [SerializeField] private TextMeshProUGUI textToggleHideUI;
        [SerializeField] private Button btnUnhideFloating;
        [SerializeField] private Button btnFooterHideUI;

        [Header("Details Popup")]
        [SerializeField] private GameObject panelDetailsPopup;
        [SerializeField] private TextMeshProUGUI textDetailsContent;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip victoryBgm;

        [Header("Toggle Hide UI (Optional Inspector Overrides)")]
        [SerializeField] private string showPanelLabel = "SHOW PANEL [H]";
        [SerializeField] private bool overrideToggleColorsWhenHidden = false;
        [SerializeField] private Color hiddenToggleBgColor = new Color(0f, 0.95f, 1f, 0.95f);
        [SerializeField] private Color hiddenToggleTextColor = Color.black;

        public const string PrefabResourcePath = "UI/SurvivorVictoryScreen";

        private Coroutine _fadeCoroutine;
        private bool _isContentHidden;
        private readonly List<Canvas> _suppressedCanvases = new List<Canvas>();

        private string _initialToggleLabel;
        private Color _initialToggleBgColor;
        private bool _hasInitialToggleBgColor;
        private Color _initialToggleTextColor;
        private bool _hasInitialToggleTextColor;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }

            if (canvasGroup == null)
                canvasGroup = GetComponent<CanvasGroup>();

            if (audioSource == null)
                audioSource = GetComponent<AudioSource>();

            CacheInitialToggleVisuals();
            BindButtons();

            if (panelDetailsPopup != null)
                panelDetailsPopup.SetActive(false);

            if (btnUnhideFloating != null)
                btnUnhideFloating.gameObject.SetActive(false);

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }
        }

        private void CacheInitialToggleVisuals()
        {
            if (textToggleHideUI != null)
            {
                _initialToggleLabel = textToggleHideUI.text;
                _initialToggleTextColor = textToggleHideUI.color;
                _hasInitialToggleTextColor = true;
            }

            if (btnToggleHideUI != null)
            {
                var img = btnToggleHideUI.GetComponent<Image>();
                if (img != null)
                {
                    _initialToggleBgColor = img.color;
                    _hasInitialToggleBgColor = true;
                }
            }
        }

        private void BindButtons()
        {
            if (btnReturnLobby != null)
                btnReturnLobby.onClick.AddListener(OnClickReturnToLobby);

            if (btnMatchDetails != null)
                btnMatchDetails.onClick.AddListener(OnClickToggleDetails);

            if (btnCloseDetails != null)
                btnCloseDetails.onClick.AddListener(OnClickToggleDetails);

            if (btnToggleHideUI != null)
                btnToggleHideUI.onClick.AddListener(OnClickToggleHideUI);

            if (btnUnhideFloating != null)
                btnUnhideFloating.onClick.AddListener(OnClickToggleHideUI);

            if (btnFooterHideUI != null)
                btnFooterHideUI.onClick.AddListener(OnClickToggleHideUI);

            if (backgroundArtImage != null)
            {
                var artBtn = backgroundArtImage.GetComponent<Button>();
                if (artBtn != null)
                {
                    artBtn.transition = Selectable.Transition.None;
                    artBtn.onClick.AddListener(() =>
                    {
                        if (_isContentHidden)
                        {
                            OnClickToggleHideUI();
                        }
                    });
                }
            }
        }

        private void Update()
        {
            if (canvasGroup == null || canvasGroup.alpha <= 0.1f)
                return;

            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null)
                return;

            if (kb.hKey.wasPressedThisFrame)
            {
                OnClickToggleHideUI();
            }
            else if (_isContentHidden && (kb.spaceKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))
            {
                OnClickToggleHideUI();
            }
        }

        private void OnEnable()
        {
            MatchStatsTracker.OnSnapshotUpdated += HandleSnapshotUpdated;
        }

        private void OnDisable()
        {
            MatchStatsTracker.OnSnapshotUpdated -= HandleSnapshotUpdated;
        }

        private void OnDestroy()
        {
            MatchStatsTracker.OnSnapshotUpdated -= HandleSnapshotUpdated;
            if (Instance == this) Instance = null;
        }

        private void HandleSnapshotUpdated(MatchSummarySnapshot snapshot)
        {
            if (snapshot != null && gameObject.activeInHierarchy)
            {
                int helipadIdx = TaskManager.Instance != null ? TaskManager.Instance.SelectedHelipadIndex : -1;
                PopulateSummary(snapshot, helipadIdx, snapshot.DurationSeconds);
            }
        }

        public static SurvivorVictoryUI EnsureInstance(SurvivorVictoryUI prefabOverride = null)
        {
            if (Instance != null && Instance.gameObject != null)
                return Instance;

            var found = Object.FindFirstObjectByType<SurvivorVictoryUI>(FindObjectsInactive.Include);
            if (found != null)
            {
                Instance = found;
                return found;
            }

            if (prefabOverride != null)
            {
                Instance = Object.Instantiate(prefabOverride);
                Instance.name = prefabOverride.name;
                return Instance;
            }

            Debug.LogError("[SurvivorVictoryUI] Missing survivorVictoryPrefab reference in TaskManager and no instance found in Scene.");
            return null;
        }

        public void ShowVictory(int helipadIndex = 0, float elapsedSeconds = 0f)
        {
            gameObject.SetActive(true);

            var canvas = GetComponent<Canvas>();
            if (canvas != null)
            {
                canvas.overrideSorting = true;
                canvas.sortingOrder = 32000;
            }

            SuppressAllInGameHUDs();

            _isContentHidden = false;
            if (contentContainer != null) contentContainer.SetActive(true);
            if (panelDetailsPopup != null) panelDetailsPopup.SetActive(false);
            UpdateToggleHideVisuals();

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            LockLocalPlayerControls();

            MatchSummarySnapshot snapshot = MatchStatsTracker.LatestSnapshot
                ?? MatchStatsTracker.Instance?.BuildSummarySnapshot(
                    TaskManager.Instance != null ? TaskManager.Instance.CompletedTasks : 0,
                    TaskManager.Instance != null ? TaskManager.Instance.TotalTasks : 0);

            PopulateSummary(snapshot, helipadIndex, elapsedSeconds);
            PlayVictoryMusic();

            if (_fadeCoroutine != null) StopCoroutine(_fadeCoroutine);
            _fadeCoroutine = StartCoroutine(FadeInCoroutine());
        }

        private void PopulateSummary(MatchSummarySnapshot snapshot, int helipadIndex, float elapsedSeconds)
        {
            string localUsername = OUTBREAK.PlayerProfileManager.GetNickname();
            string fallbackLocation = (helipadIndex == 1) ? "HELIPAD BETA (EAST GATE)" : "HELIPAD ALPHA (WEST GATE)";

            if (snapshot != null)
            {
                if (textMissionLocation != null && !string.IsNullOrWhiteSpace(snapshot.MapName))
                    textMissionLocation.text = snapshot.MapName;
                else if (textMissionLocation != null && string.IsNullOrWhiteSpace(textMissionLocation.text))
                    textMissionLocation.text = fallbackLocation;

                if (textMissionTime != null)
                    textMissionTime.text = MatchSummaryFormatter.FormatDuration(snapshot.DurationSeconds);

                if (textVaccineStatus != null)
                    textVaccineStatus.text = "VACCINE SAMPLE: SECURED";

                if (textTeamStatus != null)
                    textTeamStatus.text = MatchSummaryFormatter.FormatTeamStatus(snapshot);

                if (textPlayerSummary != null)
                    textPlayerSummary.text = MatchSummaryFormatter.FormatLocalPlayerSummary(snapshot, localUsername, didLocalPlayerWin: true);

                if (textMvpTitle != null)
                    textMvpTitle.text = MatchSummaryFormatter.FormatMvpLine(snapshot);

                if (textDetailsContent != null)
                    textDetailsContent.text = MatchSummaryFormatter.FormatMatchDetails(snapshot, "CONTAINMENT VICTORY");

                return;
            }

            PopulateFallbackSummary(localUsername, fallbackLocation, elapsedSeconds);
        }

        private void PopulateFallbackSummary(string localUsername, string fallbackLocation, float elapsedSeconds)
        {
            if (textMissionLocation != null)
                textMissionLocation.text = fallbackLocation;

            if (textMissionTime != null)
                textMissionTime.text = MatchSummaryFormatter.FormatDuration(Mathf.RoundToInt(elapsedSeconds));

            if (textVaccineStatus != null)
                textVaccineStatus.text = "VACCINE SAMPLE: SECURED";

            if (textTeamStatus != null)
                textTeamStatus.text = "CONTAINMENT VICTORY";

            string localRole = "Survivor";
            var localPlayer = PlayerState.FindLocalPlayer();
            if (localPlayer != null && localPlayer.IsDCA)
                localRole = "DCA";

            if (textPlayerSummary != null)
                textPlayerSummary.text = $"{localUsername} ({localRole})";

            if (textMvpTitle != null)
                textMvpTitle.text = "MVP: N/A";

            if (textDetailsContent != null)
                textDetailsContent.text = "CONTAINMENT VICTORY\nMatch statistics unavailable.";
        }

        private void SuppressAllInGameHUDs()
        {
            if (ItemTooltipUI.Instance != null)
            {
                ItemTooltipUI.Instance.Hide();
            }

            var tooltips = Object.FindObjectsByType<ItemTooltipUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var t in tooltips)
            {
                if (t != null && t.gameObject != null)
                {
                    t.Hide();
                    t.gameObject.SetActive(false);
                }
            }

            _suppressedCanvases.Clear();
            var allCanvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var c in allCanvases)
            {
                if (c == null || c.gameObject == null) continue;
                if (c.transform.root == transform.root) continue;
                if (c.gameObject.name.Contains("Cheat")) continue;

                c.enabled = false;
                _suppressedCanvases.Add(c);
            }

            var statusHuds = Object.FindObjectsByType<PlayerStatusHUD>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var sh in statusHuds)
            {
                if (sh != null && sh.gameObject != null) sh.gameObject.SetActive(false);
            }

            var evacHuds = Object.FindObjectsByType<EvacuationHUD>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var eh in evacHuds)
            {
                if (eh != null && eh.gameObject != null) eh.gameObject.SetActive(false);
            }

            var objHuds = Object.FindObjectsByType<MatchObjectiveHUD>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var oh in objHuds)
            {
                if (oh != null && oh.gameObject != null) oh.gameObject.SetActive(false);
            }

            var invUIs = Object.FindObjectsByType<InventoryUIManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var inv in invUIs)
            {
                if (inv != null && inv.inventoryBagPanel != null) inv.inventoryBagPanel.SetActive(false);
            }
        }

        private void PlayVictoryMusic()
        {
            if (audioSource == null) return;

            AudioClip clipToPlay = victoryBgm != null ? victoryBgm : audioSource.clip;
            if (clipToPlay == null)
            {
                clipToPlay = Resources.Load<AudioClip>("Audio/Heroes Theme");
            }

            if (clipToPlay != null)
            {
                if (audioSource.clip != clipToPlay)
                {
                    audioSource.clip = clipToPlay;
                }
                audioSource.Play();
            }
        }

        private IEnumerator FadeInCoroutine()
        {
            if (canvasGroup == null) yield break;

            canvasGroup.alpha = 0f;
            const float duration = 0.6f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Clamp01(elapsed / duration);
                yield return null;
            }

            canvasGroup.alpha = 1f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }

        private void LockLocalPlayerControls()
        {
            var controllers = Object.FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            for (int i = 0; i < controllers.Length; i++)
            {
                var pc = controllers[i];
                if (pc != null && pc.HasInputAuthority)
                {
                    pc.enabled = false;
                }
            }
        }

        public void OnClickReturnToLobby()
        {
            if (audioSource != null)
            {
                audioSource.Stop();
            }

            if (NetWorkManager.Instance != null && NetWorkManager.Instance.runner != null)
            {
                if (NetWorkManager.Instance.runner.IsServer)
                {
                    NetWorkManager.Instance.ReturnAllToLobby();
                }
                else
                {
                    NetWorkManager.Instance.Disconnect();
                }
            }
            else
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(0);
            }
        }

        public void OnClickToggleDetails()
        {
            if (panelDetailsPopup != null)
            {
                panelDetailsPopup.SetActive(!panelDetailsPopup.activeSelf);
            }
        }

        public void OnClickToggleHideUI()
        {
            _isContentHidden = !_isContentHidden;

            if (contentContainer != null)
            {
                contentContainer.SetActive(!_isContentHidden);
            }

            if (panelDetailsPopup != null && _isContentHidden)
            {
                panelDetailsPopup.SetActive(false);
            }

            UpdateToggleHideVisuals();
        }

        private void UpdateToggleHideVisuals()
        {
            if (textToggleHideUI != null)
            {
                string defaultLabel = !string.IsNullOrEmpty(_initialToggleLabel) ? _initialToggleLabel : "HIDE PANEL [H]";
                string hiddenLabel = !string.IsNullOrEmpty(showPanelLabel) ? showPanelLabel : "SHOW PANEL [H]";
                textToggleHideUI.text = _isContentHidden ? hiddenLabel : defaultLabel;
            }

            if (overrideToggleColorsWhenHidden)
            {
                if (btnToggleHideUI != null && _hasInitialToggleBgColor)
                {
                    var img = btnToggleHideUI.GetComponent<Image>();
                    if (img != null)
                    {
                        img.color = _isContentHidden ? hiddenToggleBgColor : _initialToggleBgColor;
                    }
                }

                if (textToggleHideUI != null && _hasInitialToggleTextColor)
                {
                    textToggleHideUI.color = _isContentHidden ? hiddenToggleTextColor : _initialToggleTextColor;
                }
            }

            if (btnUnhideFloating != null)
            {
                btnUnhideFloating.gameObject.SetActive(_isContentHidden);
            }
        }
    }
}
