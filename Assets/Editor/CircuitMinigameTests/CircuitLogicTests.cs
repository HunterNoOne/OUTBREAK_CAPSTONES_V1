using System;
using System.Collections.Generic;
using NUnit.Framework;
using Outbreak.CircuitMinigame;

namespace OUTBREAK.Editor.Tests
{
    [TestFixture]
    public sealed class CircuitLogicTests
    {
        [Test]
        public void Bitmask_RotateCW_RotatesCorrectly()
        {
            // Up (0x01) -> Right (0x02) -> Down (0x04) -> Left (0x08) -> Up (0x01)
            byte p = CircuitBitmask.PORT_UP;
            p = CircuitBitmask.RotateCW(p);
            Assert.AreEqual(CircuitBitmask.PORT_RIGHT, p);

            p = CircuitBitmask.RotateCW(p);
            Assert.AreEqual(CircuitBitmask.PORT_DOWN, p);

            p = CircuitBitmask.RotateCW(p);
            Assert.AreEqual(CircuitBitmask.PORT_LEFT, p);

            p = CircuitBitmask.RotateCW(p);
            Assert.AreEqual(CircuitBitmask.PORT_UP, p);
        }

        [Test]
        public void Bitmask_RotateCCW_RotatesCorrectly()
        {
            // Up (0x01) -> Left (0x08) -> Down (0x04) -> Right (0x02) -> Up (0x01)
            byte p = CircuitBitmask.PORT_UP;
            p = CircuitBitmask.RotateCCW(p);
            Assert.AreEqual(CircuitBitmask.PORT_LEFT, p);

            p = CircuitBitmask.RotateCCW(p);
            Assert.AreEqual(CircuitBitmask.PORT_DOWN, p);

            p = CircuitBitmask.RotateCCW(p);
            Assert.AreEqual(CircuitBitmask.PORT_RIGHT, p);

            p = CircuitBitmask.RotateCCW(p);
            Assert.AreEqual(CircuitBitmask.PORT_UP, p);
        }

        [Test]
        public void Bitmask_Opposite_ReturnsReciprocalDirection()
        {
            Assert.AreEqual((int)CircuitDirection.Down, CircuitBitmask.Opposite((int)CircuitDirection.Up));
            Assert.AreEqual((int)CircuitDirection.Up, CircuitBitmask.Opposite((int)CircuitDirection.Down));
            Assert.AreEqual((int)CircuitDirection.Left, CircuitBitmask.Opposite((int)CircuitDirection.Right));
            Assert.AreEqual((int)CircuitDirection.Right, CircuitBitmask.Opposite((int)CircuitDirection.Left));
        }

        [Test]
        public void StraightCell_180DegreeSymmetry_RetainsSameConnections()
        {
            // Straight ban đầu mở Up + Down
            var cell = CircuitCellData.Create(CellType.Straight);
            byte initialPorts = cell.EffectivePorts;
            Assert.AreEqual((byte)(CircuitBitmask.PORT_UP | CircuitBitmask.PORT_DOWN), initialPorts);

            // Xoay 1 lần: Left + Right
            cell.RotationSteps = 1;
            Assert.AreEqual((byte)(CircuitBitmask.PORT_RIGHT | CircuitBitmask.PORT_LEFT), cell.EffectivePorts);

            // Xoay 2 lần (180 độ): Lại là Up + Down (đối xứng 180 độ)
            cell.RotationSteps = 2;
            Assert.AreEqual(initialPorts, cell.EffectivePorts);
        }

        [Test]
        public void CornerCell_RotatesThroughAllFourQuadrants()
        {
            // Corner ban đầu: Up + Right
            var cell = CircuitCellData.Create(CellType.Corner);
            Assert.AreEqual((byte)(CircuitBitmask.PORT_UP | CircuitBitmask.PORT_RIGHT), cell.EffectivePorts);

            // Step 1: Right + Down
            cell.RotationSteps = 1;
            Assert.AreEqual((byte)(CircuitBitmask.PORT_RIGHT | CircuitBitmask.PORT_DOWN), cell.EffectivePorts);

            // Step 2: Down + Left
            cell.RotationSteps = 2;
            Assert.AreEqual((byte)(CircuitBitmask.PORT_DOWN | CircuitBitmask.PORT_LEFT), cell.EffectivePorts);

            // Step 3: Left + Up
            cell.RotationSteps = 3;
            Assert.AreEqual((byte)(CircuitBitmask.PORT_LEFT | CircuitBitmask.PORT_UP), cell.EffectivePorts);
        }

