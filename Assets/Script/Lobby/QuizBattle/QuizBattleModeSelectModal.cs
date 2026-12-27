using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OUTBREAK.Lobby.QuizBattle
{
    /// <summary>
    /// Play Mode Selection popup shown when clicking PLAY on the main menu:
    /// - CO-OP SURVIVAL MODE (invokes onCoopModeSelected -> opens Create/Join Room flow)
    /// - QUIZ BATTLE MODE (loads standalone Scene_QuizBattle)
    /// </summary>
    public class QuizBattleModeSelectModal : MonoBehaviour
    {
        [Header("Buttons")]
        [SerializeField] private Button btnCoopMode;
        [SerializeField] private Button btnQuizBattleMode;
        [SerializeField] private Button btnBack;

        [Header("Panels (Optional - Auto Found)")]
        [SerializeField] private LobbyMainMenuPanel mainMenuPanel;
        [SerializeField] private GameObject preRoomPanel;

        [Header("Scene & Events")]
        [SerializeField] private string quizBattleSceneName = "Scene_QuizBattle";
        [SerializeField] private UnityEvent onCoopModeSelected;

        private void Awake()
        {
            if (mainMenuPanel == null)
                mainMenuPanel = FindFirstObjectByType<LobbyMainMenuPanel>(FindObjectsInactive.Include);
            if (preRoomPanel == null)
                preRoomPanel = GameObject.Find("Panel_PreRoom_State");

            if (btnCoopMode != null) btnCoopMode.onClick.AddListener(SelectCoopMode);
            if (btnQuizBattleMode != null) btnQuizBattleMode.onClick.AddListener(SelectQuizBattleMode);
            if (btnBack != null) btnBack.onClick.AddListener(CloseAndReturnToMenu);
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                CloseAndReturnToMenu();
        }

        public void Open() => gameObject.SetActive(true);
        public void Close() => gameObject.SetActive(false);

        public void CloseAndReturnToMenu()
        {
            Close();
            if (mainMenuPanel != null) mainMenuPanel.gameObject.SetActive(true);
        }

        public void SelectCoopMode()
        {
            Close();
            if (mainMenuPanel != null) mainMenuPanel.gameObject.SetActive(false);
            if (preRoomPanel != null) preRoomPanel.SetActive(true);
            onCoopModeSelected?.Invoke();
        }

        public void SelectQuizBattleMode()
        {
            SceneManager.LoadScene(quizBattleSceneName);
        }
    }
}
