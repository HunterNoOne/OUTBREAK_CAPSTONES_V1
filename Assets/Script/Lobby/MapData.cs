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
                MapName = "Map 1: Cơ Sở Thí Nghiệm & Sơ Tán (Dat 1 V3)",
                ScenePath = "Assets/Scenes/Trieu/V3/Map_bio_1_V3.unity",
                Description = "Bản hợp nhất hoàn thiện nhất: Trạm pha chế Blender NV8, Vaccine Syringe, 2 Bãi đáp Trực thăng Helipad Alpha/Beta & Hệ thống Sơ tán Act 4.",
                ThemeColor = new Color(0.15f, 0.4f, 0.7f, 1f)
            },
            new MapInfo
            {
                MapId = 1,
                MapName = "Map 2: Cơ Sở Y Tế (Trieu V3)",
                ScenePath = "Assets/Scenes/Trieu/V3/Map_bio_1_V3.unity",
                Description = "Cơ sở cách ly khẩn cấp với các phòng thí nghiệm, phòng bệnh và máy chủ.",
                ThemeColor = new Color(0.2f, 0.45f, 0.65f, 1f)
            },
            new MapInfo
            {
                MapId = 2,
                MapName = "Map 3: Viện Nghiên Cứu (Dat)",
                ScenePath = "Assets/Scenes/Dat 1/V3/Map_bio_1_V3.unity",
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
