namespace OUTBREAK.Core
{
    /// <summary>
    /// Represents the role of a player in the OUTBREAK game.
    /// </summary>
    public enum PlayerRole : byte
    {
        Unassigned = 0,
        DCA = 1,          // Disease Control Agency (Max 1)
        Infected = 2,     // (Max 2)
        Survivor = 3      // (Remaining players)
    }
}
