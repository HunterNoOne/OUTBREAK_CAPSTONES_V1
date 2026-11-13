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
        [SerializeField] private Color completedColor = new Color(0.518f, 0.573f, 0.651f, 0.55f); // #8492A6 dimmed

        // Design System Palette Tokens
        private static readonly Color TokenTextSecondary = new Color(0.518f, 0.573f, 0.651f, 1f); // #8492A6
        private static readonly Color TokenAccentActive  = new Color(0.145f, 0.851f, 0.804f, 1f); // #25D9CD

        private Color originalTextColor = new Color(0.518f, 0.573f, 0.651f, 1f);
        private GameTaskObject _task;

        public GameTaskObject Task => _task;

        private void Awake()
        {
            // Xóa bỏ dải nền đen riêng lẻ phía sau từng dòng mục tiêu nếu Prefab cũ còn bật
            var rowBg = GetComponent<Image>();
            if (rowBg != null)
            {
                rowBg.enabled = false;
                rowBg.raycastTarget = false;
            }

            if (taskNameText != null)
            {
                taskNameText.color = TokenTextSecondary;
                taskNameText.raycastTarget = false;
                originalTextColor = TokenTextSecondary;
            }

            // Biến icon đầu dòng thành dấu chấm tròn (Bullet dot 4px)
            ConfigureBulletDot(false);

            // Ẩn ô vuông xanh checkmark cũ ở cuối dòng
            if (checkmarkObject != null)
            {
                checkmarkObject.SetActive(false);
            }
        }

        private void ConfigureBulletDot(bool isCompleted)
        {
            if (iconImage == null) return;

            iconImage.sprite = null; // Dùng khối vuông/tròn tối giản 4x4px, bỏ khung cờ lê cũ
            iconImage.raycastTarget = false;
            iconImage.color = isCompleted ? TokenAccentActive : TokenTextSecondary;
            iconImage.gameObject.SetActive(true);

            var rect = iconImage.rectTransform;
            if (rect != null)
            {
                rect.sizeDelta = new Vector2(4f, 4f);
            }

            var le = iconImage.GetComponent<LayoutElement>();
            if (le != null)
            {
                le.minWidth = 4f;
                le.minHeight = 4f;
                le.preferredWidth = 4f;
                le.preferredHeight = 4f;
            }
        }

        public void Initialize(GameTaskObject task)
        {
            _task = task;

            bool done = task != null && task.IsCompleted;

            if (taskNameText != null && task != null)
            {
                taskNameText.text = task.displayName;
                taskNameText.color = done ? completedColor : TokenTextSecondary;
                taskNameText.fontStyle = done ? FontStyles.Strikethrough : FontStyles.Normal;
            }

            ConfigureBulletDot(done);

            if (checkmarkObject != null)
            {
                checkmarkObject.SetActive(false);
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
                taskNameText.fontStyle = FontStyles.Normal;
                originalTextColor = color;
            }
            ConfigureBulletDot(false);
            if (iconImage != null) iconImage.color = color;
            if (checkmarkObject != null) checkmarkObject.SetActive(false);
        }

        public void MarkAsCompleted()
        {
            ConfigureBulletDot(true);

            if (checkmarkObject != null)
            {
                checkmarkObject.SetActive(false);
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
            ConfigureBulletDot(false);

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

