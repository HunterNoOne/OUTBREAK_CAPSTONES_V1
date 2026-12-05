using Outbreak.Character;
using UnityEngine;

namespace Outbreak.Infected
{
    public sealed class InfectedAnimatorResolver : MonoBehaviour, IAnimatorResolver
    {
        [SerializeField] private Animator animator;

        public Animator Animator => animator;

        public void Bind(Animator targetAnimator)
        {
            animator = targetAnimator;
        }

        public static Animator Find(GameObject root, bool includeInactive = false)
        {
            if (root == null)
                return null;

            InfectedAnimatorResolver resolver = root.GetComponent<InfectedAnimatorResolver>();
            if (resolver != null && resolver.animator != null)
                return resolver.animator;

            return root.GetComponentInChildren<Animator>(includeInactive);
        }
    }
}
