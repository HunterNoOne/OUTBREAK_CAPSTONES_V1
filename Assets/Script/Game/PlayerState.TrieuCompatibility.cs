namespace OUTBREAK.Game
{
    public partial class PlayerState
    {
        public bool IsNetworkReady => Object != null && Object.IsValid;
    }
}
