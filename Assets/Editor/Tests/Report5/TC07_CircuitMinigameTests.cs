using NUnit.Framework;
using Outbreak.CircuitMinigame;

namespace OUTBREAK.Tests.Report5
{
    [TestFixture]
    public class TC07_CircuitMinigameTests
    {
        [Test]
        public void TC07_2_Bitmask_RotateCW_CCW_And_Opposite()
        {
            byte p = CircuitBitmask.PORT_UP;
            Assert.AreEqual(CircuitBitmask.PORT_RIGHT, CircuitBitmask.RotateCW(p));
            Assert.AreEqual(CircuitBitmask.PORT_DOWN, CircuitBitmask.RotateSteps(p, 2));
            Assert.AreEqual(CircuitBitmask.PORT_LEFT, CircuitBitmask.RotateCCW(p));
            Assert.AreEqual((int)CircuitDirection.Down, CircuitBitmask.Opposite((int)CircuitDirection.Up));
            Assert.AreEqual((int)CircuitDirection.Left, CircuitBitmask.Opposite((int)CircuitDirection.Right));
        }

        [Test]
        public void TC07_2_StraightCell_180DegreeSymmetry()
        {
            var cell = CircuitCellData.Create(CellType.Straight);
            byte initial = cell.EffectivePorts;
            cell.RotationSteps = 2;
            Assert.AreEqual(initial, cell.EffectivePorts);
        }

        [Test]
        public void TC07_2_3x3Matrix_AlignedPath_CompletesCircuit()
        {
            // 3x3 grid: (0,0) Source -> (0,1) Straight(H) -> (0,2) Target
            var grid = new CircuitGrid(3, 3);
            grid.SetCell(0, CircuitCellData.CreateSource(CircuitBitmask.PORT_RIGHT));
            grid.SetCell(1, CircuitCellData.Create(CellType.Straight, rotation: 1));
            grid.SetCell(2, CircuitCellData.CreateTarget(CircuitBitmask.PORT_LEFT));

            var result = CircuitConnectivitySolver.EvaluateCircuit(grid, 0, 2, 10, 10);

            Assert.AreEqual(CircuitState.Completed, result.State);
            Assert.IsTrue(result.IsSuccess);
            Assert.IsTrue(result.PoweredCells[0]);
            Assert.IsTrue(result.PoweredCells[1]);
            Assert.IsTrue(result.PoweredCells[2]);
            Assert.AreEqual(3, result.ActivePath.Count);
        }

        [Test]
        public void TC07_2_3x3Matrix_BrokenPath_ReturnsDisconnected()
        {
            var grid = new CircuitGrid(3, 3);
            grid.SetCell(0, CircuitCellData.CreateSource(CircuitBitmask.PORT_RIGHT));
            grid.SetCell(1, CircuitCellData.Create(CellType.Straight, rotation: 0)); // Vertical: breaks horizontal link
            grid.SetCell(2, CircuitCellData.CreateTarget(CircuitBitmask.PORT_LEFT));

            var result = CircuitConnectivitySolver.EvaluateCircuit(grid, 0, 2, 10, 10);

            Assert.AreEqual(CircuitState.Disconnected, result.State);
            Assert.IsFalse(result.IsConnected);
            Assert.IsFalse(result.PoweredCells[2]);
        }

        [Test]
        public void TC07_2_ConnectedWrongVoltage_And_Overloaded()
        {
            var grid = new CircuitGrid(1, 2);
            grid.SetCell(0, CircuitCellData.CreateSource(CircuitBitmask.PORT_RIGHT));
            grid.SetCell(1, CircuitCellData.CreateTarget(CircuitBitmask.PORT_LEFT));

            var wrongVoltage = CircuitConnectivitySolver.EvaluateCircuit(grid, 0, 1, 10, 20);
            Assert.AreEqual(CircuitState.ConnectedWrongVoltage, wrongVoltage.State);
            Assert.IsTrue(wrongVoltage.IsConnected);
            Assert.IsFalse(wrongVoltage.IsSuccess);

            var overloaded = CircuitConnectivitySolver.EvaluateCircuit(grid, 0, 1, 60, 20, maxSafeVoltage: 50);
            Assert.AreEqual(CircuitState.Overloaded, overloaded.State);
            Assert.IsFalse(overloaded.IsSuccess);
        }

        [Test]
        public void TC07_2_InvalidIndices_ReturnsDisconnected()
        {
            var grid = new CircuitGrid(3, 3);
            var result = CircuitConnectivitySolver.EvaluateCircuit(grid, -1, 99, 10, 10);
            Assert.AreEqual(CircuitState.Disconnected, result.State);
        }
    }
}
