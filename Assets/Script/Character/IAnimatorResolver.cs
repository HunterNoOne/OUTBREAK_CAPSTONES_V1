using UnityEngine;

namespace Outbreak.Character
{
    public interface IAnimatorResolver
    {
        Animator Animator { get; }
        void Bind(Animator targetAnimator);
    }
}
