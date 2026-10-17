using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using Outbreak.Game;
using OUTBREAK.Game;

namespace Outbreak.UI
{
    /// <summary>
    /// Panel Win/Lose Screen.
    /// Gắn script này vào root GameObject của WinScreen Panel (SetActive false lúc đầu).
    /// TaskManager sẽ gọi Show() qua RPC khi trận kết thúc.
    /// </summary>
    public class WinScreenUI : MonoBehaviour
    {
        [Header("Panel Root")]
        [SerializeField] private GameObject winPanel;       // Panel khi Survivor/DCA thắng
        [SerializeField] private GameObject losePanel;      // Panel khi Infected thắng (nếu có)

        [Header("Win Panel Content")]
        [SerializeField] private TextMeshProUGUI titleText;         // VD: "CHIẾN THẮNG!"
        [SerializeField] private TextMeshProUGUI subtitleText;      // VD: "Tất cả nhiệm vụ đã hoàn tất!"
        [SerializeField] private TextMeshProUGUI countdownText;     // VD: "Đang trở về Lobby: 5s"
        [SerializeField] private Image backgroundOverlay;           // Ảnh nền mờ

        [Header("Lose Panel Content")]
        [SerializeField] private TextMeshProUGUI loseTitleText;
        [SerializeField] private TextMeshProUGUI loseSubtitleText;
        [SerializeField] private TextMeshProUGUI loseCountdownText;

        [Header("Settings")]
        [SerializeField] private float lobbyCountdownDuration = 5f;
        [SerializeField] private Color winTitleColor = new Color(0.2f, 1f, 0.2f);   // Xanh lá sáng
        [SerializeField] private Color loseTitleColor = new Color(1f, 0.2f, 0.2f);  // Đỏ

        private Coroutine _countdownCoroutine;

        private void Awake()
        {
            // Ẩn tất cả panel lúc ban đầu
            gameObject.SetActive(false);
            if (winPanel != null) winPanel.SetActive(false);
            if (losePanel != null) losePanel.SetActive(false);
        }

        /// <summary>
        /// Gọi từ TaskManager RPC.
        /// survivorWin = true → Survivor/DCA thắng | false → Infected thắng
        /// </summary>
        public void Show(bool survivorWin) => Show(survivorWin, null);

        /// <summary>
        /// Gọi từ MatchFlowManager. subtitle = lý do kết thúc + thống kê + Educational Insight.
        /// Để null/rỗng thì dùng câu mặc định.
        /// </summary>
        public void Show(bool survivorWin, string subtitle)
        {
            if (survivorWin)
            {
                var victoryUI = SurvivorVictoryUI.EnsureInstance();
                if (victoryUI != null)
                {
                    int padIdx = TaskManager.Instance != null ? TaskManager.Instance.SelectedHelipadIndex : 0;
                    float elapsed = TaskManager.Instance != null ? TaskManager.Instance.ElapsedTime : 0f;
                    victoryUI.ShowVictory(padIdx, elapsed);
                    return;
                }
            }

            gameObject.SetActive(true);

            if (survivorWin)
            {
                if (winPanel != null) winPanel.SetActive(true);
                if (losePanel != null) losePanel.SetActive(false);

                if (titleText != null)
                {
                    titleText.text = "CHIẾN THẮNG!";
                    titleText.color = winTitleColor;
                }
                if (subtitleText != null)
                    subtitleText.text = string.IsNullOrEmpty(subtitle)
                        ? "Tất cả nhiệm vụ đã hoàn tất!\nSurvivor và DCA đã chiến thắng!"
                        : subtitle;

                _countdownCoroutine = StartCoroutine(CountdownCoroutine(countdownText));
            }
            else
            {
                if (winPanel != null) winPanel.SetActive(false);
                if (losePanel != null) losePanel.SetActive(true);

                if (loseTitleText != null)
                {
                    loseTitleText.text = "THẤT BẠI!";
                    loseTitleText.color = loseTitleColor;
                }
                if (loseSubtitleText != null)
                    loseSubtitleText.text = string.IsNullOrEmpty(subtitle)
                        ? "Nhiễm bệnh đã lan tràn...\nSurvivor và DCA đã thất bại!"
                        : subtitle;

                _countdownCoroutine = StartCoroutine(CountdownCoroutine(loseCountdownText));
            }
        }

        private IEnumerator CountdownCoroutine(TextMeshProUGUI countdownLabel)
        {
            float remaining = lobbyCountdownDuration;
            while (remaining > 0f)
            {
                if (countdownLabel != null)
                    countdownLabel.text = $"Đang trở về Lobby: {Mathf.CeilToInt(remaining)}s";

                yield return new WaitForSeconds(1f);
                remaining -= 1f;
            }

            if (countdownLabel != null)
                countdownLabel.text = "Đang tải Lobby...";
        }

        private void OnDestroy()
        {
            if (_countdownCoroutine != null) StopCoroutine(_countdownCoroutine);
        }
    }
}
