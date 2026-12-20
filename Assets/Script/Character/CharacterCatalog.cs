using System;
using System.Collections.Generic;
using UnityEngine;

namespace OUTBREAK.Character
{
    [CreateAssetMenu(fileName = "CharacterCatalog", menuName = "OUTBREAK/Character Catalog")]
    public class CharacterCatalog : ScriptableObject
    {
        public const string DefaultResourcePath = "CharacterCatalog";

        private static CharacterCatalog _cachedInstance;

        [SerializeField] private List<CharacterDefinition> characters = new List<CharacterDefinition>();

        public static CharacterCatalog Instance
        {
            get
            {
                if (_cachedInstance == null)
                {
                    _cachedInstance = Resources.Load<CharacterCatalog>(DefaultResourcePath);
                }
                return _cachedInstance;
            }
        }

        public IReadOnlyList<CharacterDefinition> GetAll() => characters;

        public CharacterDefinition GetDefault()
        {
            return characters.Count > 0 ? characters[0] : null;
        }

        public CharacterDefinition GetById(string characterId)
        {
            if (string.IsNullOrWhiteSpace(characterId))
            {
                return GetDefault();
            }

            string normalized = characterId.Trim();
            for (int i = 0; i < characters.Count; i++)
            {
                var entry = characters[i];
                if (entry != null && string.Equals(entry.characterId, normalized, StringComparison.OrdinalIgnoreCase))
                {
                    return entry;
                }
            }

            return GetDefault();
        }

        public void SetCharacters(List<CharacterDefinition> definitions)
        {
            characters = definitions ?? new List<CharacterDefinition>();
        }

        public CharacterDefinition UpsertRuntimeCharacter(
            string characterId,
            string displayName,
            int price,
            string prefabKey,
            string thumbnailUrl,
            string description)
        {
            if (string.IsNullOrWhiteSpace(characterId)) return null;
            string normalized = characterId.Trim().ToLowerInvariant();

            CharacterDefinition existing = null;
            for (int i = 0; i < characters.Count; i++)
            {
                if (characters[i] != null && string.Equals(characters[i].characterId, normalized, StringComparison.OrdinalIgnoreCase))
                {
                    existing = characters[i];
                    break;
                }
            }

            if (existing == null)
            {
                existing = new CharacterDefinition { characterId = normalized };
                characters.Add(existing);
            }

            if (!string.IsNullOrWhiteSpace(displayName)) existing.displayName = displayName.Trim();
            if (!string.IsNullOrWhiteSpace(description)) existing.description = description.Trim();
            existing.price = Mathf.Max(0, price);
            existing.unlockedByDefault = existing.price <= 0;
            if (!string.IsNullOrWhiteSpace(prefabKey)) existing.prefabKey = prefabKey.Trim();
            if (!string.IsNullOrWhiteSpace(thumbnailUrl)) existing.thumbnailUrl = thumbnailUrl.Trim();

            if (existing.lobbyVisualPrefab == null || !existing.matchPrefab.IsValid)
            {
                var template = FindByPrefabKey(existing.prefabKey) ?? GetDefault();
                if (template != null)
                {
                    if (existing.lobbyVisualPrefab == null) existing.lobbyVisualPrefab = template.lobbyVisualPrefab;
                    if (!existing.matchPrefab.IsValid) existing.matchPrefab = template.matchPrefab;
                    if (existing.thumbnail == null) existing.thumbnail = template.thumbnail;
                }
            }

            return existing;
        }

        private CharacterDefinition FindByPrefabKey(string prefabKey)
        {
            if (string.IsNullOrWhiteSpace(prefabKey)) return null;
            string key = prefabKey.Trim();

            for (int i = 0; i < characters.Count; i++)
            {
                var c = characters[i];
                if (c == null) continue;
                if (string.Equals(c.prefabKey, key, StringComparison.OrdinalIgnoreCase)) return c;
                if (c.lobbyVisualPrefab != null && string.Equals(c.lobbyVisualPrefab.name, key, StringComparison.OrdinalIgnoreCase)) return c;
            }

            return null;
        }
    }
}
