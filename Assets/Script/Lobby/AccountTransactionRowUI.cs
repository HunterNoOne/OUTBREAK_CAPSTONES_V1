using System;
using TMPro;
using UnityEngine;

namespace OUTBREAK.Lobby
{
    public class AccountTransactionRowUI : MonoBehaviour
    {
        private static readonly Color ColorTopUp = new Color(0f, 1f, 0.64f, 1f);
        private static readonly Color ColorPurchase = new Color(1f, 0.84f, 0.25f, 1f);
        private static readonly Color ColorPending = new Color(0.65f, 0.72f, 0.80f, 1f);

        [SerializeField] private TextMeshProUGUI txtTitle;
        [SerializeField] private TextMeshProUGUI txtAmount;
        [SerializeField] private TextMeshProUGUI txtStatus;
        [SerializeField] private TextMeshProUGUI txtDate;

        public void Bind(string type, string title, int coinsDelta, int amountVnd, string status, string createdAtIso)
        {
            bool isTopUp = string.Equals(type, "topup", StringComparison.OrdinalIgnoreCase);

            if (txtTitle != null)
            {
                txtTitle.text = string.IsNullOrWhiteSpace(title) ? (isTopUp ? "Top-Up Coins" : "Shop Purchase") : title;
            }

            if (txtAmount != null)
            {
                string sign = coinsDelta >= 0 ? "+" : "-";
                string vndSuffix = isTopUp && amountVnd > 0 ? $" ({amountVnd:N0}đ)" : string.Empty;
                txtAmount.text = $"{sign}{Mathf.Abs(coinsDelta):N0} COINS{vndSuffix}";
                txtAmount.color = isTopUp ? ColorTopUp : ColorPurchase;
            }

            if (txtStatus != null)
            {
                txtStatus.text = string.IsNullOrWhiteSpace(status) ? "COMPLETED" : status.ToUpperInvariant();
                txtStatus.color = string.Equals(status, "PAID", StringComparison.OrdinalIgnoreCase) ||
                                  string.Equals(status, "COMPLETED", StringComparison.OrdinalIgnoreCase)
                    ? ColorTopUp
                    : ColorPending;
            }

            if (txtDate != null)
            {
                if (DateTime.TryParse(createdAtIso, out var dt))
                {
                    txtDate.text = dt.ToLocalTime().ToString("HH:mm dd/MM/yyyy");
                }
                else
                {
                    txtDate.text = createdAtIso ?? string.Empty;
                }
            }
        }
    }
}
