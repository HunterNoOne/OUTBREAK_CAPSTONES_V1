using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Outbreak.CircuitMinigame
{
    public class CircuitBoardUI : MonoBehaviour
    {
        [Header("Grid Hierarchy References")]
        [Tooltip("Container chứa GridLayoutGroup để xếp các ô")]
        public RectTransform gridContainer;

        [Tooltip("Danh sách các ô CircuitCellUI trên bàn cờ")]
        public CircuitCellUI[] cellViews;

        public event Action<int> OnTileClicked;
        public event Action<int> OnTileRightClicked;

        private HashSet<int> _activePathLookup = new HashSet<int>();

        private void Awake()
        {
            EnsureCellViews();
        }

        public void EnsureCellViews()
        {
            if (gridContainer == null) gridContainer = GetComponent<RectTransform>();

            if (cellViews == null || cellViews.Length == 0)
            {
                cellViews = GetComponentsInChildren<CircuitCellUI>(true);
            }

            if (cellViews != null)
            {
                for (int i = 0; i < cellViews.Length; i++)
                {
                    if (cellViews[i] != null)
                    {
                        cellViews[i].cellIndex = i;
                        cellViews[i].OnCellClicked -= HandleTileClicked;
                        cellViews[i].OnCellClicked += HandleTileClicked;
                        cellViews[i].OnCellRightClicked -= HandleTileRightClicked;
                        cellViews[i].OnCellRightClicked += HandleTileRightClicked;
                    }
                }
            }
        }

        private void HandleTileClicked(int index)
        {
            OnTileClicked?.Invoke(index);
        }

        private void HandleTileRightClicked(int index)
        {
            OnTileRightClicked?.Invoke(index);
        }

        public void ConfigureGridLayout(int rows, int cols, float cellSize = 110f, float spacing = 10f)
        {
            if (gridContainer == null) return;

            var gridLayout = gridContainer.GetComponent<GridLayoutGroup>();
            if (gridLayout != null)
            {
                gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                gridLayout.constraintCount = cols;
                gridLayout.cellSize = new Vector2(cellSize, cellSize);
                gridLayout.spacing = new Vector2(spacing, spacing);
            }
        }

        public void RefreshVisuals(CircuitGrid grid, CircuitEvaluationResult result)
        {
            if (grid == null) return;
            EnsureCellViews();

            _activePathLookup.Clear();
            if (result.ActivePath != null)
            {
                for (int i = 0; i < result.ActivePath.Count; i++)
                {
                    _activePathLookup.Add(result.ActivePath[i]);
                }
            }

            int count = Mathf.Min(grid.TotalCells, cellViews.Length);
            for (int i = 0; i < count; i++)
            {
                if (cellViews[i] == null) continue;

                var cellData = grid.GetCell(i);
                bool isPowered = result.PoweredCells != null && i < result.PoweredCells.Count && result.PoweredCells[i];
                bool isOnActivePath = _activePathLookup.Contains(i);

                cellViews[i].UpdateVisual(cellData, isPowered, isOnActivePath);
            }
        }
    }
}
