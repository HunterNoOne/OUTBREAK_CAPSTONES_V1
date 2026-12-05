using System;
using System.Collections.Generic;
using System.Text;
using Outbreak.Game;
using UnityEngine;

namespace Outbreak.UI
{
    public static class MatchSummaryFormatter
    {
        private const string InfectedRoleName = "Infected";
        private const string DcaRoleName = "DCA";

        private const string ColorLabel = "#94A3B8";
        private const string ColorDivider = "#475569";
        private const string ColorWhite = "#F8FAFC";
        private const string ColorCyan = "#38BDF8";
        private const string ColorEmerald = "#34D399";
        private const string ColorRed = "#F87171";
        private const string ColorAmber = "#FACC15";
        private const string ColorOrange = "#FB923C";

        public static string FormatDuration(int seconds)
        {
            int clamped = Mathf.Max(0, seconds);
            int minutes = clamped / 60;
            int remainingSeconds = clamped % 60;
            return $"<size=140%><b><color={ColorAmber}>{minutes:00}:{remainingSeconds:00}</color></b></size>";
        }

        public static string FormatTeamStatus(MatchSummarySnapshot snapshot)
        {
            if (snapshot == null)
                return $"<size=120%><b><color={ColorEmerald}>SURVIVORS: 0</color></b>  <color={ColorDivider}>|</color>  <b><color={ColorRed}>INFECTED: 0</color></b>  <color={ColorDivider}>|</color>  <b><color={ColorCyan}>TASKS: 0/0</color></b></size>";

            return $"<size=120%><b><color={ColorEmerald}>SURVIVORS: {snapshot.SurvivorsAlive}</color></b>  <color={ColorDivider}>|</color>  <b><color={ColorRed}>INFECTED: {snapshot.InfectedCount}</color></b>  <color={ColorDivider}>|</color>  <b><color={ColorCyan}>TASKS: {snapshot.CompletedTasks}/{snapshot.TotalTasks}</color></b></size>";
        }

        public static string FormatMvpLine(MatchSummarySnapshot snapshot)
        {
            if (snapshot == null || string.IsNullOrEmpty(snapshot.MvpName))
                return $"<size=125%><b><color={ColorAmber}>MVP:</color></b> <color={ColorLabel}>NONE</color></size>";

            string mvpName = snapshot.MvpName.ToUpperInvariant();
            if (string.IsNullOrEmpty(snapshot.MvpReason))
                return $"<size=130%><b><color={ColorAmber}> MVP: {mvpName}</color></b></size>";

            return $"<size=130%><b><color={ColorAmber}>MVP: {mvpName}</color></b></size>  <size=105%><color={ColorWhite}>({snapshot.MvpReason})</color></size>";
        }

        public static string FormatCoinReward(bool didLocalPlayerWin)
        {
            return didLocalPlayerWin
                ? $"<b><color={ColorAmber}>+10 COINS</color></b>"
                : $"<b><color={ColorLabel}>+0 COINS</color></b>";
        }

        public static string FormatLocalPlayerSummary(MatchSummarySnapshot snapshot, string localUsername, bool? didLocalPlayerWin = null)
        {
            if (snapshot == null || snapshot.Players == null || snapshot.Players.Count == 0)
                return $"<size=115%><color={ColorLabel}>NO PLAYER STATS AVAILABLE</color></size>";

            PlayerSummaryEntry entry = FindPlayer(snapshot.Players, localUsername);
            if (entry == null)
                return $"<size=120%><b><color={ColorLabel}>ROLE: UNKNOWN</color></b></size>";

            var parts = new List<string>
            {
                $"<b>{FormatColoredRoleBadge(entry)}</b>"
            };

            if (IsInfectedRole(entry.FinalRole))
            {
                if (entry.WasConverted && entry.TasksCompleted > 0)
                    parts.Add($"<color={ColorCyan}><b>{entry.TasksCompleted}</b></color> <color={ColorLabel}>Tasks</color>");
                if (entry.WasConverted && entry.Rescues > 0)
                    parts.Add($"<color={ColorEmerald}><b>{entry.Rescues}</b></color> <color={ColorLabel}>Rescues</color>");
                parts.Add($"<color={ColorOrange}><b>{entry.DownsInflicted}</b></color> <color={ColorLabel}>Downs</color>");
                parts.Add($"<color={ColorRed}><b>{entry.ConversionsInflicted}</b></color> <color={ColorLabel}>Infections</color>");
            }
            else
            {
                parts.Add($"<color={ColorCyan}><b>{entry.TasksCompleted}</b></color> <color={ColorLabel}>Tasks</color>");
                parts.Add($"<color={ColorEmerald}><b>{entry.Rescues}</b></color> <color={ColorLabel}>Rescues</color>");
            }

            if (entry.LeftEarly)
                parts.Add($"<color={ColorRed}><b>LEFT EARLY</b></color>");

            if (didLocalPlayerWin.HasValue)
                parts.Add(FormatCoinReward(didLocalPlayerWin.Value && !entry.LeftEarly));

            return $"<size=110%>{string.Join($" <color={ColorDivider}>|</color> ", parts)}</size>";
        }

