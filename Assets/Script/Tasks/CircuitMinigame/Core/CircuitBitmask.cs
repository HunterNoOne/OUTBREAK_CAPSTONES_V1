using System.Runtime.CompilerServices;

namespace Outbreak.CircuitMinigame
{
    public static class CircuitBitmask
    {
        public const byte PORT_NONE  = 0x00;
        public const byte PORT_UP    = 0x01;
        public const byte PORT_RIGHT = 0x02;
        public const byte PORT_DOWN  = 0x04;
        public const byte PORT_LEFT  = 0x08;
        public const byte PORT_ALL   = 0x0F;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static byte RotateCW(byte ports)
        {
            return (byte)(((ports << 1) & 0x0E) | ((ports >> 3) & 0x01));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static byte RotateCCW(byte ports)
        {
            return (byte)(((ports >> 1) & 0x07) | ((ports << 3) & 0x08));
        }

        public static byte RotateSteps(byte ports, int steps)
        {
            int turns = ((steps % 4) + 4) % 4;
            return turns switch
            {
                1 => RotateCW(ports),
                2 => RotateCW(RotateCW(ports)),
                3 => RotateCCW(ports),
                _ => ports
            };
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int Opposite(int dir)
        {
            return (dir + 2) & 3;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool HasPort(byte ports, int dir)
        {
            return (ports & (1 << dir)) != 0;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int RowDelta(int dir)
        {
            return dir switch
            {
                0 => -1,
                2 => 1,
                _ => 0
            };
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int ColDelta(int dir)
        {
            return dir switch
            {
                1 => 1,
                3 => -1,
                _ => 0
            };
        }

        public static byte GetDefaultBasePorts(CellType type)
        {
            return type switch
            {
                CellType.Straight => (byte)(PORT_UP | PORT_DOWN),
                CellType.Corner => (byte)(PORT_UP | PORT_RIGHT),
                CellType.TJunction => (byte)(PORT_UP | PORT_RIGHT | PORT_DOWN),
                CellType.Cross => PORT_ALL,
                CellType.Source => PORT_RIGHT,
                CellType.Target => PORT_LEFT,
                CellType.VoltageModifier => (byte)(PORT_UP | PORT_DOWN),
                _ => PORT_NONE
            };
        }
    }
}
