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
                MapName = "Map 1: Research Lab & Evacuation (Dat 1 V3)",
                ScenePath = "Assets/Scenes/Trieu/V3/Map_bio_1_V4.unity",
                Description = "Complete merged build: Blender NV8 Mixing Station, Vaccine Syringe, 2 Helipads (Alpha/Beta) & Act 4 Evacuation System.",
                ThemeColor = new Color(0.15f, 0.4f, 0.7f, 1f)
            },
            new MapInfo
            {
                MapId = 1,
                MapName = "Map 2: Forest",
                ScenePath = "Assets/Scenes/Khoa/Map_Forest.unity",
                Description = "Emergency quarantine zone in the forest.",
                ThemeColor = new Color(0.2f, 0.45f, 0.65f, 1f)
            },
            new MapInfo
            {
                MapId = 2,
                MapName = "Map 3: Research Institute (Dat)",
                ScenePath = "Assets/Scenes/Dat 1/V3/Map_bio_1_V3.unity",
                Description = "Biotech research facility and power grid control station.",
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
