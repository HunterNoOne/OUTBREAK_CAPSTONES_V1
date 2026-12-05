namespace Outbreak.Interaction
{
    public interface ILocalClientInteractable : IInteractable
    {
        void OnLocalInteract(PlayerController player);
    }
}
