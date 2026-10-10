using UnityEngine;

namespace Outbreak.Interaction.GeneratorPuzzle
{
    public class GeneratorPuzzleUI : MonoBehaviour
    {
        [Header("UI Panels")]
        public GameObject routingPanel;     // Màn hình ghép ống
        public GameObject voltagePanel;     // Màn hình cầu dao điện áp
        public GameObject frequencyPanel;   // Màn hình biểu đồ sóng

        private void Start()
        {
            // Đăng ký sự kiện lắng nghe từ Manager
            if (GeneratorPuzzleManager.Instance != null)
            {
                GeneratorPuzzleManager.Instance.OnStageChanged.AddListener(UpdateUI);
                GeneratorPuzzleManager.Instance.OnPuzzleCompleted.AddListener(CloseAllPanels);
                GeneratorPuzzleManager.Instance.OnPuzzleFailed.AddListener(CloseAllPanels);
            }
            
            CloseAllPanels();
        }

        private void UpdateUI(PuzzleStage stage)
        {
            CloseAllPanels();

            switch (stage)
            {
                case PuzzleStage.Routing:
                    if (routingPanel != null) routingPanel.SetActive(true);
                    break;
                case PuzzleStage.Voltage:
                    if (voltagePanel != null) voltagePanel.SetActive(true);
                    break;
                case PuzzleStage.Frequency:
                    if (frequencyPanel != null) frequencyPanel.SetActive(true);
                    break;
            }
        }

        private void CloseAllPanels()
        {
            if (routingPanel != null) routingPanel.SetActive(false);
            if (voltagePanel != null) voltagePanel.SetActive(false);
            if (frequencyPanel != null) frequencyPanel.SetActive(false);
        }
    }
}
