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
        }

        public void SetTracked(bool isTracked) { }

        private void OnClickEntry() { }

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
