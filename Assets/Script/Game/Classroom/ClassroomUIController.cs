using UnityEngine;
using TMPro;
using Outbreak.Game.Classroom;

namespace Outbreak.Game.UI
{
    public class ClassroomUIController : MonoBehaviour
    {
        [SerializeField] private GameObject uiPanel;
        [SerializeField] private TextMeshProUGUI statusText;
        [SerializeField] private TextMeshProUGUI timerText;
        
        private void Start()
        {
            if (uiPanel != null)
                uiPanel.SetActive(false);
        }

        private bool _warnedNull = false;
        private ClassroomEventManager.ClassroomState _lastState = ClassroomEventManager.ClassroomState.WaitingForMatchStart;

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

                if (state == ClassroomEventManager.ClassroomState.Active)
                {
                    if (uiPanel != null && !uiPanel.activeSelf)
                        uiPanel.SetActive(true);

                    float time = ClassroomEventManager.Instance.StateTimer.IsRunning ? (ClassroomEventManager.Instance.StateTimer.RemainingTime(ClassroomEventManager.Instance.Runner) ?? 0f) : 0f;
                    
                    if (ClassroomEventManager.Instance.IsLockedIn)
                    {
                        statusText.text = "ĐÃ KHÓA CHỖ!";
                        statusText.color = Color.red;
                    }
                    else
                    {
                        statusText.text = "LỚP HỌC MỞ! HÃY TÌM BÀN!";
                        statusText.color = Color.yellow;
                    }
                    
                    timerText.text = $"{Mathf.CeilToInt(time)}s";
                }
                else
                {
                    if (uiPanel != null && uiPanel.activeSelf)
                        uiPanel.SetActive(false);
                }
            }
            else
            {
                if (!_warnedNull)
                {
                    Debug.LogWarning("[ClassroomUI] ClassroomEventManager.Instance is null! Chưa có Manager trong scene hoặc chưa được spawn.");
                    _warnedNull = true;
                }
            }
        }
    }
}
