using System;
using System.Collections.Generic;

namespace Outbreak.CircuitMinigame
{
    /// <summary>
    /// Quản lý ma trận lưới ô 2D của bàn mạch điện.
    /// Tích hợp sẵn bộ đệm tái sử dụng (Preallocated Buffers) để đảm bảo thuật toán BFS đạt Zero-GC.
    /// </summary>
    public class CircuitGrid
    {
        public int Rows { get; }
        public int Cols { get; }
        public int TotalCells => Rows * Cols;

        private readonly CircuitCellData[] _cells;

        // Bộ đệm tái sử dụng dùng trong quá trình duyệt mạch BFS (Zero GC Allocation)
        public bool[] VisitedBuffer { get; }
        public int[] ParentBuffer { get; }
        public bool[] PoweredBuffer { get; }
        public Queue<int> QueueBuffer { get; }
        public List<int> PathBuffer { get; }

        public CircuitGrid(int rows, int cols)
        {
            if (rows <= 0 || cols <= 0)
                throw new ArgumentException("Kích thước lưới phải lớn hơn 0.");

            Rows = rows;
            Cols = cols;

            int total = rows * cols;
            _cells = new CircuitCellData[total];

            VisitedBuffer = new bool[total];
            ParentBuffer = new int[total];
            PoweredBuffer = new bool[total];
            QueueBuffer = new Queue<int>(total);
            PathBuffer = new List<int>(total);

            // Mặc định khởi tạo các ô là Empty
            for (int i = 0; i < total; i++)
            {
                _cells[i] = CircuitCellData.CreateEmpty();
            }
        }

        public int GetIndex(int r, int c) => r * Cols + c;

        public void GetCoord(int index, out int r, out int c)
        {
            r = index / Cols;
            c = index % Cols;
        }

        public bool IsValidCoord(int r, int c)
        {
            return r >= 0 && r < Rows && c >= 0 && c < Cols;
        }

        public bool IsValidIndex(int index)
        {
            return index >= 0 && index < TotalCells;
        }

        public CircuitCellData GetCell(int index)
        {
            if (!IsValidIndex(index)) throw new IndexOutOfRangeException($"Index ô {index} nằm ngoài phạm vi lưới.");
            return _cells[index];
        }

        public CircuitCellData GetCell(int r, int c) => GetCell(GetIndex(r, c));

        public void SetCell(int index, CircuitCellData data)
        {
            if (!IsValidIndex(index)) throw new IndexOutOfRangeException($"Index ô {index} nằm ngoài phạm vi lưới.");
            _cells[index] = data;
        }

        public void SetCell(int r, int c, CircuitCellData data) => SetCell(GetIndex(r, c), data);

        public byte GetEffectivePorts(int index)
        {
            if (!IsValidIndex(index)) return CircuitBitmask.PORT_NONE;
            return _cells[index].EffectivePorts;
        }

        public CellType GetCellType(int index)
        {
            if (!IsValidIndex(index)) return CellType.Empty;
            return _cells[index].Type;
        }

        public int GetModifierDelta(int index)
        {
            if (!IsValidIndex(index)) return 0;
            return _cells[index].VoltageDelta;
        }

        /// <summary>
        /// Xoay ô theo chiều kim đồng hồ 90 độ (nếu ô cho phép xoay).
        /// Trả về true nếu xoay thành công.
        /// </summary>
        public bool RotateCellCW(int index)
        {
            if (!IsValidIndex(index)) return false;
            if (!_cells[index].IsRotatable) return false;

            _cells[index].RotationSteps = (_cells[index].RotationSteps + 1) & 3;
            return true;
        }

        /// <summary>
        /// Xoay ô ngược chiều kim đồng hồ 90 độ (nếu ô cho phép xoay).
        /// </summary>
        public bool RotateCellCCW(int index)
        {
            if (!IsValidIndex(index)) return false;
            if (!_cells[index].IsRotatable) return false;

            _cells[index].RotationSteps = (_cells[index].RotationSteps + 3) & 3;
            return true;
        }

        /// <summary>
        /// Đặt trực tiếp số bước xoay (0..3).
        /// </summary>
        public void SetCellRotation(int index, int steps)
        {
            if (!IsValidIndex(index)) return;
            if (!_cells[index].IsRotatable) return;

            _cells[index].RotationSteps = ((steps % 4) + 4) % 4;
        }

        /// <summary>
        /// Sao chép toàn bộ trạng thái ô sang một lưới đích có cùng kích thước.
        /// </summary>
        public void CopyStateTo(CircuitGrid destination)
        {
            if (destination == null) throw new ArgumentNullException(nameof(destination));
            if (destination.Rows != Rows || destination.Cols != Cols)
                throw new ArgumentException("Kích thước lưới đích không khớp.");

            Array.Copy(_cells, destination._cells, TotalCells);
        }
    }
}
