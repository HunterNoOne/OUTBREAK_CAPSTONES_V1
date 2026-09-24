using OUTBREAK.Game;
using UnityEngine;

[CreateAssetMenu(menuName = "OUTBREAK/Status Effect Presentation")]
public sealed class StatusEffectCatalog : ScriptableObject
{
    [System.Serializable]
    public class Entry
    {
        public TemporaryStatusEffect effect;
        public string label;
        public Color color = Color.white;
        public Sprite[] levels;
        public Sprite Icon(int level) => levels != null && levels.Length > 0 ? levels[Mathf.Clamp(level - 1, 0, levels.Length - 1)] : null;
    }
    public Entry[] entries;
    public Entry Find(TemporaryStatusEffect effect)
    {
        if (entries != null) foreach (Entry entry in entries) if (entry.effect == effect) return entry;
        return null;
    }
    public static Color Accent(TemporaryStatusEffect effect) => effect switch
    {
        TemporaryStatusEffect.Fever => new Color(1f, 0.36f, 0.12f),
        TemporaryStatusEffect.Paralysis => new Color(0.45f, 0.6f, 1f),
        TemporaryStatusEffect.Incubation => new Color(0.5f, 0.9f, 0.25f),
        TemporaryStatusEffect.Exhaustion => new Color(0.85f, 0.65f, 0.3f),
        _ => new Color(1f, 0.25f, 0.15f)
    };
}
