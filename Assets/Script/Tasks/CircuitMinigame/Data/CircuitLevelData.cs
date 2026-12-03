using System;
using System.Collections.Generic;
using UnityEngine;

namespace Outbreak.CircuitMinigame
{
    [Serializable]
    public struct CircuitCellConfig
    {
        [Tooltip("Chỉ số ô 1D (index = row * cols + col)")]
        public int index;

        [Tooltip("Loại ô")]
        public CellType type;

        [Tooltip("Cổng gốc (0 = dùng cổng mặc định theo loại ô)")]
        public byte customBasePorts;

        [Range(0, 3)]
        [Tooltip("Góc xoay ban đầu (mỗi bước = 90 độ CW)")]
        public int initialRotationSteps;

        [Tooltip("Cho phép người chơi xoay ô này không (Source, Target, chướng ngại vật = false)")]
        public bool isRotatable;

        [Tooltip("Giá trị thay đổi điện áp (+/- V) đối với ô VoltageModifier")]
        public int voltageDelta;

        public CircuitCellConfig(int index, CellType type, int rotation = 0, bool rotatable = true, int delta = 0, byte ports = 0)
        {
            this.index = index;
            this.type = type;
            this.initialRotationSteps = rotation;
            this.isRotatable = rotatable;
            this.voltageDelta = delta;
            this.customBasePorts = ports;
        }
    }

    [Serializable]
    public struct CircuitPieceInventoryItem
    {
        [Tooltip("Loại mảnh ghép (Straight, Corner, TJunction, Cross, VoltageModifier)")]
        public CellType pieceType;

        [Tooltip("Số lượng có sẵn trong khay")]
        public int count;

        [Tooltip("Giá trị điện áp (+/- V) nếu là VoltageModifier")]
        public int voltageDelta;

        public CircuitPieceInventoryItem(CellType type, int count, int delta = 0)
        {
            this.pieceType = type;
            this.count = count;
            this.voltageDelta = delta;
        }
    }

    [CreateAssetMenu(fileName = "CircuitLevel_SecondaryRegulator", menuName = "Outbreak/Circuit Minigame/Level Data")]
    public class CircuitLevelData : ScriptableObject
    {
        [Header("Thông Tin Màn Chơi")]
        public string levelId = "Level_SecondaryRegulator_TechRoom";
        public string levelTitle = "Secondary Regulator - Engineering Room";
        [TextArea(2, 4)]
        public string description = "Calibrate voltage from the 24V power source to 15V to power the Engineering Room and activate the Robotic Arm.";

        [Header("Kích Thước Bàn Mạch")]
        [Range(2, 8)]
        public int rows = 4;
        [Range(2, 8)]
        public int cols = 4;
        public int TotalCells => rows * cols;

        [Header("Thông Số Điện Áp")]
        [Tooltip("Điện áp nguồn cấp ban đầu từ trạm (V)")]
        public int sourceVoltage = 24;

        [Tooltip("Điện áp mục tiêu yêu cầu của máy điều áp / cánh tay robot (V)")]
        public int targetVoltage = 15;

        [Tooltip("Ngưỡng điện áp an toàn tối đa (V). Vượt quá ngưỡng này sẽ bị Quá Tải")]
        public int maxSafeVoltage = 50;

        [Header("Vị Trí Nguồn & Đích")]
        [Tooltip("Chỉ số ô Source (mặc định 0 = Góc Trên-Trái)")]
        public int sourceIndex = 0;
        public CircuitDirection sourcePortDirection = CircuitDirection.Right;

        [Tooltip("Chỉ số ô Target (mặc định 15 = Góc Dưới-Phải của lưới 4x4)")]
        public int targetIndex = 15;
        public CircuitDirection targetPortDirection = CircuitDirection.Left;

        [Header("Cấu Hình Các Ô Bàn Mạch")]
        public List<CircuitCellConfig> cells = new List<CircuitCellConfig>();

        [Header("Spider-Man Piece Inventory (Khay Linh Kiện Tự Ghép)")]
        [Tooltip("Danh sách các linh kiện người chơi được cấp trong khay để tự đặt vào các ô trống (Ghost Sockets)")]
        public List<CircuitPieceInventoryItem> pieceInventory = new List<CircuitPieceInventoryItem>();

