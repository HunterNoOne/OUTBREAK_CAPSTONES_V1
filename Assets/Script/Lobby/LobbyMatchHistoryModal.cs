using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
    public class LobbyMatchHistoryModal : MonoBehaviour
    {
        public static LobbyMatchHistoryModal Instance { get; private set; }

        [SerializeField] private GameObject modalRoot;
        [SerializeField] private Button btnRefresh;
        [SerializeField] private Button btnClose;
        [SerializeField] private Transform rowContainer;
        [SerializeField] private MatchHistoryRowView rowPrefab;
        [SerializeField] private GameObject loadingPanel;
        [SerializeField] private GameObject emptyPanel;
        [SerializeField] private GameObject guestPanel;

        private readonly List<GameObject> activeRows = new List<GameObject>();
        private bool isLoading = false;
        private bool isExplicitlyOpened = false;

        public bool IsHistoryModalOpen => modalRoot != null ? modalRoot.activeSelf : gameObject.activeSelf;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            if (Application.isPlaying && !isExplicitlyOpened)
            {
                Close();
            }
        }

        private void OnEnable()
        {
            BindListeners();
        }

        private void OnDisable()
        {
            UnbindListeners();
        }

        private void Update()
        {
#if ENABLE_INPUT_SYSTEM
            if (IsHistoryModalOpen && UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Close();
            }
#else
            if (IsHistoryModalOpen && Input.GetKeyDown(KeyCode.Escape))
            {
                Close();
            }
#endif
        }

        public void Open()
        {
            isExplicitlyOpened = true;

            if (modalRoot != null)
            {
                modalRoot.SetActive(true);
            }
            else
            {
                gameObject.SetActive(true);
            }

            transform.SetAsLastSibling();

            if (LobbyCoordinator.Instance != null)
            {
                LobbyCoordinator.Instance.SetPanelsHiddenForModal(true);
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            _ = RefreshHistoryAsync();
        }

        public void Close()
        {
            isExplicitlyOpened = false;

            if (modalRoot != null)
            {
                modalRoot.SetActive(false);
            }
            else
            {
                gameObject.SetActive(false);
            }

            if (LobbyCoordinator.Instance != null)
            {
                LobbyCoordinator.Instance.SetPanelsHiddenForModal(false);
            }

            if (LobbyCoordinator.Instance != null && LobbyCoordinator.Instance.IsInRoom)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        public void ToggleModal()
        {
            if (IsHistoryModalOpen)
            {
                Close();
            }
            else
            {
                Open();
            }
        }

        public async Task RefreshHistoryAsync()
        {
            if (isLoading) return;

            ClearRows();

            if (IsGuestAccount())
            {
                ShowState(guest: true, loading: false, empty: false);
                return;
            }

            isLoading = true;
            ShowState(guest: false, loading: true, empty: false);

            if (btnRefresh != null) btnRefresh.interactable = false;

            try
            {
                if (ApiManager.Instance == null)
                {
                    ShowState(guest: false, loading: false, empty: true);
                    return;
                }

                PlayerMatchHistoryResponse response = await ApiManager.Instance.GetMyMatchHistoryAsync(20);

                if (response == null)
                {
                    ShowState(guest: false, loading: false, empty: true);
                    return;
                }

                SyncCoins(response.currentCoins);

                if (response.matches == null || response.matches.Length == 0)
                {
                    ShowState(guest: false, loading: false, empty: true);
                    return;
                }

                ShowState(guest: false, loading: false, empty: false);
                PopulateMatchRows(response.matches);
            }
            catch (Exception ex)
            {
                ShowState(guest: false, loading: false, empty: true);
                Debug.LogWarning($"[LobbyMatchHistoryModal] Refresh error: {ex.Message}");
            }
            finally
            {
                isLoading = false;
                if (btnRefresh != null) btnRefresh.interactable = true;
            }
        }

        private void ShowState(bool guest, bool loading, bool empty)
        {
            if (guestPanel != null) guestPanel.SetActive(guest);
            if (loadingPanel != null) loadingPanel.SetActive(loading);
            if (emptyPanel != null) emptyPanel.SetActive(empty);
        }

        private void SyncCoins(int serverCoins)
        {
            if (serverCoins < 0) return;

            if (GameSession.CurrentUser != null)
            {
                GameSession.CurrentUser.coins = serverCoins;
            }

            LobbyShopManager.SetCoins(serverCoins);
        }

        private bool IsGuestAccount()
        {
            string uid = GameSession.CurrentUser?.uid;
            if (string.IsNullOrEmpty(uid)) return true;
            return uid.StartsWith("guest_", StringComparison.OrdinalIgnoreCase);
        }

        private void ClearRows()
        {
            for (int i = 0; i < activeRows.Count; i++)
            {
                if (activeRows[i] != null)
                {
                    Destroy(activeRows[i]);
                }
            }
            activeRows.Clear();
        }

        private void PopulateMatchRows(PlayerMatchHistoryItem[] matches)
        {
            if (rowContainer == null || rowPrefab == null || matches == null) return;

            int count = Mathf.Min(matches.Length, 20);
            for (int i = 0; i < count; i++)
            {
                PlayerMatchHistoryItem item = matches[i];
                if (item == null) continue;

                MatchHistoryRowView row = Instantiate(rowPrefab, rowContainer);
                if (row != null)
                {
                    row.Bind(item);
                    activeRows.Add(row.gameObject);
                }
            }
        }

        public void BindListeners()
        {
            UnbindListeners();

            if (btnClose != null) btnClose.onClick.AddListener(Close);
            if (btnRefresh != null) btnRefresh.onClick.AddListener(() => _ = RefreshHistoryAsync());
        }

        public void UnbindListeners()
        {
            if (btnClose != null) btnClose.onClick.RemoveListener(Close);
            if (btnRefresh != null) btnRefresh.onClick.RemoveAllListeners();
        }
    }
}
