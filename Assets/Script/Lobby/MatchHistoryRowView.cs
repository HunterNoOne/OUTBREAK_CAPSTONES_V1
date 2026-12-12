using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
    public class MatchHistoryRowView : MonoBehaviour
    {
        [SerializeField] private Image imgResultBadge;
        [SerializeField] private TextMeshProUGUI txtResult;
        [SerializeField] private TextMeshProUGUI txtRole;
        [SerializeField] private TextMeshProUGUI txtMapName;
        [SerializeField] private TextMeshProUGUI txtDuration;
        [SerializeField] private TextMeshProUGUI txtQuizStats;
        [SerializeField] private TextMeshProUGUI txtCoins;

        public void Bind(PlayerMatchHistoryItem item)
        {
            if (item == null) return;

            bool isLeftEarly = string.Equals(item.outcome, "LeftEarly", StringComparison.OrdinalIgnoreCase);
            bool isWin = item.isWin || string.Equals(item.outcome, "Won", StringComparison.OrdinalIgnoreCase);

            if (txtResult != null)
            {
                if (isLeftEarly)
                {
                    txtResult.text = "LEFT EARLY";
                    txtResult.color = new Color(0.75f, 0.78f, 0.82f, 1f);
                }
                else if (isWin)
                {
                    txtResult.text = "WIN";
                    txtResult.color = new Color(0.0f, 1.0f, 0.55f, 1f);
                }
                else
                {
                    txtResult.text = "LOSS";
                    txtResult.color = new Color(1.0f, 0.42f, 0.42f, 1f);
                }
            }

            if (imgResultBadge != null)
            {
                if (isLeftEarly)
                {
                    imgResultBadge.color = new Color(0.24f, 0.26f, 0.30f, 0.95f);
                }
                else if (isWin)
                {
                    imgResultBadge.color = new Color(0.08f, 0.35f, 0.18f, 0.95f);
                }
                else
                {
                    imgResultBadge.color = new Color(0.38f, 0.12f, 0.12f, 0.95f);
                }
            }

            if (txtRole != null)
            {
                string startRole = !string.IsNullOrEmpty(item.role) ? item.role : "Unknown";
                txtRole.text = (!string.IsNullOrEmpty(item.finalRole) && !string.Equals(item.role, item.finalRole, StringComparison.OrdinalIgnoreCase))
                    ? $"{startRole} → {item.finalRole}"
                    : startRole;
            }

            if (txtMapName != null)
            {
                txtMapName.text = !string.IsNullOrEmpty(item.mapName)
                    ? item.mapName
                    : (!string.IsNullOrEmpty(item.mapId) ? item.mapId : "Unknown Map");
            }

            int quizCorrect = Mathf.Max(0, item.quizCorrectCount);
            int quizWrong = Mathf.Max(0, item.quizWrongCount);
            int quizTotal = quizCorrect + quizWrong;

            if (txtDuration != null)
            {
                int mins = Mathf.Max(0, item.durationSeconds) / 60;
                int secs = Mathf.Max(0, item.durationSeconds) % 60;
                txtDuration.text = txtQuizStats == null && quizTotal > 0
                    ? $"{mins:D2}:{secs:D2}  |  Quiz {quizCorrect}/{quizTotal}"
                    : $"{mins:D2}:{secs:D2}";
            }

            if (txtQuizStats != null)
            {
                txtQuizStats.text = quizTotal > 0 ? $"Quiz {quizCorrect}/{quizTotal}" : "Quiz 0/0";
                txtQuizStats.color = quizTotal > 0
                    ? new Color(0.08f, 0.78f, 0.92f, 1f)
                    : new Color(0.50f, 0.55f, 0.60f, 1f);
            }

            if (txtCoins != null)
            {
                txtCoins.text = item.coinsAwarded > 0 ? $"+{item.coinsAwarded} Coins" : "+0 Coins";
                txtCoins.color = item.coinsAwarded > 0 ? new Color(1.0f, 0.84f, 0.0f, 1f) : new Color(0.50f, 0.55f, 0.60f, 1f);
            }
        }
    }
}
