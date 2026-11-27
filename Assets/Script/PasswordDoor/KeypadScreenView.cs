using TMPro;
using UnityEngine;

namespace Outbreak.PasswordDoor
{
    /// <summary>
    /// View component responsible for rendering the keypad screen via a World Space Canvas and TextMeshProUGUI.
    /// Expects <see cref="worldCanvas"/> and <see cref="displayText"/> to be wired in the prefab/scene.
    /// </summary>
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

        /// <summary>
        /// Binds optional legacy 3D text fallbacks if they were assigned on the board.
        /// </summary>
        public void Initialize(TextMesh textMesh, TextMeshPro tmp)
        {
            if (textMesh != null) legacyTextMesh = textMesh;
            if (tmp != null) legacyTMP = tmp;
        }

        /// <summary>
        /// Displays the unpowered state message.
        /// </summary>
        public void ShowUnpowered()
        {
            SetText("[NO POWER]\nNEED E-BOX", colorError);
        }

        /// <summary>
        /// Displays the waiting-for-phase state message.
        /// </summary>
        public void ShowWaitingPhase()
        {
            SetText("[LOCKED]\nWRONG ACT", colorLockout);
        }

        /// <summary>
        /// Displays the unlocked state message.
        /// </summary>
        public void ShowUnlocked()
        {
            SetText("[ACCESS GRANTED]\nDOOR OPEN", colorSuccess);
        }

        /// <summary>
        /// Displays the lockout countdown in seconds.
        /// </summary>
        public void ShowLockout(int remainingSeconds)
        {
            SetText($"[LOCKED 10S]\nWAIT {remainingSeconds}s", colorLockout);
        }

        /// <summary>
        /// Displays the idle prompt when no player is actively interacting.
        /// </summary>
        public void ShowIdle()
        {
            SetText("[NUMERIC KEYPAD]\nPRESS [E] TO ENTER", colorNormal);
        }

        /// <summary>
        /// Displays the active math round, current input, and optional feedback status.
        /// </summary>
        public void ShowActiveRound(int round, int totalRounds, string question, string input, string feedback)
        {
            string display;
            Color col = colorNormal;

            if (!string.IsNullOrEmpty(feedback))
            {
                display = $"[{feedback}]\n{question} = {input}";
                col = (feedback.Contains("CORRECT") || feedback.Contains("ĐÚNG")) ? colorSuccess : colorError;
            }
            else
            {
                display = $"[ROUND {round}/{totalRounds}] {question} = ?\nANSWER: [ {input} ]";
            }

            SetText(display, col);
        }

        /// <summary>
        /// Sets the screen text and color on the wired World Space Canvas TextMeshProUGUI (and any legacy fallback).
        /// </summary>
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
