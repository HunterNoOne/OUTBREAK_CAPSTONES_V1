using UnityEngine;

namespace Outbreak.Inventory.Effects
{
    public abstract class ItemEffect : ScriptableObject
    {
        public abstract bool ApplyEffect(GameObject user);

        public virtual void RemoveEffect(GameObject user)
        {
        }
    }
}
