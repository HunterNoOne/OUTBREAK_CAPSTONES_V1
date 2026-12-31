using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
    /// <summary>
    /// Clean 3-button Main Menu panel (PLAY / SETTINGS / QUIT) for Trieu_Lobby_V3.
    /// PLAY opens Panel_PreRoom_State (Create/Join Room), SETTINGS opens LobbySettingsModal.
    /// </summary>
    public class LobbyMainMenuPanel : MonoBehaviour
    {
        [Header("Buttons")]
        [SerializeField] private Button btnPlay;
        [SerializeField] private Button btnSettings;
        [SerializeField] private Button btnQuit;

        [Header("Panels (Optional - Auto Found)")]
        [SerializeField] private GameObject preRoomPanel;
        [SerializeField] private GameObject settingsModal;

        [Header("Events")]
        [SerializeField] private UnityEvent onPlayClicked;
        [SerializeField] private UnityEvent onSettingsClicked;

        private void Awake()
        {
            if (btnPlay != null) btnPlay.onClick.AddListener(OnPlay);
            if (btnSettings != null) btnSettings.onClick.AddListener(OnSettings);
            if (btnQuit != null) btnQuit.onClick.AddListener(OnQuit);
        }

        public void OnPlay()
        {
            gameObject.SetActive(false);
            if (preRoomPanel != null) preRoomPanel.SetActive(true);
            else LobbyCoordinator.Instance?.ShowPreRoomPanel();
            onPlayClicked?.Invoke();
        }

        public void OnSettings()
        {
            gameObject.SetActive(false);
            var modal = settingsModal != null
                ? settingsModal.GetComponent<LobbySettingsModal>()
                : FindFirstObjectByType<LobbySettingsModal>(FindObjectsInactive.Include);

            if (modal != null) modal.Open();
            else if (settingsModal != null) settingsModal.SetActive(true);
            onSettingsClicked?.Invoke();
        }

        public void OnQuit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
