using System;
using System.Collections.Generic;

namespace Outbreak.CircuitMinigame
{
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

    public static class CircuitConnectivitySolver
    {
        public const int DEFAULT_MAX_SAFE_VOLTAGE = 50;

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

            visited[sourceIndex] = true;
            isPowered[sourceIndex] = true;
            queue.Enqueue(sourceIndex);

            int rows = grid.Rows;
            int cols = grid.Cols;

            while (queue.Count > 0)
            {
                int curr = queue.Dequeue();
                byte currPorts = grid.GetEffectivePorts(curr);
                int r = curr / cols;
                int c = curr % cols;

                for (int dir = 0; dir < 4; dir++)
                {
                    if (!CircuitBitmask.HasPort(currPorts, dir)) continue;

                    int nr = r + CircuitBitmask.RowDelta(dir);
                    int nc = c + CircuitBitmask.ColDelta(dir);

                    if (nr < 0 || nr >= rows || nc < 0 || nc >= cols) continue;

                    int neighbor = nr * cols + nc;

                    if (visited[neighbor]) continue;

                    int oppDir = CircuitBitmask.Opposite(dir);
                    byte neighborPorts = grid.GetEffectivePorts(neighbor);
                    if (!CircuitBitmask.HasPort(neighborPorts, oppDir)) continue;

                    visited[neighbor] = true;
                    isPowered[neighbor] = true;
                    parent[neighbor] = curr;
                    queue.Enqueue(neighbor);
                }
            }

            if (!visited[targetIndex])
            {
                return new CircuitEvaluationResult(CircuitState.Disconnected, 0, Array.Empty<int>(), isPowered);
            }

            int trace = targetIndex;
            while (trace != -1)
            {
                activePath.Add(trace);
                trace = parent[trace];
            }
            activePath.Reverse();

            int finalVoltage = sourceVoltage;
            for (int i = 0; i < activePath.Count; i++)
            {
                int cellIdx = activePath[i];
                if (grid.GetCellType(cellIdx) == CellType.VoltageModifier)
                {
                    finalVoltage += grid.GetModifierDelta(cellIdx);
                }
            }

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