        [Test]
        public void ReciprocalConnection_OnlyConnectsWhenBothPortsMatch()
        {
            // Lưới 1x2: Ô 0 và Ô 1
            var grid = new CircuitGrid(1, 2);

            // Ô 0: Source mở cổng Right (hướng 1)
            grid.SetCell(0, CircuitCellData.CreateSource(CircuitBitmask.PORT_RIGHT));

            // Ô 1: Straight dọc mở Up + Down (không có cổng Left để đón)
            grid.SetCell(1, CircuitCellData.Create(CellType.Straight, rotation: 0)); // Up|Down

            var result = CircuitConnectivitySolver.EvaluateCircuit(grid, 0, 1, 10, 10);
            Assert.AreEqual(CircuitState.Disconnected, result.State);
            Assert.IsFalse(result.PoweredCells[1]);

            // Bây giờ xoay Ô 1 sang ngang (mở Left + Right)
            grid.RotateCellCW(1); // Rotation = 1 -> Right|Left
            result = CircuitConnectivitySolver.EvaluateCircuit(grid, 0, 1, 10, 10);
            Assert.AreEqual(CircuitState.Completed, result.State);
            Assert.IsTrue(result.PoweredCells[1]);
        }

        [Test]
        public void BorderSafety_PortPointingOutsideGrid_DoesNotConnect()
        {
            // Lưới 2x2: Ô 0 ở góc (0,0) mở cổng Up (chĩa ra ngoài biên trên)
            var grid = new CircuitGrid(2, 2);
            grid.SetCell(0, CircuitCellData.CreateSource(CircuitBitmask.PORT_UP));
            grid.SetCell(3, CircuitCellData.CreateTarget(CircuitBitmask.PORT_DOWN));

            var result = CircuitConnectivitySolver.EvaluateCircuit(grid, 0, 3, 20, 20);
            Assert.AreEqual(CircuitState.Disconnected, result.State);
            Assert.IsFalse(result.PoweredCells[3]);
        }

        [Test]
        public void FixedCell_CannotRotate()
        {
            var grid = new CircuitGrid(2, 2);
            var source = CircuitCellData.CreateSource(CircuitBitmask.PORT_RIGHT);
            grid.SetCell(0, source);

            bool rotated = grid.RotateCellCW(0);
            Assert.IsFalse(rotated);
            Assert.AreEqual(0, grid.GetCell(0).RotationSteps);
        }

        [Test]
        public void BFS_CircuitWithCycle_DoesNotCauseInfiniteLoop()
        {
            // Lưới 2x2 tạo vòng kín khép kín cả 4 ô:
            // (0,0) Corner: Right|Down
            // (0,1) Corner: Down|Left
            // (1,1) Corner: Left|Up
            // (1,0) Corner: Up|Right
            var grid = new CircuitGrid(2, 2);
            grid.SetCell(0, new CircuitCellData(CellType.Corner, (byte)(CircuitBitmask.PORT_RIGHT | CircuitBitmask.PORT_DOWN), isRotatable: false));
            grid.SetCell(1, new CircuitCellData(CellType.Corner, (byte)(CircuitBitmask.PORT_DOWN | CircuitBitmask.PORT_LEFT), isRotatable: false));
            grid.SetCell(3, new CircuitCellData(CellType.Corner, (byte)(CircuitBitmask.PORT_LEFT | CircuitBitmask.PORT_UP), isRotatable: false));
            grid.SetCell(2, new CircuitCellData(CellType.Corner, (byte)(CircuitBitmask.PORT_UP | CircuitBitmask.PORT_RIGHT), isRotatable: false));

            // Chạy duyệt từ ô 0 tới ô 3: Có chu trình 0 -> 1 -> 3 -> 2 -> 0
            var result = CircuitConnectivitySolver.EvaluateCircuit(grid, 0, 3, 12, 12);

            // Kiểm tra: Thuật toán không bị treo/văng tràn stack, tìm được đường tới ô 3
            Assert.AreEqual(CircuitState.Completed, result.State);
            Assert.AreEqual(12, result.CurrentVoltage);
            Assert.IsTrue(result.PoweredCells[0]);
            Assert.IsTrue(result.PoweredCells[1]);
            Assert.IsTrue(result.PoweredCells[2]);
            Assert.IsTrue(result.PoweredCells[3]);
        }

