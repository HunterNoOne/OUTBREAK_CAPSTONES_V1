using UnityEngine;

namespace Outbreak.Character
{
    /// <summary>
    /// Contract for components that resolve and bind an active character rig Animator.
    /// </summary>
    public interface IAnimatorResolver
    {
        Animator Animator { get; }
        void Bind(Animator targetAnimator);
    }
}
