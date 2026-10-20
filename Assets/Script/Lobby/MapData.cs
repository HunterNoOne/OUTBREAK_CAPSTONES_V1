using System;
using System.Collections.Generic;
using UnityEngine;

namespace OUTBREAK.Lobby
{
    [Serializable]
    public class MapInfo
    {
        public int MapId;
        public string MapName;
        public string ScenePath;
        public string Description;
        public Color ThemeColor;
        public Sprite PreviewImage;
    }

    public static class MapDatabase
    {
        public static readonly List<MapInfo> Maps = new()
        {
            new MapInfo
            {
                MapId = 0,
                MapName = "Map 1: Cơ Sở Thí Nghiệm & Sơ Tán (Phuc03)",
                ScenePath = "Assets/Scenes/Phuc/Phuc03/Map_bio_1_V3.unity",
                Description = "Bản Trieu V3 mới nhất trên máy Phuc: minimap, task, NV8, vaccine lab.",
                ThemeColor = new Color(0.15f, 0.4f, 0.7f, 1f)
            },
            new MapInfo
            {
                MapId = 1,
                MapName = "Map 2: Viện Nghiên Cứu (Bio-Research)",
                ScenePath = "Assets/Scenes/Dat 1/V3/Map_bio_1_V2.unity",
                Description = "Khu nghiên cứu công nghệ sinh học và trạm điều phối lưới điện.",
                ThemeColor = new Color(0.7f, 0.2f, 0.2f, 1f)
            }
        };

        public static MapInfo GetMap(int id)
        {
            if (id >= 0 && id < Maps.Count)
                return Maps[id];
            return Maps[0];
        }
    }
}
