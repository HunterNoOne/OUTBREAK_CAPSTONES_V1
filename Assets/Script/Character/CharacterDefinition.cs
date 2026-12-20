using System;
using Fusion;
using UnityEngine;

namespace OUTBREAK.Character
{
    [Serializable]
    public class CharacterDefinition
    {
        public string characterId = "kane";
        public string displayName = "KANE";
        [TextArea(2, 4)]
        public string description = "Đặc nhiệm mặc định của đội phản ứng nhanh.";
        public int price = 0;
        public bool unlockedByDefault = true;
        public string prefabKey = "Player_V2";
        public string thumbnailUrl = string.Empty;
        public Sprite thumbnail;
        public NetworkPrefabRef matchPrefab;
        public GameObject lobbyVisualPrefab;
    }
}
