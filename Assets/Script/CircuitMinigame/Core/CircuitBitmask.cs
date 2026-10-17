using System.Runtime.CompilerServices;

namespace Outbreak.CircuitMinigame
{
    /// <summary>
    /// Các tiện ích thao tác bitmask cổng kết nối của ô mạch điện.
    /// Bit 0: Up (0x01)
    /// Bit 1: Right (0x02)
    /// Bit 2: Down (0x04)
    /// Bit 3: Left (0x08)
    /// </summary>
    public static class CircuitBitmask
    {
        public const byte PORT_NONE  = 0x00;
        public const byte PORT_UP    = 0x01; // 1 << 0
        public const byte PORT_RIGHT = 0x02; // 1 << 1
        public const byte PORT_DOWN  = 0x04; // 1 << 2
        public const byte PORT_LEFT  = 0x08; // 1 << 3
        public const byte PORT_ALL   = 0x0F;

        /// <summary>
        /// Xoay bitmask cổng 90 độ theo chiều kim đồng hồ (CW):
        /// Up (bit 0) -> Right (bit 1) -> Down (bit 2) -> Left (bit 3) -> Up (bit 0)
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static byte RotateCW(byte ports)
        {
            return (byte)(((ports << 1) & 0x0E) | ((ports >> 3) & 0x01));
        }

        /// <summary>
        /// Xoay bitmask cổng 90 độ ngược chiều kim đồng hồ (CCW):
        /// Up (bit 0) -> Left (bit 3) -> Down (bit 2) -> Right (bit 1) -> Up (bit 0)
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static byte RotateCCW(byte ports)
        {
            return (byte)(((ports >> 1) & 0x07) | ((ports << 3) & 0x08));
        }

        /// <summary>
        /// Xoay bitmask cổng theo số bước xoay (mỗi bước = 90 độ CW).
        /// </summary>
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

        /// <summary>
        /// Hướng đối diện (Opposite): Up <-> Down, Right <-> Left.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int Opposite(int dir)
        {
            return (dir + 2) & 3;
        }

        /// <summary>
        /// Kiểm tra bitmask có mở cổng ở hướng chỉ định hay không.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool HasPort(byte ports, int dir)
        {
            return (ports & (1 << dir)) != 0;
        }

        /// <summary>
        /// Độ lệch chỉ số Hàng khi đi theo hướng chỉ định.
        /// Up: -1, Down: +1, Right/Left: 0.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int RowDelta(int dir)
        {
            return dir switch
            {
                0 => -1, // Up
                2 => 1,  // Down
                _ => 0
            };
        }

        /// <summary>
        /// Độ lệch chỉ số Cột khi đi theo hướng chỉ định.
        /// Right: +1, Left: -1, Up/Down: 0.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int ColDelta(int dir)
        {
            return dir switch
            {
                1 => 1,  // Right
                3 => -1, // Left
                _ => 0
            };
        }

        /// <summary>
        /// Cổng mặc định ban đầu tương ứng với từng loại ô.
        /// </summary>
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
