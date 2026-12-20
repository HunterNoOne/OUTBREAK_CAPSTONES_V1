using System;

namespace OUTBREAK.Character
{
    public interface ICharacterOwnershipProvider
    {
        event Action<string> OnOwnershipChanged;
        bool IsOwned(string characterId);
    }

    public sealed class DefaultFreeOwnershipProvider : ICharacterOwnershipProvider
    {
        public event Action<string> OnOwnershipChanged
        {
            add { }
            remove { }
        }

        public bool IsOwned(string characterId)
        {
            return !string.IsNullOrWhiteSpace(characterId);
        }
    }
}
