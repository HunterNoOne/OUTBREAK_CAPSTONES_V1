using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace OUTBREAK.Lobby.QuizBattle
{
    /// <summary>
    /// Clean 3-button Main Menu panel (PLAY / SETTINGS / QUIT).
    /// Wire onPlayClicked -> Panel_PlayModeSelect.Open(), onSettingsClicked -> SettingsModal.Open().
    /// </summary>
    public class LobbyMainMenuPanel : MonoBehaviour
    {
        [Header("Buttons")]
        [SerializeField] private Button btnPlay;
        [SerializeField] private Button btnSettings;
        [SerializeField] private Button btnQuit;

        [Header("Auto-Wired Panels (Optional)")]
        [SerializeField] private QuizBattleModeSelectModal modeSelectModal;
        [SerializeField] private GameObject settingsModal;

        [Header("Events")]
        [SerializeField] private UnityEvent onPlayClicked;
        [SerializeField] private UnityEvent onSettingsClicked;

        private void Awake()
        {
            if (modeSelectModal == null)
                modeSelectModal = FindFirstObjectByType<QuizBattleModeSelectModal>(FindObjectsInactive.Include);
            if (btnPlay != null) btnPlay.onClick.AddListener(OnPlay);
            if (btnSettings != null) btnSettings.onClick.AddListener(OnSettings);
            if (btnQuit != null) btnQuit.onClick.AddListener(OnQuit);
        }

        public void OnPlay()
        {
            gameObject.SetActive(false);
            if (modeSelectModal != null) modeSelectModal.Open();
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
