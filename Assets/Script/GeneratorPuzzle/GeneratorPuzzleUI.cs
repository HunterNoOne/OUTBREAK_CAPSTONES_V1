using UnityEngine;
using UnityEngine.UI;

namespace Outbreak.Interaction.GeneratorPuzzle
{
    public class GeneratorPuzzleUI : MonoBehaviour
    {
        public static GeneratorPuzzleUI Instance { get; private set; }

        [Header("UI Panels")]
        public GameObject routingPanel;     // Vòng 1: Màn hình ghép ống
        public GameObject voltagePanel;     // Vòng 2: Màn hình cầu dao điện áp
        public GameObject frequencyPanel;   // Vòng 3: Màn hình biểu đồ sóng

        [Header("Close Button")]
        public Button closeButton;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            AutoFindPanels();
            // Đảm bảo ban đầu luôn ẩn sạch sẽ, không hiện lù lù giữa màn hình khi mới vào game
            HideUI();
        }

        private void OnEnable()
        {
            AutoFindPanels();
            SetupListeners();

            // Chỉ cập nhật nếu manager đã bắt đầu một stage hợp lệ
            if (GeneratorPuzzleManager.Instance != null && 
                GeneratorPuzzleManager.Instance.currentStage != PuzzleStage.None && 
                GeneratorPuzzleManager.Instance.currentStage != PuzzleStage.Completed)
            {
                UpdateUI(GeneratorPuzzleManager.Instance.currentStage);
            }
        }

        /// <summary>
        /// Mở toàn bộ UI Minigame: bật Canvas cha (nếu có), bật GameObject này và kích hoạt vòng chơi tương ứng.
        /// </summary>
        public void OpenUI(PuzzleStage stage)
        {
            // 1. Đảm bảo Canvas cha luôn được active
            Canvas parentCanvas = GetComponentInParent<Canvas>(true);
            if (parentCanvas != null && !parentCanvas.gameObject.activeSelf)
            {
                parentCanvas.gameObject.SetActive(true);
            }

            // 2. Bật chính GameObject chứa script này
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }

            // 3. Đảm bảo panel và listener được thiết lập
            AutoFindPanels();
            SetupListeners();

            // 4. Bật vòng chơi chỉ định
            UpdateUI(stage);
        }

        private void Start()
        {
            AutoFindPanels();
            SetupListeners();

            // Setup close button nếu có
            if (closeButton == null)
            {
                closeButton = transform.Find("Btn_Close")?.GetComponent<Button>();
                if (closeButton == null) closeButton = transform.Find("Button_Close")?.GetComponent<Button>();
            }
            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(() => GeneratorPuzzleManager.Instance?.ClosePuzzle(false, "Close button clicked"));
            }
        }

        private void SetupListeners()
        {
            if (GeneratorPuzzleManager.Instance != null)
            {
                GeneratorPuzzleManager.Instance.OnStageChanged.RemoveListener(UpdateUI);
                GeneratorPuzzleManager.Instance.OnStageChanged.AddListener(UpdateUI);

                // KHÔNG gắn HideUI vào OnPuzzleCompleted: để UI hoàn thành hiển thị trong 2 giây
                // trước khi GeneratorPuzzleManager.AutoCloseOnComplete gọi ClosePuzzle() đóng sạch sẽ.
                GeneratorPuzzleManager.Instance.OnPuzzleCompleted.RemoveListener(HideUI);

                GeneratorPuzzleManager.Instance.OnPuzzleFailed.RemoveListener(HideUI);
                GeneratorPuzzleManager.Instance.OnPuzzleFailed.AddListener(HideUI);

                GeneratorPuzzleManager.Instance.OnPuzzleClosed.RemoveListener(HideUI);
                GeneratorPuzzleManager.Instance.OnPuzzleClosed.AddListener(HideUI);
            }
        }

        public void AutoFindPanels()
        {
            if (routingPanel == null)
            {
                var stage1 = GetComponentInChildren<Stage1_Routing>(true);
                if (stage1 != null) routingPanel = stage1.gameObject;
                else
                {
                    var t = transform.Find("Panel_Stage1_Routing");
                    if (t != null) routingPanel = t.gameObject;
                }
            }

            if (voltagePanel == null)
            {
                var stage2 = GetComponentInChildren<Stage2_Voltage>(true);
                if (stage2 != null) voltagePanel = stage2.gameObject;
                else
                {
                    var t = transform.Find("Panel_Stage2_Voltage");
                    if (t != null) voltagePanel = t.gameObject;
                }
            }

            if (frequencyPanel == null)
            {
                var stage3 = GetComponentInChildren<Stage3_Frequency>(true);
                if (stage3 != null) frequencyPanel = stage3.gameObject;
                else
                {
                    var t = transform.Find("Panel_Stage3_Frequency");
                    if (t != null) frequencyPanel = t.gameObject;
                }
            }
        }

        public void UpdateUI(PuzzleStage stage)
        {
            // Đảm bảo Root Panel luôn active
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }

            // Chỉ tắt các panel con, TUYỆT ĐỐI KHÔNG tắt gameObject root
            CloseStagePanels();

            switch (stage)
            {
                case PuzzleStage.Routing:
                    if (routingPanel != null)
                    {
                        routingPanel.SetActive(true);
                        var s1 = routingPanel.GetComponent<Stage1_Routing>();
                        if (s1 != null) s1.ResetPuzzle();
                    }
                    break;
                case PuzzleStage.Voltage:
                    if (voltagePanel != null) voltagePanel.SetActive(true);
                    break;
                case PuzzleStage.Frequency:
                    if (frequencyPanel != null) frequencyPanel.SetActive(true);
                    break;
            }
        }

        /// <summary>
        /// Chỉ ẩn 3 panel con của từng vòng chơi, giữ nguyên Canvas root.
        /// </summary>
        public void CloseStagePanels()
        {
            if (routingPanel != null) routingPanel.SetActive(false);
            if (voltagePanel != null) voltagePanel.SetActive(false);
            if (frequencyPanel != null) frequencyPanel.SetActive(false);
        }

        /// <summary>
        /// Đóng và ẩn toàn bộ giao diện minigame.
        /// </summary>
        public void HideUI()
        {
            CloseStagePanels();
            gameObject.SetActive(false);

            // Tắt Canvas cha nếu Canvas đó là Canvas chuyên dụng của GeneratorPuzzle
            Canvas parentCanvas = GetComponentInParent<Canvas>(true);
            if (parentCanvas != null && parentCanvas.gameObject != gameObject && parentCanvas.gameObject.name.Contains("GeneratorPuzzle"))
            {
                parentCanvas.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Backward compatibility
        /// </summary>
        public void CloseAllPanels()
        {
            HideUI();
        }
    }
}
