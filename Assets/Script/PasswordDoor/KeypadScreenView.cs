using TMPro;
using UnityEngine;

namespace Outbreak.PasswordDoor
{
    public class KeypadScreenView : MonoBehaviour
    {
        [Header("Canvas & Display Elements")]
        [SerializeField] private Canvas worldCanvas;
        [SerializeField] private TextMeshProUGUI displayText;

        [Header("Color Theme")]
        [SerializeField] private Color colorNormal = new Color(0.2f, 1f, 0.4f, 1f);
        [SerializeField] private Color colorError = new Color(1f, 0.3f, 0.3f, 1f);
        [SerializeField] private Color colorLockout = new Color(1f, 0.6f, 0.1f, 1f);
        [SerializeField] private Color colorSuccess = new Color(0.3f, 0.9f, 1f, 1f);

        [Header("Legacy Fallback (Optional)")]
        [SerializeField] private TextMesh legacyTextMesh;
        [SerializeField] private TextMeshPro legacyTMP;

        public void Initialize(TextMesh textMesh, TextMeshPro tmp)
        {
            if (textMesh != null) legacyTextMesh = textMesh;
            if (tmp != null) legacyTMP = tmp;
        }

        public void ShowUnpowered()
        {
            SetText("[NO POWER]\nNEED E-BOX", colorError);
        }

        public void ShowWaitingPhase()
        {
            SetText("[LOCKED]\nWRONG ACT", colorLockout);
        }

        public void ShowUnlocked()
        {
            SetText("[ACCESS GRANTED]\nDOOR OPEN", colorSuccess);
        }

        public void ShowLockout(int remainingSeconds)
        {
            SetText($"[LOCKED 10S]\nWAIT {remainingSeconds}s", colorLockout);
        }

        public void ShowIdle()
        {
            SetText("[NUMERIC KEYPAD]\nPRESS [E] TO ENTER", colorNormal);
        }

        public void ShowActiveRound(int round, int totalRounds, string question, string input, string feedback)
        {
            string display;
            Color col = colorNormal;

            if (!string.IsNullOrEmpty(feedback))
            {
                display = $"[{feedback}]\n{question} = {input}";
                col = (feedback.Contains("CORRECT") || feedback.Contains("CORRECT")) ? colorSuccess : colorError;
            }
            else
            {
                display = $"[ROUND {round}/{totalRounds}] {question} = ?\nANSWER: [ {input} ]";
            }

            SetText(display, col);
        }

        public void SetText(string message, Color color)
        {
            if (displayText != null && (worldCanvas == null || worldCanvas.enabled))
            {
                displayText.text = message;
                displayText.color = color;
            }

            if (legacyTMP != null)
            {
                legacyTMP.text = message;
                legacyTMP.color = color;
            }

            if (legacyTextMesh != null)
            {
                legacyTextMesh.text = message;
                legacyTextMesh.color = color;
            }
        }
    }
}
