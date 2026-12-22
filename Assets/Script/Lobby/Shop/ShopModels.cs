using System;

namespace OUTBREAK.Lobby.Shop
{
    [Serializable]
    public class ShopMapListWrapper
    {
        public ShopMapServerItem[] items;
    }

    [Serializable]
    public class ShopMapServerItem
    {
        public int mapId;
        public string name;
        public int price;
        public bool isActive;
        public string thumbnailUrl;
    }

    [Serializable]
    public class ShopCharacterListWrapper
    {
        public ShopCharacterServerItem[] items;
    }

    [Serializable]
    public class ShopCharacterServerItem
    {
        public string characterId;
        public string name;
        public int price;
        public bool isActive;
        public string prefabKey;
        public string thumbnailUrl;
        public string description;
    }

    [Serializable]
    public class PurchaseCharacterServerResponse
    {
        public bool success;
        public string message;
        public string error;
        public int coins;
        public string[] unlockedCharacters;
    }

    public readonly struct ShopPurchaseResult
    {
        public bool Success { get; }
        public string Message { get; }
        public int RemainingCoins { get; }

        public ShopPurchaseResult(bool success, string message, int remainingCoins)
        {
            Success = success;
            Message = message;
            RemainingCoins = remainingCoins;
        }
    }
}
