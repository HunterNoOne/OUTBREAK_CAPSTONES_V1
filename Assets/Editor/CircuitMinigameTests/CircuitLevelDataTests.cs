using NUnit.Framework;
using Outbreak.CircuitMinigame;
using UnityEngine;

namespace OUTBREAK.Editor.Tests
{
    [TestFixture]
    public sealed class CircuitLevelDataTests
    {
        [Test]
        public void LevelData_ValidateLevel_DetectsInvalidDimensionsOrIndices()
        {
            var level = ScriptableObject.CreateInstance<CircuitLevelData>();
            level.rows = 0;
            level.cols = 4;
            Assert.IsFalse(level.ValidateLevel(out string error1));
            Assert.IsNotEmpty(error1);

            level.rows = 4;
            level.sourceIndex = 16; // Ngoài phạm vi 4x4 (0..15)
            Assert.IsFalse(level.ValidateLevel(out string error2));
            Assert.IsNotEmpty(error2);

            level.sourceIndex = 0;
            level.targetIndex = 0; // Trùng nhau
            Assert.IsFalse(level.ValidateLevel(out string error3));
            Assert.IsNotEmpty(error3);
        }

        [Test]
        public void LevelData_PopulateGrid_CorrectlyInstantiatesGridAndSourceTarget()
        {
            var level = ScriptableObject.CreateInstance<CircuitLevelData>();
            level.SetupDefaultSecondaryRegulatorPreset();

            Assert.IsTrue(level.ValidateLevel(out _));

            var grid = new CircuitGrid(level.rows, level.cols);
            level.PopulateGrid(grid);

            // Kiểm tra Source tại ô 0
            var sourceCell = grid.GetCell(level.sourceIndex);
            Assert.AreEqual(CellType.Source, sourceCell.Type);
            Assert.IsFalse(sourceCell.IsRotatable);
            Assert.IsTrue(CircuitBitmask.HasPort(sourceCell.EffectivePorts, (int)level.sourcePortDirection));

            // Kiểm tra Target tại ô 15
            var targetCell = grid.GetCell(level.targetIndex);
            Assert.AreEqual(CellType.Target, targetCell.Type);
            Assert.IsFalse(targetCell.IsRotatable);
            Assert.IsTrue(CircuitBitmask.HasPort(targetCell.EffectivePorts, (int)level.targetPortDirection));

            // Kiểm tra ô Modifier tại ô 1
            var modCell = grid.GetCell(1);
            Assert.AreEqual(CellType.VoltageModifier, modCell.Type);
            Assert.AreEqual(-5, modCell.VoltageDelta);
        }

        [Test]
        public void LevelData_SecondaryRegulatorPreset_IsSolvableAndReachesExactTargetVoltage()
        {
            var level = ScriptableObject.CreateInstance<CircuitLevelData>();
            level.SetupDefaultSecondaryRegulatorPreset();

            var grid = new CircuitGrid(level.rows, level.cols);
            level.PopulateGrid(grid);

            // Trạng thái ban đầu: Các ô bị xáo trộn nên mạch chưa thông
            var initialEval = CircuitConnectivitySolver.EvaluateCircuit(
                grid, level.sourceIndex, level.targetIndex, level.sourceVoltage, level.targetVoltage);
            Assert.AreNotEqual(CircuitState.Completed, initialEval.State);

            // Người chơi xoay các ô về đúng nghiệm:
            // Tuyến nghiệm: Ô 0 (Source) -> Ô 1 (-5V) -> Ô 2 (Corner L|D) -> Ô 6 (-4V) -> Ô 10 (Straight U|D) -> Ô 14 (Corner U|R) -> Ô 15 (Target đón L)
            // Cần xoay ô 1 về ngang (Left|Right)
            grid.SetCellRotation(1, 0); // Base ports đã là Left|Right

            // Ô 2: Corner base ports là Left|Down -> rotation 0
            grid.SetCellRotation(2, 0);

            // Ô 6: Modifier -4V base ports là Up|Down -> rotation 0
            grid.SetCellRotation(6, 0);

            // Ô 10: Straight base ports là Up|Down -> rotation 0
            grid.SetCellRotation(10, 0);

            // Ô 14: Corner base ports là Up|Right -> rotation 0
            grid.SetCellRotation(14, 0);

            // Đánh giá lại mạch
            var solvedEval = CircuitConnectivitySolver.EvaluateCircuit(
                grid, level.sourceIndex, level.targetIndex, level.sourceVoltage, level.targetVoltage);

            // Kiểm tra: Đã hoàn thành 100%!
            Assert.AreEqual(CircuitState.Completed, solvedEval.State);
            // Điện áp: 24V - 5V - 4V = 15V!
            Assert.AreEqual(15, solvedEval.CurrentVoltage);
            Assert.AreEqual(7, solvedEval.ActivePath.Count); // 0 -> 1 -> 2 -> 6 -> 10 -> 14 -> 15 (7 ô)
        }
    }
}
