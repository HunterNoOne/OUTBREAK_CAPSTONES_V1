using OUTBREAK.Game;

namespace Outbreak.Interaction
{
    public interface ITransformerBioLeakInteractable
    {
        bool IsBioLeaking { get; }
        bool CanInfectedBioLeak(PlayerController player);
        void SabotageBioLeak(PlayerState state);
        bool CanSurvivorRepairLeak(PlayerController player);
        void CompleteRepairBioLeak(PlayerState state);
    }
}
