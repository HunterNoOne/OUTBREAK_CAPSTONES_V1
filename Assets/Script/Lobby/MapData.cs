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
                MapName = "Map 1: Cơ Sở Y Tế (Medical Facility)",
                ScenePath = "Assets/Scenes/Map1_MedicalFacility.unity",
                Description = "Cơ sở cách ly khẩn cấp với các phòng thí nghiệm, phòng bệnh và máy chủ.",
                ThemeColor = new Color(0.15f, 0.4f, 0.7f, 1f)
            },
            new MapInfo
            {
                MapId = 1,
                MapName = "Map 2: Viện Nghiên Cứu (Bio-Research)",
                ScenePath = "Assets/Scenes/Map2_BioResearch.unity",
                Description = "Khu nghiên cứu công nghệ sinh học và trạm điều phối lưới điện.",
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
