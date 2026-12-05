using UnityEngine;
using UnityEngine.UI;

namespace Outbreak.Interaction.GeneratorPuzzle
{
    public class GeneratorPuzzleUI : MonoBehaviour
    {
        public static GeneratorPuzzleUI Instance { get; private set; }

        [Header("UI Panels")]
        public GameObject routingPanel;
        public GameObject voltagePanel;
        public GameObject frequencyPanel;

        [Header("Close Button")]
        public Button closeButton;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            AutoFindPanels();
            HideUI();
        }

        private void OnEnable()
        {
            AutoFindPanels();
            SetupListeners();

            if (GeneratorPuzzleManager.Instance != null && 
                GeneratorPuzzleManager.Instance.currentStage != PuzzleStage.None && 
                GeneratorPuzzleManager.Instance.currentStage != PuzzleStage.Completed)
            {
                UpdateUI(GeneratorPuzzleManager.Instance.currentStage);
            }
        }

        public void OpenUI(PuzzleStage stage)
        {
            Canvas parentCanvas = GetComponentInParent<Canvas>(true);
            if (parentCanvas != null && !parentCanvas.gameObject.activeSelf)
            {
                parentCanvas.gameObject.SetActive(true);
            }

            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }

            AutoFindPanels();
            SetupListeners();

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

        public void CloseStagePanels()
        {
            if (routingPanel != null) routingPanel.SetActive(false);
            if (voltagePanel != null) voltagePanel.SetActive(false);
            if (frequencyPanel != null) frequencyPanel.SetActive(false);
        }

        public void HideUI()
        {
            CloseStagePanels();
            gameObject.SetActive(false);

            Canvas parentCanvas = GetComponentInParent<Canvas>(true);
            if (parentCanvas != null && parentCanvas.gameObject != gameObject && parentCanvas.gameObject.name.Contains("GeneratorPuzzle"))
            {
                parentCanvas.gameObject.SetActive(false);
            }
        }

        public void CloseAllPanels()
        {
            HideUI();
        }
    }
}
