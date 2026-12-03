namespace Outbreak.Interaction
{
    public enum InteractType
    {
        Instant,
        Hold
    }

    public interface IInteractable
    {
        InteractType InteractionType { get; }
        float HoldDuration { get; }
        string GetInteractionPrompt(PlayerController player);
        bool CanInteract(PlayerController player);
        void OnInteract(PlayerController player);
        void OnHoldProgress(PlayerController player, float progress);
        void OnCancelInteract(PlayerController player);
    }
}
