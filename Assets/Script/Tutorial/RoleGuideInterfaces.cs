using OUTBREAK.Core;

namespace Outbreak.Tutorial
{
    /// <summary>
    /// DIP abstraction for persisting whether a player has dismissed a role's tutorial reminder.
    /// </summary>
    public interface IRoleGuidePersistence
    {
        bool HasSeen(PlayerRole role);
        void SetSeen(PlayerRole role, bool seen);
    }

    /// <summary>
    /// ISP abstraction for displaying the role guide UI.
    /// </summary>
    public interface IRoleGuideView
    {
        bool IsOpen { get; }
        void Open(RoleGuideContentSO content, bool isAlreadySeen);
        void Close();
        void Toggle(RoleGuideContentSO content, bool isAlreadySeen);
    }

    /// <summary>
    /// Strategy abstraction (OCP) for how a role accesses its guide (e.g. Handbook item vs. Hotkey).
    /// </summary>
    public interface IRoleGuideTrigger
    {
        bool SupportsRole(PlayerRole role);
        void Activate(PlayerRole role, System.Action onTriggerRequested);
        void Deactivate();
    }
}
