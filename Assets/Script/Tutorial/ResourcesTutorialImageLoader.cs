using System.Collections.Generic;
using UnityEngine;

namespace Outbreak.Tutorial
{
    /// <summary>
    /// DIP abstraction for loading tutorial slide sprites.
    /// </summary>
    public interface ITutorialImageLoader
    {
        Sprite Load(string imageResourceName);
    }

    /// <summary>
    /// Bulletproof Resources loader (SRP): tries Sprite first, then Texture2D -> Sprite.Create fallback.
    /// Caches created sprites so there is zero repeated allocation.
    /// </summary>
    public sealed class ResourcesTutorialImageLoader : ITutorialImageLoader
    {
        private const string Folder = "Tutorial/Images/";
        private readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>();

        public Sprite Load(string imageResourceName)
        {
            if (string.IsNullOrEmpty(imageResourceName)) return null;
            if (_cache.TryGetValue(imageResourceName, out var cached) && cached != null)
                return cached;

            string path = Folder + imageResourceName;
            Sprite sprite = Resources.Load<Sprite>(path);

            if (sprite == null)
            {
                Texture2D tex = Resources.Load<Texture2D>(path);
                if (tex != null)
                {
                    sprite = Sprite.Create(
                        tex,
                        new Rect(0, 0, tex.width, tex.height),
                        new Vector2(0.5f, 0.5f),
                        100f);
                }
            }

            if (sprite != null)
                _cache[imageResourceName] = sprite;
            else
                Debug.LogWarning($"[ResourcesTutorialImageLoader] Missing image at Resources/{path}");

            return sprite;
        }
    }
}
