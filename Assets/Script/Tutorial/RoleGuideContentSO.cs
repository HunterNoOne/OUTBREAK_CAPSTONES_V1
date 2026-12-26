using System;
using UnityEngine;
using OUTBREAK.Core;

namespace Outbreak.Tutorial
{
    [Serializable]
    public struct GuideTabContent
    {
        public string tabTitle;
        [TextArea(4, 12)]
        public string bodyText;
        public Sprite illustration;
    }

    public enum RoleGuideTheme
    {
        Notebook = 0,
        BioOverlay = 1
    }

    /// <summary>
    /// Pure data container (SRP) describing the 4-tab field guide for a specific PlayerRole.
    /// </summary>
    [CreateAssetMenu(fileName = "RoleGuide_", menuName = "OUTBREAK/Tutorial/Role Guide Content")]
    public class RoleGuideContentSO : ScriptableObject
    {
        public PlayerRole role;
        public RoleGuideTheme theme = RoleGuideTheme.Notebook;
        public string headerTitle;
        public string subtitle;
        public Color accentColor = Color.white;
        public GuideTabContent[] tabs = new GuideTabContent[4];
    }
}
