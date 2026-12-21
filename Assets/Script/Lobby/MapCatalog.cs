using System.Collections.Generic;
using UnityEngine;

namespace OUTBREAK.Lobby
{
    [CreateAssetMenu(fileName = "MapCatalog", menuName = "OUTBREAK/Map Catalog")]
    public class MapCatalog : ScriptableObject
    {
        public const string DefaultResourcePath = "MapCatalog";

        private static MapCatalog _cachedInstance;

        [SerializeField] private List<MapInfo> maps = new List<MapInfo>();

        public static MapCatalog Instance
        {
            get
            {
                if (_cachedInstance == null)
                {
                    _cachedInstance = Resources.Load<MapCatalog>(DefaultResourcePath);
                }
                return _cachedInstance;
            }
        }

        public IReadOnlyList<MapInfo> GetAll() => maps;

        public MapInfo GetDefault() => maps.Count > 0 ? maps[0] : null;

        public MapInfo GetById(int mapId)
        {
            for (int i = 0; i < maps.Count; i++)
            {
                if (maps[i] != null && maps[i].MapId == mapId)
                {
                    return maps[i];
                }
            }
            return GetDefault();
        }

        public void SetMaps(List<MapInfo> definitions)
        {
            maps = definitions ?? new List<MapInfo>();
        }

        public MapInfo UpsertRuntimeMap(int mapId, string mapName, int price, string thumbnailUrl)
        {
            MapInfo existing = null;
            for (int i = 0; i < maps.Count; i++)
            {
                if (maps[i] != null && maps[i].MapId == mapId)
                {
                    existing = maps[i];
                    break;
                }
            }

            if (existing == null)
            {
                existing = new MapInfo { MapId = mapId };
                maps.Add(existing);
            }

            if (!string.IsNullOrWhiteSpace(mapName)) existing.MapName = mapName.Trim();
            existing.Price = Mathf.Max(0, price);
            existing.UnlockedByDefault = existing.Price <= 0;
            if (!string.IsNullOrWhiteSpace(thumbnailUrl)) existing.ThumbnailUrl = thumbnailUrl.Trim();

            return existing;
        }
    }
}
