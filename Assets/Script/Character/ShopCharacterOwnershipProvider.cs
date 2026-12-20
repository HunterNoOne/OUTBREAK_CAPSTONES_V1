using System;
using OUTBREAK.Lobby;

namespace OUTBREAK.Character
{
    public sealed class ShopCharacterOwnershipProvider : ICharacterOwnershipProvider
    {
        public event Action<string> OnOwnershipChanged
        {
            add => LobbyShopManager.OnCharacterPurchased += value;
            remove => LobbyShopManager.OnCharacterPurchased -= value;
        }

        public bool IsOwned(string characterId)
        {
            return LobbyShopManager.IsCharacterOwned(characterId);
        }
    }
}
