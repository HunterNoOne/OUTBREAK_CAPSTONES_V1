using System;
using System.Collections;
using UnityEngine;

namespace OUTBREAK.Lobby.Shop
{
    /// <summary>
    /// Abstraction for all remote Shop HTTP calls (DIP / SRP).
    /// </summary>
    public interface IShopApiClient
    {
        bool HasServerAuth { get; }

        IEnumerator FetchActiveMaps(Action<ShopMapServerItem[]> onSuccess);
        IEnumerator FetchActiveCharacters(Action<ShopCharacterServerItem[]> onSuccess);
        IEnumerator LoadThumbnailSprite(string rawUrl, Action<Sprite> onLoaded);
        IEnumerator PurchaseCharacter(string characterId, Action<ShopPurchaseResult> onComplete);
        void PurchaseMap(int mapIndex, Action<ShopPurchaseResult> onComplete);
    }
}
