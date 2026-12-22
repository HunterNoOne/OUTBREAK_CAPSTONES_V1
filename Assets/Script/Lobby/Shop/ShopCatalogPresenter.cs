using System;
using System.Collections.Generic;
using OUTBREAK.Character;
using UnityEngine;

namespace OUTBREAK.Lobby.Shop
{
    /// <summary>
    /// Manages spawning, updating, hiding, and refreshing Map & Character Shop UI cards (SRP).
    /// </summary>
    public sealed class ShopCatalogPresenter
    {
        private readonly IShopApiClient _apiClient;
        private readonly List<LobbyShopMapCard> _mapCards = new List<LobbyShopMapCard>();
        private readonly List<LobbyShopCharacterCard> _characterCards = new List<LobbyShopCharacterCard>();

        private Transform _mapContainer;
        private LobbyShopMapCard _mapCardPrefab;
        private Transform _characterContainer;
        private LobbyShopCharacterCard _characterCardPrefab;

        public ShopCatalogPresenter(IShopApiClient apiClient)
        {
            _apiClient = apiClient ?? throw new ArgumentNullException(nameof(apiClient));
        }

        public void BindContainers(
            Transform mapContainer,
            LobbyShopMapCard mapCardPrefab,
            Transform characterContainer,
            LobbyShopCharacterCard characterCardPrefab,
            IEnumerable<LobbyShopMapCard> existingMapCards)
        {
            _mapContainer = mapContainer;
            _mapCardPrefab = mapCardPrefab;
            _characterContainer = characterContainer;
            _characterCardPrefab = characterCardPrefab;

            _mapCards.Clear();
            if (existingMapCards != null)
            {
                foreach (var card in existingMapCards)
                {
                    if (card != null && !_mapCards.Contains(card))
                        _mapCards.Add(card);
                }
            }
        }

        public void SyncAllCatalogs(MonoBehaviour runner)
        {
            if (runner == null) return;
            runner.StartCoroutine(_apiClient.FetchActiveMaps(items => ApplyMapCatalog(items, runner)));
            runner.StartCoroutine(_apiClient.FetchActiveCharacters(items => ApplyCharacterCatalog(items, runner)));
        }

        public void RefreshAllCards()
        {
            for (int i = 0; i < _mapCards.Count; i++)
            {
                if (_mapCards[i] != null) _mapCards[i].RefreshCardState();
            }

            for (int i = 0; i < _characterCards.Count; i++)
            {
                if (_characterCards[i] != null) _characterCards[i].RefreshCardState();
            }
        }

        public void SetAllCardsPurchasing(bool purchasing)
        {
            for (int i = 0; i < _mapCards.Count; i++)
            {
                if (_mapCards[i] != null) _mapCards[i].SetPurchasingState(purchasing);
            }
        }

        private void ApplyMapCatalog(ShopMapServerItem[] items, MonoBehaviour runner)
        {
            var localMapCatalog = MapCatalog.Instance;
            var activePaidMapIds = new HashSet<int>();

            foreach (var item in items)
            {
                if (item == null) continue;

                var localMapDef = localMapCatalog != null
                    ? localMapCatalog.UpsertRuntimeMap(item.mapId, item.name, item.price, item.thumbnailUrl)
                    : null;

                if (item.price <= 0) continue;
                activePaidMapIds.Add(item.mapId);

                LobbyShopMapCard targetCard = _mapCards.Find(c => c != null && c.MapIndex == item.mapId);
                if (targetCard != null)
                {
                    targetCard.gameObject.SetActive(true);
                    targetCard.ApplyServerCatalog(item.name, item.price);
                    if (localMapDef?.PreviewImage != null) targetCard.SetThumbnail(localMapDef.PreviewImage);
                }
                else if (_mapCardPrefab != null && _mapContainer != null)
                {
                    targetCard = UnityEngine.Object.Instantiate(_mapCardPrefab, _mapContainer);
                    targetCard.gameObject.SetActive(true);
                    targetCard.Setup(item.mapId, item.name, item.price);
                    if (localMapDef?.PreviewImage != null) targetCard.SetThumbnail(localMapDef.PreviewImage);
                    _mapCards.Add(targetCard);
                }

                if (targetCard != null && !string.IsNullOrWhiteSpace(item.thumbnailUrl))
                {
                    LobbyShopMapCard capturedCard = targetCard;
                    runner.StartCoroutine(_apiClient.LoadThumbnailSprite(item.thumbnailUrl, sprite =>
                    {
                        if (localMapDef != null) localMapDef.PreviewImage = sprite;
                        if (capturedCard != null) capturedCard.SetThumbnail(sprite);
                    }));
                }
            }

            foreach (var card in _mapCards)
            {
                if (card != null && !activePaidMapIds.Contains(card.MapIndex))
                    card.gameObject.SetActive(false);
            }
        }

        private void ApplyCharacterCatalog(ShopCharacterServerItem[] items, MonoBehaviour runner)
        {
            var localCatalog = CharacterCatalog.Instance;
            var activePaidCharIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var item in items)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.characterId)) continue;

                var localDef = localCatalog != null
                    ? localCatalog.UpsertRuntimeCharacter(
                        item.characterId,
                        item.name,
                        item.price,
                        item.prefabKey,
                        item.thumbnailUrl,
                        item.description)
                    : null;

                LobbyShopCharacterCard targetCard = null;
                if (item.price > 0)
                {
                    activePaidCharIds.Add(item.characterId);
                    targetCard = _characterCards.Find(c =>
                        c != null && string.Equals(c.CharacterId, item.characterId, StringComparison.OrdinalIgnoreCase));

                    if (targetCard != null)
                    {
                        targetCard.gameObject.SetActive(true);
                        targetCard.Setup(item.characterId, item.name, item.price, localDef?.thumbnail);
                    }
                    else if (_characterCardPrefab != null && _characterContainer != null)
                    {
                        targetCard = UnityEngine.Object.Instantiate(_characterCardPrefab, _characterContainer);
                        targetCard.gameObject.SetActive(true);
                        targetCard.Setup(item.characterId, item.name, item.price, localDef?.thumbnail);
                        _characterCards.Add(targetCard);
                    }
                }

                if (!string.IsNullOrWhiteSpace(item.thumbnailUrl))
                {
                    LobbyShopCharacterCard capturedCard = targetCard;
                    runner.StartCoroutine(_apiClient.LoadThumbnailSprite(item.thumbnailUrl, sprite =>
                    {
                        if (localDef != null) localDef.thumbnail = sprite;
                        if (capturedCard != null) capturedCard.Setup(capturedCard.CharacterId, null, -1, sprite);
                    }));
                }
            }

            foreach (var card in _characterCards)
            {
                if (card != null && !activePaidCharIds.Contains(card.CharacterId))
                    card.gameObject.SetActive(false);
            }
        }
    }
}
