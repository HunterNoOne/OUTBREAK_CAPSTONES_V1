using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Outbreak.Game.Classroom;

namespace Outbreak.Game.UI
{
    public class ClassroomUIController : MonoBehaviour
    {
        [SerializeField] private GameObject uiPanel;
        [SerializeField] private TextMeshProUGUI statusText;
        [SerializeField] private TextMeshProUGUI timerText;
        [SerializeField] private Slider progressSlider; // Thanh đo tiến độ
        
        private void Start()
        {
            if (uiPanel != null)
                uiPanel.SetActive(false);
        }

        private bool _warnedNull = false;
        private ClassroomEventManager.ClassroomState _lastState = ClassroomEventManager.ClassroomState.Idle;

        private void Update()
        {
            if (ClassroomEventManager.Instance != null && ClassroomEventManager.Instance.Object != null && ClassroomEventManager.Instance.Object.IsValid)
            {
                var state = ClassroomEventManager.Instance.CurrentState;
                
                if (state != _lastState)
                {
                    Debug.Log($"[ClassroomUI] State changed to: {state}");
                    _lastState = state;
                }

                // UI Worldspace - Chỉ hiển thị khi đang chạy phân tích (Analyzing)
                if (state == ClassroomEventManager.ClassroomState.Analyzing)
                {
                    if (uiPanel != null && !uiPanel.activeSelf)
                        uiPanel.SetActive(true);

                    float time = ClassroomEventManager.Instance.StateTimer.IsRunning ? (ClassroomEventManager.Instance.StateTimer.RemainingTime(ClassroomEventManager.Instance.Runner) ?? 0f) : 0f;
                    
                    if (statusText != null)
                    {
                        statusText.text = "ANALYZING MEDICAL DATA...";
                        statusText.color = Color.yellow;
                    }
                    if (timerText != null)
                    {
                        timerText.text = $"{Mathf.CeilToInt(time)}s";
                    }

                    if (progressSlider != null)
                    {
                        progressSlider.maxValue = 30f; // Tổng thời gian phân tích
                        progressSlider.value = 30f - time; // Chạy từ 0 -> 30
                    }
                }
                else
                {
                    if (uiPanel != null && uiPanel.activeSelf)
                        uiPanel.SetActive(false);
                }
            }
            else
            {
                if (uiPanel != null && uiPanel.activeSelf)
                    uiPanel.SetActive(false);

                if (!_warnedNull)
                {
                    string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.ToLower();
                    if (sceneName.Contains("school") || sceneName.Contains("truong"))
                    {
                        Debug.LogWarning("[ClassroomUI] ClassroomEventManager.Instance is null! Chưa có Manager trong scene hoặc chưa được spawn.");
                    }
                    _warnedNull = true;
                }
            }
        }
    }
}
