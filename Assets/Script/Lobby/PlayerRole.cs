namespace OUTBREAK.Core
{
    /// <summary>
    /// Represents the role of a player in the OUTBREAK game.
    /// </summary>
    public enum PlayerRole : byte
    {
        Unassigned = 0,
        DCA = 1,          // Disease Control Agency (exactly 1 per match)
        Infected = 2,     // (exactly 1 per match)
        Survivor = 3      // (Remaining players)
    }
}