        public void PopulateGrid(CircuitGrid grid)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));

            int total = grid.TotalCells;

            for (int i = 0; i < total; i++)
            {
                grid.SetCell(i, CircuitCellData.CreateEmpty());
            }

            byte srcPort = (byte)(1 << (int)sourcePortDirection);
            grid.SetCell(sourceIndex, CircuitCellData.CreateSource(srcPort));

            byte tgtPort = (byte)(1 << (int)targetPortDirection);
            grid.SetCell(targetIndex, CircuitCellData.CreateTarget(tgtPort));

            foreach (var cfg in cells)
            {
                if (cfg.index < 0 || cfg.index >= total) continue;
                if (cfg.index == sourceIndex || cfg.index == targetIndex) continue;

                byte ports = cfg.customBasePorts != 0 ? cfg.customBasePorts : CircuitBitmask.GetDefaultBasePorts(cfg.type);
                var cellData = new CircuitCellData(cfg.type, ports, cfg.initialRotationSteps, cfg.isRotatable, cfg.voltageDelta);
                grid.SetCell(cfg.index, cellData);
            }
        }

        public bool ValidateLevel(out string error)
        {
            if (rows <= 0 || cols <= 0)
            {
                error = "Kích thước lưới không hợp lệ.";
                return false;
            }

            int total = TotalCells;
            if (sourceIndex < 0 || sourceIndex >= total)
            {
                error = $"Chỉ số ô Source ({sourceIndex}) nằm ngoài phạm vi lưới ({total}).";
                return false;
            }

            if (targetIndex < 0 || targetIndex >= total)
            {
                error = $"Chỉ số ô Target ({targetIndex}) nằm ngoài phạm vi lưới ({total}).";
                return false;
            }

            if (sourceIndex == targetIndex)
            {
                error = "Source và Target không được trùng nhau.";
                return false;
            }

            error = string.Empty;
            return true;
        }

        [ContextMenu("Tạo Cấu Hình Mẫu Chuẩn Cho Secondary Regulator")]
        public void SetupDefaultSecondaryRegulatorPreset()
        {
            levelId = "Level_SecondaryRegulator_TechRoom";
            levelTitle = "Secondary Regulator - Engineering Room";
            description = "Balance voltage from 24V to 15V to power the Engineering Room and Robotic Arm.";
            rows = 4;
            cols = 4;
            sourceVoltage = 24;
            targetVoltage = 15;
            maxSafeVoltage = 50;

            sourceIndex = 0;
            sourcePortDirection = CircuitDirection.Right;

            targetIndex = 15;
            targetPortDirection = CircuitDirection.Up;

            cells.Clear();

            cells.Add(new CircuitCellConfig(1, CellType.VoltageModifier, rotation: 0, rotatable: true, delta: -5, ports: (byte)(CircuitBitmask.PORT_LEFT | CircuitBitmask.PORT_RIGHT)));
            cells.Add(new CircuitCellConfig(2, CellType.Corner, rotation: 0, rotatable: true, delta: 0, ports: (byte)(CircuitBitmask.PORT_LEFT | CircuitBitmask.PORT_DOWN)));
            cells.Add(new CircuitCellConfig(6, CellType.VoltageModifier, rotation: 1, rotatable: true, delta: -4, ports: (byte)(CircuitBitmask.PORT_UP | CircuitBitmask.PORT_DOWN)));
            cells.Add(new CircuitCellConfig(10, CellType.Straight, rotation: 1, rotatable: true));

            targetPortDirection = CircuitDirection.Left;
            cells.Add(new CircuitCellConfig(14, CellType.Corner, rotation: 0, rotatable: true, delta: 0, ports: (byte)(CircuitBitmask.PORT_UP | CircuitBitmask.PORT_RIGHT)));

            cells.Add(new CircuitCellConfig(3, CellType.Corner, rotation: 2, rotatable: true));
            cells.Add(new CircuitCellConfig(4, CellType.Straight, rotation: 0, rotatable: true));
            cells.Add(new CircuitCellConfig(5, CellType.Cross, rotation: 0, rotatable: true));
            cells.Add(new CircuitCellConfig(7, CellType.Empty, rotation: 0, rotatable: false));
            cells.Add(new CircuitCellConfig(8, CellType.VoltageModifier, rotation: 0, rotatable: true, delta: 6));
            cells.Add(new CircuitCellConfig(9, CellType.Corner, rotation: 1, rotatable: true));
            cells.Add(new CircuitCellConfig(11, CellType.Straight, rotation: 0, rotatable: true));
            cells.Add(new CircuitCellConfig(12, CellType.Empty, rotation: 0, rotatable: false));
            cells.Add(new CircuitCellConfig(13, CellType.Straight, rotation: 1, rotatable: true));
        }

        [ContextMenu("Tạo Cấu Hình Mẫu Marvel's Spider-Man (8V -> 5V)")]
        public void SetupSpiderManLabPreset()
        {
            levelId = "Level_SpiderMan_Lab_Circuit";
            levelTitle = "SPIDER-MAN LAB CIRCUIT PUZZLE";
            description = "Rotate the octagonal circuit tiles to route power from the Battery Source through voltage nodes safely to the Target Processor.";
            rows = 4;
            cols = 4;
            sourceVoltage = 8;
            targetVoltage = 5;
            maxSafeVoltage = 50;

            sourceIndex = 8;
            sourcePortDirection = CircuitDirection.Right;

            targetIndex = 11;
            targetPortDirection = CircuitDirection.Left;

            cells.Clear();

            cells.Add(new CircuitCellConfig(0, CellType.Corner, rotation: 1, rotatable: true));
            cells.Add(new CircuitCellConfig(1, CellType.VoltageModifier, rotation: 0, rotatable: true, delta: -3, ports: (byte)(CircuitBitmask.PORT_LEFT | CircuitBitmask.PORT_RIGHT)));
            cells.Add(new CircuitCellConfig(2, CellType.Straight, rotation: 0, rotatable: true));
            cells.Add(new CircuitCellConfig(3, CellType.Corner, rotation: 2, rotatable: true));

            cells.Add(new CircuitCellConfig(4, CellType.Straight, rotation: 1, rotatable: true));
            cells.Add(new CircuitCellConfig(5, CellType.Empty, rotation: 0, rotatable: false));
            cells.Add(new CircuitCellConfig(6, CellType.Empty, rotation: 0, rotatable: false));
            cells.Add(new CircuitCellConfig(7, CellType.Straight, rotation: 1, rotatable: true));

            cells.Add(new CircuitCellConfig(9, CellType.Corner, rotation: 0, rotatable: true));
            cells.Add(new CircuitCellConfig(10, CellType.Corner, rotation: 1, rotatable: true));

            cells.Add(new CircuitCellConfig(12, CellType.Corner, rotation: 0, rotatable: true));
            cells.Add(new CircuitCellConfig(13, CellType.VoltageModifier, rotation: 0, rotatable: true, delta: 3));
            cells.Add(new CircuitCellConfig(14, CellType.Straight, rotation: 0, rotatable: true));
            cells.Add(new CircuitCellConfig(15, CellType.Corner, rotation: 3, rotatable: true));
        }
    }
}