        public static string FormatMatchDetails(MatchSummarySnapshot snapshot, string outcomeHeadline)
        {
            if (snapshot == null)
            {
                return string.IsNullOrEmpty(outcomeHeadline)
                    ? $"<size=120%><color={ColorLabel}>Match details unavailable.</color></size>"
                    : $"<size=155%><b><color={ColorCyan}>{outcomeHeadline}</color></b></size>\n<size=115%><color={ColorLabel}>Match details unavailable.</color></size>";
            }

            bool isOutbreak = !string.IsNullOrEmpty(outcomeHeadline)
                && outcomeHeadline.IndexOf("OUTBREAK", StringComparison.OrdinalIgnoreCase) >= 0;
            string headlineColor = isOutbreak ? ColorRed : ColorEmerald;

            var sb = new StringBuilder();
            sb.Append("<line-height=145%>");

            if (!string.IsNullOrEmpty(outcomeHeadline))
            {
                sb.AppendLine($"<size=160%><b><color={headlineColor}>{outcomeHeadline}</color></b></size>");
            }

            string mapDisplay = string.IsNullOrEmpty(snapshot.MapName) ? "UNKNOWN" : snapshot.MapName.ToUpperInvariant();
            sb.AppendLine($"<size=120%><color={ColorLabel}>MAP:</color> <b><color={ColorWhite}>{mapDisplay}</color></b>   <color={ColorDivider}>|</color>   <color={ColorLabel}>TIME:</color> {FormatDuration(snapshot.DurationSeconds)}   <color={ColorDivider}>|</color>   <color={ColorLabel}>TASKS:</color> <b><color={ColorCyan}>{snapshot.CompletedTasks}/{snapshot.TotalTasks}</color></b></size>");
            sb.AppendLine(FormatMvpLine(snapshot));
            sb.AppendLine($"<color={ColorDivider}>----------------------------------------------</color>");
            sb.AppendLine($"<size=130%><b><color={ColorCyan}>OPERATIVES IN MATCH</color></b></size>");

            if (snapshot.Players == null || snapshot.Players.Count == 0)
            {
                sb.Append($"<size=115%><color={ColorLabel}>No player records available.</color></size>");
                return sb.ToString();
            }

            for (int i = 0; i < snapshot.Players.Count; i++)
            {
                PlayerSummaryEntry player = snapshot.Players[i];
                if (player == null) continue;

                string name = string.IsNullOrEmpty(player.Username) ? "Player" : player.Username;
                string roleBadge = FormatColoredRoleBadge(player);
                string stats = FormatPlayerStats(player);

                sb.Append($"<size=120%>- <b><color={ColorWhite}>{name}</color></b>  {roleBadge}  <color={ColorDivider}>-</color>  {stats}</size>");
                if (i < snapshot.Players.Count - 1)
                    sb.AppendLine();
            }

            return sb.ToString();
        }

        private static PlayerSummaryEntry FindPlayer(List<PlayerSummaryEntry> players, string localUsername)
        {
            if (string.IsNullOrWhiteSpace(localUsername))
                return null;

            string trimmed = localUsername.Trim();
            for (int i = 0; i < players.Count; i++)
            {
                PlayerSummaryEntry entry = players[i];
                if (entry != null &&
                    !string.IsNullOrEmpty(entry.Username) &&
                    string.Equals(entry.Username.Trim(), trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    return entry;
                }
            }

            return null;
        }

        private static string FormatColoredRoleBadge(PlayerSummaryEntry entry)
        {
            if (entry.WasConverted)
                return $"<color={ColorOrange}>[{entry.StartingRole.ToUpperInvariant()} > {entry.FinalRole.ToUpperInvariant()}]</color>";

            string role = !string.IsNullOrEmpty(entry.FinalRole)
                ? entry.FinalRole
                : (!string.IsNullOrEmpty(entry.StartingRole) ? entry.StartingRole : "Unknown");

            string color = ColorEmerald;
            if (IsInfectedRole(role))
                color = ColorRed;
            else if (string.Equals(role, DcaRoleName, StringComparison.OrdinalIgnoreCase))
                color = ColorCyan;

            return $"<color={color}>[{role.ToUpperInvariant()}]</color>";
        }

        private static string FormatPlayerStats(PlayerSummaryEntry entry)
        {
            var stats = new List<string>();

            if (IsInfectedRole(entry.FinalRole))
            {
                if (entry.WasConverted && entry.TasksCompleted > 0)
                    stats.Add($"<color={ColorCyan}><b>{entry.TasksCompleted}</b></color> Tasks");
                if (entry.WasConverted && entry.Rescues > 0)
                    stats.Add($"<color={ColorEmerald}><b>{entry.Rescues}</b></color> Rescues");
                stats.Add($"<color={ColorOrange}><b>{entry.DownsInflicted}</b></color> Downs");
                stats.Add($"<color={ColorRed}><b>{entry.ConversionsInflicted}</b></color> Infections");
            }
            else
            {
                stats.Add($"<color={ColorCyan}><b>{entry.TasksCompleted}</b></color> Tasks");
                stats.Add($"<color={ColorEmerald}><b>{entry.Rescues}</b></color> Rescues");
            }

            if (entry.LeftEarly)
                stats.Add($"<color={ColorRed}><b>Left Early</b></color>");

            return string.Join($" <color={ColorDivider}>|</color> ", stats);
        }

        private static bool IsInfectedRole(string role)
        {
            return string.Equals(role, InfectedRoleName, StringComparison.OrdinalIgnoreCase);
        }
    }
}
