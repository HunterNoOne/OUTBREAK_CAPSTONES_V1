namespace OUTBREAK.Lobby.Shop
{
    /// <summary>
    /// Abstraction for local & session-backed wallet and item ownership storage (DIP / SRP).
    /// </summary>
    public interface IShopStorage
    {
        string GetAccountKey();
        int GetCoins();
        void SetCoins(int amount);

        bool IsMapOwned(int mapIndex);
        void SetMapOwned(int mapIndex);

        bool IsCharacterOwned(string characterId);
        void SetCharacterOwned(string characterId);
    }
}
