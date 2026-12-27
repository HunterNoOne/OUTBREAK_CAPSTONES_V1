using UnityEngine;
using OUTBREAK.Core;

namespace Outbreak.Tutorial
{
    /// <summary>
    /// PlayerPrefs-backed implementation of IRoleGuidePersistence (SRP).
    /// </summary>
    public sealed class PlayerPrefsTutorialPersistence : IRoleGuidePersistence
    {
        private const string KeyPrefix = "OUTBREAK_TutorialSeen_";

        public bool HasSeen(PlayerRole role)
        {
            return PlayerPrefs.GetInt(BuildKey(role), 0) == 1;
        }

        public void SetSeen(PlayerRole role, bool seen)
        {
            PlayerPrefs.SetInt(BuildKey(role), seen ? 1 : 0);
            PlayerPrefs.Save();
        }

        private static string BuildKey(PlayerRole role) => $"{KeyPrefix}{role}";
    }
}