        [Test]
        public void BFS_ParallelPaths_SelectsShortestPathDeterministically()
        {
            // Lưới 3x3:
            // Tuyến ngắn: Ô 0 -> Ô 1 -> Ô 2 (2 bước)
            // Tuyến dài: Ô 0 -> Ô 3 -> Ô 6 -> Ô 7 -> Ô 8 -> Ô 5 -> Ô 2 (6 bước)
            var grid = new CircuitGrid(3, 3);

            // Tuyến ngắn:
            grid.SetCell(0, new CircuitCellData(CellType.TJunction, (byte)(CircuitBitmask.PORT_RIGHT | CircuitBitmask.PORT_DOWN), isRotatable: false)); // Ô (0,0) mở Right và Down
            grid.SetCell(1, new CircuitCellData(CellType.Straight, (byte)(CircuitBitmask.PORT_LEFT | CircuitBitmask.PORT_RIGHT), isRotatable: false)); // Ô (0,1) mở Left và Right
            grid.SetCell(2, new CircuitCellData(CellType.TJunction, (byte)(CircuitBitmask.PORT_LEFT | CircuitBitmask.PORT_DOWN), isRotatable: false));  // Ô (0,2) Target mở Left và Down

            // Tuyến dài (dưới):
            grid.SetCell(3, new CircuitCellData(CellType.Straight, (byte)(CircuitBitmask.PORT_UP | CircuitBitmask.PORT_DOWN), isRotatable: false));
            grid.SetCell(6, new CircuitCellData(CellType.Corner, (byte)(CircuitBitmask.PORT_UP | CircuitBitmask.PORT_RIGHT), isRotatable: false));
            grid.SetCell(7, new CircuitCellData(CellType.Straight, (byte)(CircuitBitmask.PORT_LEFT | CircuitBitmask.PORT_RIGHT), isRotatable: false));
            grid.SetCell(8, new CircuitCellData(CellType.Corner, (byte)(CircuitBitmask.PORT_LEFT | CircuitBitmask.PORT_UP), isRotatable: false));
            grid.SetCell(5, new CircuitCellData(CellType.Straight, (byte)(CircuitBitmask.PORT_DOWN | CircuitBitmask.PORT_UP), isRotatable: false));

            var result = CircuitConnectivitySolver.EvaluateCircuit(grid, 0, 2, 24, 24);

            Assert.AreEqual(CircuitState.Completed, result.State);
            // BFS phải chọn tuyến ngắn nhất: [0, 1, 2] gồm 3 ô
            Assert.AreEqual(3, result.ActivePath.Count);
            Assert.AreEqual(0, result.ActivePath[0]);
            Assert.AreEqual(1, result.ActivePath[1]);
            Assert.AreEqual(2, result.ActivePath[2]);
        }

        [Test]
        public void Voltage_ModifiersOnDeadEndBranches_AreIgnored()
        {
            // Lưới 1x3:
            // Ô 0: Source (24V) mở Right
            // Ô 1: Ngã ba TJunction mở Left, Right, và Down (nhưng dưới là ô 4)
            // Ô 2: Target yêu cầu 20V
            // Lưới 2x3 để ô 1 có nhánh rẽ xuống ô 4.
            var grid = new CircuitGrid(2, 3);

            // Tuyến chính: Ô 0 -> Ô 1 -> Ô 2
            grid.SetCell(0, CircuitCellData.CreateSource(CircuitBitmask.PORT_RIGHT));

            // Ô 1 là Modifier (-4V) nằm trên tuyến chính
            grid.SetCell(1, new CircuitCellData(CellType.VoltageModifier, (byte)(CircuitBitmask.PORT_LEFT | CircuitBitmask.PORT_RIGHT | CircuitBitmask.PORT_DOWN), isRotatable: false, voltageDelta: -4));

            // Ô 2 là Target
            grid.SetCell(2, CircuitCellData.CreateTarget(CircuitBitmask.PORT_LEFT));

            // Ô 4 là nhánh cụt rẽ xuống từ ô 1, mang modifier (-10V)
            grid.SetCell(4, new CircuitCellData(CellType.VoltageModifier, CircuitBitmask.PORT_UP, isRotatable: false, voltageDelta: -10));

            var result = CircuitConnectivitySolver.EvaluateCircuit(grid, 0, 2, 24, 20);

            // Kiểm tra: Điện thế chỉ bị trừ 4V từ ô 1, KHÔNG bị trừ 10V từ nhánh cụt ô 4
            Assert.AreEqual(CircuitState.Completed, result.State);
            Assert.AreEqual(20, result.CurrentVoltage);

            // Ô 4 vẫn được cấp điện (để sáng đèn visual nhánh cụt)
            Assert.IsTrue(result.PoweredCells[4]);
            // Nhưng Ô 4 không có trong ActivePath
            Assert.IsFalse(grid.PathBuffer.Contains(4));
        }

        [Test]
        public void Voltage_TargetVoltageMismatch_ReturnsConnectedWrongVoltage()
        {
            var grid = new CircuitGrid(1, 3);
            grid.SetCell(0, CircuitCellData.CreateSource(CircuitBitmask.PORT_RIGHT));
            // Modifier trừ 5V
            grid.SetCell(1, CircuitCellData.CreateModifier(-5, rotation: 1)); // Ngang: Left|Right
            grid.SetCell(2, CircuitCellData.CreateTarget(CircuitBitmask.PORT_LEFT));

            // Nguồn 24V, trừ 5V = 19V. Nhưng Target yêu cầu 15V
            var result = CircuitConnectivitySolver.EvaluateCircuit(grid, 0, 2, 24, 15);

            Assert.AreEqual(CircuitState.ConnectedWrongVoltage, result.State);
            Assert.AreEqual(19, result.CurrentVoltage);
        }

