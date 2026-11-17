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
        [SerializeField] private Color completedColor = new Color(0.40f, 0.47f, 0.55f, 0.65f); // #64748B dimmed

        // Design System Palette Tokens (Option A: Tactical Sci-Fi Glass)
        private static readonly Color TokenTextSecondary = new Color(0.796f, 0.835f, 0.882f, 0.95f); // #CBD5E1 Slate
        private static readonly Color TokenTacticalCyan  = new Color(0.220f, 0.741f, 0.973f, 1f); // #38BDF8
        private static readonly Color TokenEmeraldMint   = new Color(0.063f, 0.725f, 0.506f, 1f); // #10B981

        private Color originalTextColor = new Color(0.796f, 0.835f, 0.882f, 0.95f);
        private GameTaskObject _task;

        public GameTaskObject Task => _task;

        private void Awake()
        {
            // Tối ưu padding và viền hàng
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

            ConfigureBulletDot(false);

            if (checkmarkObject != null)
            {
                checkmarkObject.SetActive(false);
            }
        }

        private void ConfigureBulletDot(bool isCompleted)
        {
            if (iconImage == null) return;

            iconImage.sprite = null;
            iconImage.raycastTarget = false;
            iconImage.color = isCompleted ? TokenEmeraldMint : TokenTacticalCyan;
            iconImage.gameObject.SetActive(true);

            var rect = iconImage.rectTransform;
            if (rect != null)
            {
                rect.sizeDelta = isCompleted ? new Vector2(7f, 7f) : new Vector2(6f, 6f);
            }

            var le = iconImage.GetComponent<LayoutElement>();
            if (le != null)
            {
                float s = isCompleted ? 7f : 6f;
                le.minWidth = s;
                le.minHeight = s;
                le.preferredWidth = s;
                le.preferredHeight = s;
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
                checkmarkObject.SetActive(done);
                var checkImg = checkmarkObject.GetComponent<Image>();
                if (checkImg != null)
                {
                    checkImg.color = TokenEmeraldMint;
                    checkImg.raycastTarget = false;
                }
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
                checkmarkObject.SetActive(true);
                var checkImg = checkmarkObject.GetComponent<Image>();
                if (checkImg != null)
                {
                    checkImg.color = TokenEmeraldMint;
                    checkImg.raycastTarget = false;
                }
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

