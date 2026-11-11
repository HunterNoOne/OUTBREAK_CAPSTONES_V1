using UnityEngine;

namespace OUTBREAK.UI
{
    [CreateAssetMenu(menuName = "OUTBREAK/Minimap Map Config", fileName = "MinimapMapConfig")]
    public sealed class MinimapMapConfig : ScriptableObject
    {
        public Sprite mapSprite;
        public Vector2 worldMin = new Vector2(-30f, -35f);
        public Vector2 worldMax = new Vector2(30f, 35f);
    }
}
