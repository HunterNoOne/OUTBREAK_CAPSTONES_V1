using System;
using System.Collections.Generic;

namespace Outbreak.CircuitMinigame
{
    /// <summary>
    /// Kết quả đánh giá trạng thái mạng điện tại một thời điểm.
    /// </summary>
    public readonly struct CircuitEvaluationResult
    {
        public CircuitState State { get; }
        public int CurrentVoltage { get; }
        public IReadOnlyList<int> ActivePath { get; }
        public IReadOnlyList<bool> PoweredCells { get; }

        public bool IsSuccess => State == CircuitState.Completed;
        public bool IsConnected => State == CircuitState.Completed || State == CircuitState.ConnectedWrongVoltage || State == CircuitState.Overloaded;

        public CircuitEvaluationResult(CircuitState state, int currentVoltage, IReadOnlyList<int> activePath, IReadOnlyList<bool> poweredCells)
        {
            State = state;
            CurrentVoltage = currentVoltage;
            ActivePath = activePath ?? Array.Empty<int>();
            PoweredCells = poweredCells ?? Array.Empty<bool>();
        }
    }

    /// <summary>
    /// Bộ giải thuật toán đồ thị BFS kiểm tra tính thông mạch và tính toán điện thế.
    /// Thuật toán được thiết kế hoàn toàn không cấp phát heap trong quá trình chạy (Zero-GC).
    /// </summary>
    public static class CircuitConnectivitySolver
    {
        public const int DEFAULT_MAX_SAFE_VOLTAGE = 50;

        /// <summary>
        /// Duyệt BFS từ ô Source, xác định các ô được cấp điện, trích xuất Tuyến Chính (ActivePath) tới Target và tính điện thế.
        /// </summary>
        public static CircuitEvaluationResult EvaluateCircuit(
            CircuitGrid grid,
            int sourceIndex,
            int targetIndex,
            int sourceVoltage,
            int targetVoltage,
            int maxSafeVoltage = DEFAULT_MAX_SAFE_VOLTAGE)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));

            int total = grid.TotalCells;
            if (!grid.IsValidIndex(sourceIndex) || !grid.IsValidIndex(targetIndex))
            {
                return new CircuitEvaluationResult(CircuitState.Disconnected, 0, null, null);
            }

            // Tái sử dụng các bộ đệm đã cấp phát sẵn trong Grid (Zero GC)
            bool[] visited = grid.VisitedBuffer;
            int[] parent = grid.ParentBuffer;
            bool[] isPowered = grid.PoweredBuffer;
            Queue<int> queue = grid.QueueBuffer;
            List<int> activePath = grid.PathBuffer;

            Array.Clear(visited, 0, total);
            Array.Clear(isPowered, 0, total);
            for (int i = 0; i < total; i++) parent[i] = -1;
            queue.Clear();
            activePath.Clear();

            // 1. Khởi động từ Source
            visited[sourceIndex] = true;
            isPowered[sourceIndex] = true;
            queue.Enqueue(sourceIndex);

            int rows = grid.Rows;
            int cols = grid.Cols;

            // 2. Lan truyền BFS qua các cổng đối ứng hai chiều
            while (queue.Count > 0)
            {
                int curr = queue.Dequeue();
                byte currPorts = grid.GetEffectivePorts(curr);
                int r = curr / cols;
                int c = curr % cols;

                for (int dir = 0; dir < 4; dir++)
                {
                    // Ô hiện tại không mở cổng ở hướng này -> bỏ qua
                    if (!CircuitBitmask.HasPort(currPorts, dir)) continue;

                    int nr = r + CircuitBitmask.RowDelta(dir);
                    int nc = c + CircuitBitmask.ColDelta(dir);

                    // Kiểm tra biên của lưới
                    if (nr < 0 || nr >= rows || nc < 0 || nc >= cols) continue;

                    int neighbor = nr * cols + nc;

                    // Nếu đã thăm trước đó (tránh chu trình lặp vô hạn) -> bỏ qua
                    if (visited[neighbor]) continue;

                    // Kiểm tra ô hàng xóm có cổng mở quay ngược lại ô hiện tại không
                    int oppDir = CircuitBitmask.Opposite(dir);
                    byte neighborPorts = grid.GetEffectivePorts(neighbor);
                    if (!CircuitBitmask.HasPort(neighborPorts, oppDir)) continue;

                    // Kết nối 2 chiều thành công: Đánh dấu đã thăm, lưu parent và đưa vào hàng đợi
                    visited[neighbor] = true;
                    isPowered[neighbor] = true;
                    parent[neighbor] = curr;
                    queue.Enqueue(neighbor);
                }
            }

            // 3. Kiểm tra xem dòng điện có chạm tới Target hay không
            if (!visited[targetIndex])
            {
                return new CircuitEvaluationResult(CircuitState.Disconnected, 0, Array.Empty<int>(), isPowered);
            }

            // 4. Lần ngược từ Target về Source qua parent[] để trích xuất Tuyến Chính (Active Path)
            int trace = targetIndex;
            while (trace != -1)
            {
                activePath.Add(trace);
                trace = parent[trace];
            }
            activePath.Reverse(); // Đưa về thứ tự xuôi: Source -> ... -> Target

            // 5. Tính toán điện thế dọc theo Tuyến Chính
            int finalVoltage = sourceVoltage;
            for (int i = 0; i < activePath.Count; i++)
            {
                int cellIdx = activePath[i];
                if (grid.GetCellType(cellIdx) == CellType.VoltageModifier)
                {
                    finalVoltage += grid.GetModifierDelta(cellIdx);
                }
            }

            // 6. Đánh giá trạng thái hoàn thành
            CircuitState state;
            if (finalVoltage > maxSafeVoltage)
            {
                state = CircuitState.Overloaded;
            }
            else if (finalVoltage == targetVoltage)
            {
                state = CircuitState.Completed;
            }
            else
            {
                state = CircuitState.ConnectedWrongVoltage;
            }

            return new CircuitEvaluationResult(state, finalVoltage, activePath, isPowered);
        }
    }
}
