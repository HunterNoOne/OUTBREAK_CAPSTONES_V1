using System;

namespace Outbreak.Game.Items
{
    [Serializable]
    public class ItemSpawnConfig
    {
        public string itemID;
        public int maxCount;
        public float spawnRate;
    }

    [Serializable]
    public class SpawnConfigResponse
    {
        public ItemSpawnConfig[] items;
    }
}
