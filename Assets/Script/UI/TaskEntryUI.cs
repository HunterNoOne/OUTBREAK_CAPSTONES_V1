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

        private void Awake()
        {
            if (taskNameText != null)
            {
                originalTextColor = taskNameText.color;
            }
        }

        public void Initialize(GameTaskObject task)
        {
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

        public void MarkAsCompleted()
        {
            if (checkmarkObject != null)
            {
                checkmarkObject.SetActive(true);
            }

            if (taskNameText != null)
            {
                // Optional: Thêm gạch ngang chữ và đổi màu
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
