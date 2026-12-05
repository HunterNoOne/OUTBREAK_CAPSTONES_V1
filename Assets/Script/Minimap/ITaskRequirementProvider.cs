using System.Collections.Generic;

namespace Outbreak.Minimap
{
    public interface ITaskRequirementProvider
    {
        bool HasMissingRequiredItems(PlayerController player, out IReadOnlyList<string> missingItemIds);
    }
}