        [Test]
        public void Voltage_OverloadedCircuit_DetectedWhenExceedsMaxSafeVoltage()
        {
            var grid = new CircuitGrid(1, 3);
            grid.SetCell(0, CircuitCellData.CreateSource(CircuitBitmask.PORT_RIGHT));
            // Modifier tăng áp cực mạnh +40V
            grid.SetCell(1, CircuitCellData.CreateModifier(+40, rotation: 1));
            grid.SetCell(2, CircuitCellData.CreateTarget(CircuitBitmask.PORT_LEFT));

            // Nguồn 24V + 40V = 64V > MaxSafe (50V)
            var result = CircuitConnectivitySolver.EvaluateCircuit(grid, 0, 2, 24, 64, maxSafeVoltage: 50);

            Assert.AreEqual(CircuitState.Overloaded, result.State);
            Assert.AreEqual(64, result.CurrentVoltage);
        }

        [Test]
        public void State_RepeatedRotationsBackToOriginal_RetainsExactSameVoltage()
        {
            var grid = new CircuitGrid(1, 3);
            grid.SetCell(0, CircuitCellData.CreateSource(CircuitBitmask.PORT_RIGHT));
            grid.SetCell(1, CircuitCellData.CreateModifier(-3, rotation: 1)); // Ngang
            grid.SetCell(2, CircuitCellData.CreateTarget(CircuitBitmask.PORT_LEFT));

            var initialResult = CircuitConnectivitySolver.EvaluateCircuit(grid, 0, 2, 20, 17);
            Assert.AreEqual(17, initialResult.CurrentVoltage);

            // Xoay ô 1 đủ 40 lần (10 vòng tròn 360 độ)
            for (int i = 0; i < 40; i++)
            {
                grid.RotateCellCW(1);
            }

            var finalResult = CircuitConnectivitySolver.EvaluateCircuit(grid, 0, 2, 20, 17);
            Assert.AreEqual(17, finalResult.CurrentVoltage);
            Assert.AreEqual(initialResult.State, finalResult.State);
        }

        [Test]
        public void SpiderMan_PiecePlacement_OnEmptyCell_SolvesCircuit()
        {
            // Lưới 1x3: Ô 0 (Source), Ô 1 (Empty Socket), Ô 2 (Target)
            var grid = new CircuitGrid(1, 3);
            grid.SetCell(0, CircuitCellData.CreateSource(CircuitBitmask.PORT_RIGHT));
            grid.SetCell(1, CircuitCellData.CreateEmpty());
            grid.SetCell(2, CircuitCellData.CreateTarget(CircuitBitmask.PORT_LEFT));

            // Trước khi đặt: Ô 1 là rỗng, mạch chưa hoàn thành
            var preResult = CircuitConnectivitySolver.EvaluateCircuit(grid, 0, 2, 8, 5);
            Assert.AreEqual(CircuitState.Disconnected, preResult.State);

            // Giả lập người chơi lấy mảnh Modifier (-3V) từ khay đặt vào ô 1
            byte basePorts = CircuitBitmask.GetDefaultBasePorts(CellType.VoltageModifier);
            var placedCell = new CircuitCellData(CellType.VoltageModifier, basePorts, rotationSteps: 1, isRotatable: true, voltageDelta: -3);
            grid.SetCell(1, placedCell);

            // Sau khi đặt: Mạch nối thông, 8V - 3V = 5V
            var postResult = CircuitConnectivitySolver.EvaluateCircuit(grid, 0, 2, 8, 5);
            Assert.AreEqual(CircuitState.Completed, postResult.State);
            Assert.AreEqual(5, postResult.CurrentVoltage);

            // Giả lập chuột phải thu hồi mảnh về khay
            grid.SetCell(1, CircuitCellData.CreateEmpty());
            var reclaimedResult = CircuitConnectivitySolver.EvaluateCircuit(grid, 0, 2, 8, 5);
            Assert.AreEqual(CircuitState.Disconnected, reclaimedResult.State);
        }

        [Test]
        public void LevelPlayMode_Enum_ValuesValid()
        {
            Assert.AreEqual(0, (int)LevelPlayMode.RandomStages);
            Assert.AreEqual(1, (int)LevelPlayMode.SequentialStages);
            Assert.AreEqual(2, (int)LevelPlayMode.SingleLevel);
        }
    }
}
