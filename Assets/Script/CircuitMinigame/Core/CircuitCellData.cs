using System;

namespace Outbreak.CircuitMinigame
{
    /// <summary>
    /// Cấu trúc dữ liệu gọn nhẹ đại diện cho một ô trong bàn mạch điện.
    /// Thiết kế struct để tối ưu bộ nhớ heap và tăng tốc độ xử lý cache CPU.
    /// </summary>
    [Serializable]
    public struct CircuitCellData : IEquatable<CircuitCellData>
    {
        public CellType Type;
        public byte BasePorts;
        public int RotationSteps; // 0, 1, 2, 3 (mỗi bước = 90 độ CW)
        public bool IsRotatable;
        public int VoltageDelta;  // Giá trị biến thiên điện áp (+/- V) đối với VoltageModifier

        /// <summary>
        /// Cổng kết nối thực tế sau khi áp dụng góc xoay hiện tại.
        /// </summary>
        public readonly byte EffectivePorts => CircuitBitmask.RotateSteps(BasePorts, RotationSteps);

        public CircuitCellData(CellType type, byte basePorts, int rotationSteps = 0, bool isRotatable = true, int voltageDelta = 0)
        {
            Type = type;
            BasePorts = basePorts;
            RotationSteps = ((rotationSteps % 4) + 4) % 4;
            IsRotatable = isRotatable;
            VoltageDelta = voltageDelta;
        }

        public static CircuitCellData Create(CellType type, int rotation = 0, int delta = 0, bool rotatable = true, byte customPorts = 0)
        {
            byte ports = customPorts != 0 ? customPorts : CircuitBitmask.GetDefaultBasePorts(type);
            return new CircuitCellData(type, ports, rotation, rotatable, delta);
        }

        public static CircuitCellData CreateSource(byte portDirection = CircuitBitmask.PORT_RIGHT)
        {
            return new CircuitCellData(CellType.Source, portDirection, 0, isRotatable: false, voltageDelta: 0);
        }

        public static CircuitCellData CreateTarget(byte portDirection = CircuitBitmask.PORT_LEFT)
        {
            return new CircuitCellData(CellType.Target, portDirection, 0, isRotatable: false, voltageDelta: 0);
        }

        public static CircuitCellData CreateModifier(int delta, int rotation = 0, bool isCorner = false)
        {
            byte ports = isCorner ? (byte)(CircuitBitmask.PORT_UP | CircuitBitmask.PORT_RIGHT) : (byte)(CircuitBitmask.PORT_UP | CircuitBitmask.PORT_DOWN);
            return new CircuitCellData(CellType.VoltageModifier, ports, rotation, isRotatable: true, voltageDelta: delta);
        }

        public static CircuitCellData CreateEmpty()
        {
            return new CircuitCellData(CellType.Empty, CircuitBitmask.PORT_NONE, 0, isRotatable: false, voltageDelta: 0);
        }

        public bool Equals(CircuitCellData other)
        {
            return Type == other.Type &&
                   BasePorts == other.BasePorts &&
                   RotationSteps == other.RotationSteps &&
                   IsRotatable == other.IsRotatable &&
                   VoltageDelta == other.VoltageDelta;
        }

        public override bool Equals(object obj) => obj is CircuitCellData other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = (int)Type;
                hash = (hash * 397) ^ BasePorts.GetHashCode();
                hash = (hash * 397) ^ RotationSteps;
                hash = (hash * 397) ^ IsRotatable.GetHashCode();
                hash = (hash * 397) ^ VoltageDelta;
                return hash;
            }
        }

        public static bool operator ==(CircuitCellData left, CircuitCellData right) => left.Equals(right);
        public static bool operator !=(CircuitCellData left, CircuitCellData right) => !left.Equals(right);
    }
}
