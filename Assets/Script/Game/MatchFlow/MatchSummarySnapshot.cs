using System;
using System.Collections.Generic;

namespace Outbreak.Game
{
    [Serializable]
    public class MatchSummarySnapshot
    {
        public string MapName;
        public int DurationSeconds;
        public int CompletedTasks;
        public int TotalTasks;
        public int SurvivorsAlive;
        public int InfectedCount;
        public string MvpName;
        public string MvpReason;
        public List<PlayerSummaryEntry> Players = new List<PlayerSummaryEntry>();
    }

    [Serializable]
    public class PlayerSummaryEntry
    {
        public string Username;
        public string StartingRole;
        public string FinalRole;
        public int TasksCompleted;
        public int Rescues;
        public int DownsInflicted;
        public int ConversionsInflicted;
        public bool LeftEarly;

        public int ContributionScore =>
            (TasksCompleted * 2) +
            (Rescues * 3) +
            (DownsInflicted * 2) +
            (ConversionsInflicted * 3);

        public bool WasConverted =>
            !string.IsNullOrEmpty(StartingRole) &&
            !string.IsNullOrEmpty(FinalRole) &&
            !string.Equals(StartingRole, FinalRole, StringComparison.OrdinalIgnoreCase);
    }
}
