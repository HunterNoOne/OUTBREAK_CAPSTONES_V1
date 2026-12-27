using System;
using System.Collections.Generic;
using UnityEngine;
using OUTBREAK.Core;

namespace Outbreak.Tutorial
{
    [Serializable]
    public sealed class TutorialRoleSection
    {
        public PlayerRole role;
        public List<TutorialTopic> topics = new List<TutorialTopic>();
    }

    /// <summary>
    /// Editable ScriptableObject data asset (SRP) for the Tutorial Book.
    /// Edit all roles, topics, titles, descriptions, and image names directly in Unity Inspector.
    /// </summary>
    [CreateAssetMenu(fileName = "TutorialCatalogData", menuName = "OUTBREAK/Tutorial/Tutorial Catalog Asset")]
    public sealed class TutorialCatalogSO : ScriptableObject
    {
        public List<TutorialRoleSection> sections = new List<TutorialRoleSection>();

        public Dictionary<PlayerRole, List<TutorialTopic>> ToDictionary()
        {
            var dict = new Dictionary<PlayerRole, List<TutorialTopic>>();
            if (sections == null) return dict;

            foreach (var sec in sections)
            {
                if (sec != null && sec.role != PlayerRole.Unassigned)
                    dict[sec.role] = sec.topics ?? new List<TutorialTopic>();
            }
            return dict;
        }
    }
}
