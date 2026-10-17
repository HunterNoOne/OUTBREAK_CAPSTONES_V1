using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Outbreak.Game;

namespace Outbreak.UI
{
    public class TaskEntryUI : MonoBehaviour
    {
        [SerializeField] private Image iconImage;
        [SerializeField] private TextMeshProUGUI taskNameText;
        [SerializeField] private GameObject checkmarkObject;
        [SerializeField] private Color completedColor = Color.gray;

        private Color originalTextColor;
        private GameTaskObject _task;

        public GameTaskObject Task => _task;

        private void Awake()
        {
            if (taskNameText != null)
            {
                originalTextColor = taskNameText.color;
            }

            var btn = GetComponent<Button>() ?? gameObject.AddComponent<Button>();
            btn.onClick.RemoveListener(OnClickEntry);
            btn.onClick.AddListener(OnClickEntry);

            TaskNavigationGuide.OnSelectedTaskChanged += HandleSelectedTaskChanged;
        }

        private void OnDestroy()
        {
            TaskNavigationGuide.OnSelectedTaskChanged -= HandleSelectedTaskChanged;
        }

        public void Initialize(GameTaskObject task)
        {
            _task = task;

            if (taskNameText != null)
            {
                taskNameText.text = task.displayName;
                taskNameText.color = originalTextColor;
                taskNameText.fontStyle = FontStyles.Normal;
            }

            if (iconImage != null && task.taskIcon != null)
            {
                iconImage.sprite = task.taskIcon;
                iconImage.gameObject.SetActive(true);
            }
            else if (iconImage != null)
            {
                iconImage.gameObject.SetActive(false);
            }

            if (checkmarkObject != null)
            {
                checkmarkObject.SetActive(task.IsCompleted);
            }

            // Đồng bộ trạng thái tracked ban đầu
            bool isCurrent = TaskNavigationGuide.Instance != null && TaskNavigationGuide.Instance.SelectedTask == task;
            SetTracked(isCurrent);
        }

        private void HandleSelectedTaskChanged(GameTaskObject newSelected)
        {
            SetTracked(newSelected == _task);
        }

        public void SetTracked(bool isTracked)
        {
            if (_task == null || _task.IsCompleted || taskNameText == null) return;

            if (isTracked)
            {
                taskNameText.text = $"> {_task.displayName}";
                taskNameText.color = new Color(0f, 0.95f, 1f, 1f); // Neon Cyan
                taskNameText.fontStyle = FontStyles.Bold;
            }
            else
            {
                taskNameText.text = _task.displayName;
                taskNameText.color = originalTextColor;
                taskNameText.fontStyle = FontStyles.Normal;
            }
        }

        private void OnClickEntry()
        {
            if (_task != null && !_task.IsCompleted && TaskNavigationGuide.Instance != null)
            {
                TaskNavigationGuide.Instance.SetTargetTask(_task);
                Debug.Log($"[TaskListUI] Đã chọn điều hướng tới nhiệm vụ: {_task.displayName}");
            }
        }

        /// <summary>Dòng nhiệm vụ phát sinh giữa trận (không có GameTaskObject), ví dụ lau camera bị che.</summary>
        public void InitializeCustom(string title, Color color)
        {
            if (taskNameText != null)
            {
                taskNameText.text = title;
                taskNameText.color = color;
                taskNameText.fontStyle = FontStyles.Bold;
                originalTextColor = color;
            }
            if (iconImage != null) iconImage.gameObject.SetActive(false);
            if (checkmarkObject != null) checkmarkObject.SetActive(false);
        }

        public void MarkAsCompleted()
        {
            if (checkmarkObject != null)
            {
                checkmarkObject.SetActive(true);
            }

            if (taskNameText != null)
            {
                taskNameText.text = _task != null ? _task.displayName : taskNameText.text;
                taskNameText.fontStyle = FontStyles.Strikethrough;
                taskNameText.color = completedColor;
            }
        }

        public void MarkAsOpen()
        {
            if (checkmarkObject != null)
                checkmarkObject.SetActive(false);

            if (taskNameText != null)
            {
                taskNameText.fontStyle = FontStyles.Normal;
                taskNameText.color = originalTextColor;
            }
        }
    }
}
