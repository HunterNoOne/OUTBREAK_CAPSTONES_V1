using System;
using UnityEngine;

namespace OUTBREAK.Lobby.Shop
{
    /// <summary>
    /// Orchestrates Shop purchase validation, online/offline execution, and wallet/ownership updates (SRP + DIP).
    /// </summary>
    public sealed class ShopPurchaseService
    {
        private readonly IShopStorage _storage;
        private readonly IShopApiClient _apiClient;

        public bool IsPurchasing { get; private set; }

        public event Action<int> OnCoinsChanged;
        public event Action<int> OnMapPurchased;
        public event Action<string> OnCharacterPurchased;
        public event Action<bool> OnPurchasingStateChanged;
        public event Action<string, bool> OnFeedback; // (message, isSuccess)

        public ShopPurchaseService(IShopStorage storage, IShopApiClient apiClient)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _apiClient = apiClient ?? throw new ArgumentNullException(nameof(apiClient));
        }

        public string GetAccountKey() => _storage.GetAccountKey();
        public int GetCoins() => _storage.GetCoins();

        public void SetCoins(int amount)
        {
            _storage.SetCoins(amount);
            OnCoinsChanged?.Invoke(_storage.GetCoins());
        }

        public bool IsMapOwned(int mapIndex) => _storage.IsMapOwned(mapIndex);
        public bool IsCharacterOwned(string characterId) => _storage.IsCharacterOwned(characterId);

        public void SetCharacterOwnedLocal(string characterId)
        {
            if (string.IsNullOrWhiteSpace(characterId)) return;
            string normalized = characterId.Trim().ToLowerInvariant();
            _storage.SetCharacterOwned(normalized);
            OnCharacterPurchased?.Invoke(normalized);
        }

        public bool TryPurchaseMap(int mapIndex, int price)
        {
            if (IsPurchasing) return false;

            if (_storage.IsMapOwned(mapIndex))
            {
                Debug.LogWarning($"[ShopPurchaseService] Map index {mapIndex} already owned!");
                return false;
            }

            int currentCoins = _storage.GetCoins();
            if (currentCoins < price)
            {
                Debug.LogWarning($"[ShopPurchaseService] Not Enough Coins! Have: {currentCoins}, Need: {price}");
                OnFeedback?.Invoke($"Not Enough Coins! Need {price:N0} Coins.", false);
                return false;
            }

            if (_apiClient.HasServerAuth)
            {
                SetPurchasing(true);
                _apiClient.PurchaseMap(mapIndex, result =>
                {
                    SetPurchasing(false);
                    if (result.Success)
                    {
                        _storage.SetMapOwned(mapIndex);
                        SetCoins(result.RemainingCoins);
                        OnMapPurchased?.Invoke(mapIndex);
                        OnFeedback?.Invoke("Map Unlocked Successfully", true);
                    }
                    else
                    {
                        OnFeedback?.Invoke(result.Message, false);
                    }
                });
                return true;
            }

            SetCoins(currentCoins - price);
            _storage.SetMapOwned(mapIndex);
            OnMapPurchased?.Invoke(mapIndex);
            OnFeedback?.Invoke("Map Unlocked Successfully", true);
            return true;
        }

        public void PurchaseCharacter(
            string characterId,
            int price,
            MonoBehaviour coroutineRunner,
            Action<bool, string> onComplete = null)
        {
            if (string.IsNullOrWhiteSpace(characterId))
            {
                onComplete?.Invoke(false, "Invalid character.");
                return;
            }

            string normalized = characterId.Trim().ToLowerInvariant();
            if (_storage.IsCharacterOwned(normalized))
            {
                onComplete?.Invoke(true, "Already owned.");
                return;
            }

            int currentCoins = _storage.GetCoins();
            if (currentCoins < price)
            {
                onComplete?.Invoke(false, $"NOT ENOUGH COINS (NEED {price:N0})");
                return;
            }

            if (_apiClient.HasServerAuth && coroutineRunner != null)
            {
                SetPurchasing(true);
                coroutineRunner.StartCoroutine(_apiClient.PurchaseCharacter(normalized, result =>
                {
                    SetPurchasing(false);
                    if (result.Success)
                    {
                        SetCoins(result.RemainingCoins);
                        SetCharacterOwnedLocal(normalized);
                        OnFeedback?.Invoke("Character Unlocked!", true);
                        onComplete?.Invoke(true, result.Message);
                    }
                    else
                    {
                        OnFeedback?.Invoke("Purchase Failed", false);
                        onComplete?.Invoke(false, result.Message);
                    }
                }));
                return;
            }

            SetCoins(currentCoins - price);
            SetCharacterOwnedLocal(normalized);
            OnFeedback?.Invoke("Character Unlocked!", true);
            onComplete?.Invoke(true, "Purchase successful.");
        }

        private void SetPurchasing(bool value)
        {
            IsPurchasing = value;
            OnPurchasingStateChanged?.Invoke(value);
        }
    }
}
