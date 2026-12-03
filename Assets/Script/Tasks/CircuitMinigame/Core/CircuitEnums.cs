namespace Outbreak.CircuitMinigame
{
    public enum CircuitDirection : byte
    {
        Up = 0,
        Right = 1,
        Down = 2,
        Left = 3
    }

    public enum CellType : byte
    {
        Empty = 0,
        Source = 1,
        Target = 2,
        Straight = 3,
        Corner = 4,
        TJunction = 5,
        Cross = 6,
        VoltageModifier = 7
    }

    public enum CircuitState : byte
    {
        Disconnected = 0,
        ConnectedWrongVoltage = 1,
        Overloaded = 2,
        Completed = 3
    }
}
