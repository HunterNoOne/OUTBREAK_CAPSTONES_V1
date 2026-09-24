using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using Fusion;
using OUTBREAK.Game;

namespace OUTBREAK.UI
{
    public class GamePauseUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private Button btnLeaveMatch;
        [SerializeField] private Button btnResume;

        private bool isPaused = false;

        private void Start()
        {
            if (pausePanel != null)
                pausePanel.SetActive(false);

            if (btnLeaveMatch != null)
                btnLeaveMatch.onClick.AddListener(OnLeaveMatchClicked);

            if (btnResume != null)
                btnResume.onClick.AddListener(ResumeGame);
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (Outbreak.Crafting.CraftingUI.BlocksPause) return;
                foreach (InfectedAbilityController abilities in FindObjectsByType<InfectedAbilityController>(FindObjectsSortMode.None))
                {
                    if (abilities.HasInputAuthority && abilities.HasArmedAbility)
                        return;
                }

                TogglePause();
            }
        }

        private void TogglePause()
        {
            isPaused = !isPaused;
            
            if (pausePanel != null)
                pausePanel.SetActive(isPaused);

            SetPlayerInputLocked(isPaused);
        }

        public void ResumeGame()
        {
            isPaused = false;
            if (pausePanel != null)
                pausePanel.SetActive(false);
            
            SetPlayerInputLocked(false);
        }

        private void OnLeaveMatchClicked()
        {
            Debug.Log("[GamePauseUI] Rời trận đấu...");
            if (NetWorkManager.Instance != null)
            {
                NetWorkManager.Instance.Disconnect();
            }
            else
            {
                // Fallback nếu không có NetWorkManager
                UnityEngine.SceneManagement.SceneManager.LoadScene("Lobby");
            }
        }

        private void SetPlayerInputLocked(bool locked)
        {
            // Mở chuột khi pause (locked = true), khóa chuột khi resume
            Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = locked;

            // Tìm camera của local player để vô hiệu hóa/kích hoạt lại
            var allCameras = FindObjectsByType<PlayerCamera>(FindObjectsSortMode.None);
            foreach (var cam in allCameras)
            {
                if (cam.HasInputAuthority)
                {
                    cam.enabled = !locked; // Tạm dừng LateUpdate của PlayerCamera
                    break;
                }
            }
        }
    }
}
