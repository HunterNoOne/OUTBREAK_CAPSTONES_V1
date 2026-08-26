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
                MapName = "Map 1: Khu Vực Thử Nghiệm (Outbreak Core)",
                ScenePath = "Assets/Scenes/Trieu/GameScene.unity",
                Description = "Khu vực rộng lớn với các điểm tập kết DCA, Infected và Survivor.",
                ThemeColor = new Color(0.15f, 0.4f, 0.7f, 1f)
            },
            new MapInfo
            {
                MapId = 1,
                MapName = "Map 2: Trạm Nghiên Cứu (Research Facility)",
                ScenePath = "Assets/Scenes/Trieu/GameScene.unity", // Point to GameScene for now or customizable
                Description = "Phòng thí nghiệm ngầm với các hành lang hẹp và nhiều khúc cua.",
                ThemeColor = new Color(0.7f, 0.2f, 0.2f, 1f)
            },
            new MapInfo
            {
                MapId = 2,
                MapName = "Map 3: Khu Rừng Đêm (Dark Forest)",
                ScenePath = "Assets/Scenes/Trieu/GameScene.unity", // Point to GameScene for now or customizable
                Description = "Khu vực ngoài trời âm u, tầm nhìn hạn chế trong bóng đêm.",
                ThemeColor = new Color(0.2f, 0.5f, 0.2f, 1f)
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
